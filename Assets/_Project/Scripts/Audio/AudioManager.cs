
using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [Header("Pooling")]
    [SerializeField, Min(1)]
    private int sfxPoolSize = 16;

    [Header("Optional Test Audio")]
    [SerializeField] private AudioClip testMusic;
    [SerializeField] private AudioClip testSound;

    private AudioSource musicSource;
    private AudioSource uiSource;
    private AudioSource[] sfxSources;

    [Header("Presentation")]
    [SerializeField] private GameAudioCatalog catalog;
    private bool gameplayPaused, expeditionEnded;
    private bool[] pausedVoices, terminalVoices;
    private int[] voicePriorities;
    private AudioCue?[] voiceCues;
    private readonly double[] nextCueTime = new double[Enum.GetValues(typeof(AudioCue)).Length];
    private readonly int[] cueCounts = new int[Enum.GetValues(typeof(AudioCue)).Length];
    private uint pitchSequence;
    private int uiPriority = 256;
    private AudioClip desiredMusic;
    private bool fadingOut;
    public GameAudioCatalog Catalog => catalog;
    public AudioClip CurrentMusic => musicSource != null ? musicSource.clip : null;
    public AudioClip DesiredMusic => desiredMusic;
    public bool GameplayPaused => gameplayPaused;
    public bool ExpeditionEnded => expeditionEnded;
    public int DroppedCues { get; private set; }
    public int VoiceCapacity => sfxSources != null ? sfxSources.Length : 0;
    public int PausedVoiceCount { get { int n = 0; if (pausedVoices != null) foreach (bool v in pausedVoices) if (v) n++; return n; } }
    public int PlayingGameplayVoices { get { int n = 0; if (sfxSources != null) for (int i = 0; i < sfxSources.Length; i++) if (sfxSources[i].isPlaying && !terminalVoices[i]) n++; return n; } }
    public int PlayCount(AudioCue cue) => cueCounts[(int)cue];
    public event Action<AudioCue> CuePlayed;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float SFXVolume { get; private set; }
    public float UIVolume { get; private set; }
    public bool HasLoadedVolumeSettings { get; private set; }

    private const string MasterKey = "Audio.Master";
    private const string MusicKey = "Audio.Music";
    private const string SFXKey = "Audio.SFX";
    private const string UIKey = "Audio.UI";

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (audioMixer == null ||
            musicGroup == null ||
            sfxGroup == null ||
            uiGroup == null)
        {
            Debug.LogError(
                "AudioManager mixer references are missing.",
                this);

            enabled = false;
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        musicSource = CreateSource(
            "Music Source", musicGroup, true);

        uiSource = CreateSource(
            "UI Source", uiGroup, false);

        sfxSources = new AudioSource[
            Mathf.Max(1, sfxPoolSize)];

        for (int i = 0; i < sfxSources.Length; i++)
        {
            sfxSources[i] = CreateSource(
                $"SFX Source {i + 1}",
                sfxGroup,
                false);
        }

        pausedVoices = new bool[sfxSources.Length]; terminalVoices = new bool[sfxSources.Length];
        voicePriorities = new int[sfxSources.Length]; voiceCues = new AudioCue?[sfxSources.Length];
        musicSource.priority = 0; uiSource.priority = 10;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        LoadVolumeSettings();
        HasLoadedVolumeSettings = true;
    }

    private AudioSource CreateSource(
        string sourceName,
        AudioMixerGroup group,
        bool loop)
    {
        GameObject sourceObject =
            new GameObject(sourceName);

        sourceObject.transform.SetParent(
            transform, false);

        AudioSource source =
            sourceObject.AddComponent<AudioSource>();

        source.outputAudioMixerGroup = group;
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;

        return source;
    }

    public void SelectSceneMusic(bool expedition)
    {
        if (catalog != null) PlayMusic(expedition ? catalog.expeditionMusic : catalog.menuMusic);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null || desiredMusic == clip && musicSource.isPlaying) return;
        desiredMusic = clip;
        if (!musicSource.isPlaying) { musicSource.clip = clip; musicSource.volume = 0; musicSource.Play(); }
        else if (musicSource.clip != clip) fadingOut = true;
    }

    private void Update()
    {
        if (musicSource == null || desiredMusic == null) return;
        float gain = catalog != null ? catalog.musicGain : .55f;
        musicSource.volume = Mathf.MoveTowards(musicSource.volume, fadingOut ? 0 : gain, Time.unscaledDeltaTime * gain / .35f);
        if (fadingOut && musicSource.volume <= 0)
        { musicSource.Stop(); musicSource.clip = desiredMusic; musicSource.Play(); fadingOut = false; }
    }

    public void StopMusic()
    { desiredMusic = null; fadingOut = false; if (musicSource != null) musicSource.Stop(); }

    // Retain the foundation API; all new presentation uses catalog cues and their budgets.
    public bool PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f)
    { return StartVoice(clip, Mathf.Min(.18f, Mathf.Clamp01(volume)), pitch, 160, null, false, 16); }

    public void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null || uiSource == null) return;
        uiSource.Stop(); uiSource.clip = clip; uiSource.volume = Mathf.Min(.18f, Mathf.Clamp01(volume));
        uiSource.pitch = 1; uiPriority = 100; uiSource.Play();
    }

    public bool PlayCue(AudioCue cue)
    {
        var entry = catalog != null ? catalog.Get(cue) : null;
        if (entry == null || entry.clip == null || !isActiveAndEnabled) return false;
        bool terminal = entry.bus == AudioBus.Terminal;
        if (entry.bus == AudioBus.Gameplay && (gameplayPaused || expeditionEnded || Time.timeScale <= 0)) return false;
        double now = AudioSettings.dspTime;
        if (now < nextCueTime[(int)cue]) { DroppedCues++; return false; }
        bool played;
        if (entry.bus == AudioBus.UI)
        {
            if (entry.priority >= 100 && uiSource.isPlaying && uiPriority < entry.priority) { DroppedCues++; return false; }
            uiSource.Stop(); uiSource.clip = entry.clip; uiSource.volume = Mathf.Min(.18f, entry.gain);
            uiSource.pitch = 1; uiPriority = entry.priority; uiSource.Play(); played = true;
        }
        else
        {
            // Local deterministic variation never touches the procedural map's random streams.
            pitchSequence = pitchSequence * 1664525u + 1013904223u;
            float pitch = 1 + ((pitchSequence >> 8) / 16777215f * 2 - 1) * entry.pitchVariation;
            played = StartVoice(entry.clip, Mathf.Min(.18f, entry.gain), pitch, entry.priority, cue, terminal, entry.maximumVoices);
        }
        if (!played) { DroppedCues++; return false; }
        nextCueTime[(int)cue] = now + entry.minimumInterval;
        cueCounts[(int)cue]++; CuePlayed?.Invoke(cue); return true;
    }

    private bool StartVoice(AudioClip clip, float gain, float pitch, int priority, AudioCue? cue, bool terminal, int limit)
    {
        if (!isActiveAndEnabled || clip == null || sfxSources == null || !terminal && (gameplayPaused || expeditionEnded)) return false;
        int chosen = -1, count = 0; float usedGain = 0;
        for (int i = 0; i < sfxSources.Length; i++)
        {
            bool busy = pausedVoices[i] || sfxSources[i].isPlaying;
            if (!busy) { if (chosen < 0) chosen = i; continue; }
            usedGain += sfxSources[i].volume;
            if (cue.HasValue && voiceCues[i] == cue) count++;
        }
        if (count >= limit) return false;
        // Important events may steal quieter cosmetic voices; never steal a terminal cue.
        while (chosen < 0 || usedGain + gain > .65f)
        {
            int victim = -1;
            for (int i = 0; i < sfxSources.Length; i++)
                if ((pausedVoices[i] || sfxSources[i].isPlaying) && !terminalVoices[i] && voicePriorities[i] > priority &&
                    (victim < 0 || voicePriorities[i] > voicePriorities[victim])) victim = i;
            if (victim < 0) return false;
            usedGain -= sfxSources[victim].volume; sfxSources[victim].Stop(); pausedVoices[victim] = false;
            if (chosen < 0) chosen = victim;
        }
        var source = sfxSources[chosen]; source.Stop(); source.clip = clip; source.volume = gain;
        source.pitch = Mathf.Clamp(pitch, .9f, 1.1f); source.priority = priority;
        pausedVoices[chosen] = false; terminalVoices[chosen] = terminal; voicePriorities[chosen] = priority; voiceCues[chosen] = cue;
        source.Play(); return true;
    }

    public void SetGameplayPaused(bool paused)
    {
        if (gameplayPaused == paused || sfxSources == null) return;
        gameplayPaused = paused;
        for (int i = 0; i < sfxSources.Length; i++)
        {
            if (terminalVoices[i]) continue;
            if (paused && sfxSources[i].isPlaying) { pausedVoices[i] = true; sfxSources[i].Pause(); }
            else if (!paused && pausedVoices[i])
            { if (!expeditionEnded) sfxSources[i].UnPause(); else sfxSources[i].Stop(); pausedVoices[i] = false; }
        }
    }

    public void EndExpedition(bool victory)
    {
        if (expeditionEnded) return;
        StopAllSFX(); expeditionEnded = true; gameplayPaused = true;
        PlayCue(victory ? AudioCue.Victory : AudioCue.Defeat);
    }

    public void StopAllSFX()
    {
        if (sfxSources == null) return;
        for (int i = 0; i < sfxSources.Length; i++)
        { sfxSources[i].Stop(); sfxSources[i].clip = null; pausedVoices[i] = false; terminalVoices[i] = false; voiceCues[i] = null; }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllSFX(); gameplayPaused = false; expeditionEnded = false;
        Array.Clear(nextCueTime, 0, nextCueTime.Length);
        if (uiSource != null) uiSource.Stop();
        // Scene controllers select tracks in Start, after this cleanup. Panel navigation never selects music.
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = ApplyVolume(
            "MasterVolume", MasterKey, value);
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = ApplyVolume(
            "MusicVolume", MusicKey, value);
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = ApplyVolume(
            "SFXVolume", SFXKey, value);
    }

    public void SetUIVolume(float value)
    {
        UIVolume = ApplyVolume(
            "UIVolume", UIKey, value);
    }

    private float ApplyVolume(
        string parameter,
        string preferenceKey,
        float value)
    {
        value = Mathf.Clamp01(value);

        float decibels = value <= 0.0001f
            ? -80f
            : 20f * Mathf.Log10(value);

        if (!audioMixer.SetFloat(parameter, decibels))
        {
            Debug.LogWarning(
                $"Mixer parameter not found: {parameter}",
                this);
        }

        PlayerPrefs.SetFloat(preferenceKey, value);

        return value;
    }

    private void LoadVolumeSettings()
    {
        SetMasterVolume(
            PlayerPrefs.GetFloat(MasterKey, 1f));

        SetMusicVolume(
            PlayerPrefs.GetFloat(MusicKey, 0.1778f));

        SetSFXVolume(
            PlayerPrefs.GetFloat(SFXKey, 0.5012f));

        SetUIVolume(
            PlayerPrefs.GetFloat(UIKey, 0.3162f));
    }

    public void SaveVolumeSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        SaveVolumeSettings();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Instance = null;
    }

    [ContextMenu("Test Music")]
    private void TestMusic()
    {
        if (Application.isPlaying)
            PlayMusic(testMusic);
    }

    [ContextMenu("Test SFX")]
    private void TestSFX()
    {
        if (Application.isPlaying)
            PlaySFX(testSound);
    }

    [ContextMenu("Test UI Sound")]
    private void TestUISound()
    {
        if (Application.isPlaying)
            PlayUI(testSound);
    }

    [ContextMenu("Stop Test Music")]
    private void StopTestMusic()
    {
        StopMusic();
    }
}
