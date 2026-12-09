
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

    private bool gameplayPaused;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float SFXVolume { get; private set; }
    public float UIVolume { get; private set; }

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

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        LoadVolumeSettings();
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

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        if (musicSource.clip == clip &&
            musicSource.isPlaying)
        {
            return;
        }

        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    public bool PlaySFX(
        AudioClip clip,
        float volume = 1f,
        float pitch = 1f)
    {
        if (!isActiveAndEnabled ||
            clip == null ||
            sfxSources == null ||
            gameplayPaused)
        {
            return false;
        }

        foreach (AudioSource source in sfxSources)
        {
            if (source.isPlaying)
                continue;

            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = Mathf.Clamp(pitch, 0.1f, 3f);

            source.Play();

            return true;
        }

        // All pooled sources are occupied.
        return false;
    }

    public void PlayUI(
        AudioClip clip,
        float volume = 1f)
    {
        if (clip == null || uiSource == null)
            return;

        uiSource.PlayOneShot(
            clip, Mathf.Clamp01(volume));
    }

    public void SetGameplayPaused(bool paused)
    {
        if (gameplayPaused == paused)
            return;

        gameplayPaused = paused;

        if (sfxSources == null)
            return;

        foreach (AudioSource source in sfxSources)
        {
            if (paused)
                source.Pause();
            else
                source.UnPause();
        }
    }

    public void StopAllSFX()
    {
        if (sfxSources == null)
            return;

        foreach (AudioSource source in sfxSources)
        {
            source.Stop();
            source.clip = null;
        }
    }

    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        StopAllSFX();
        gameplayPaused = false;

        if (uiSource != null)
            uiSource.Stop();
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
