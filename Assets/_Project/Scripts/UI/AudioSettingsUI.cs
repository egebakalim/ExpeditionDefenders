using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Reused by both scenes. AudioManager remains the only owner of preferences/mixer values.
public sealed class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private Slider master, music, sfx, ui;
    [SerializeField] private TMP_Text[] percentages;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Button closeButton;
    private AudioManager audioService;
    public bool IsReady { get; private set; }
    public event Action Closed;
    private void OnEnable()
    {
        IsReady = false; SetInteractable(false);
        master.onValueChanged.AddListener(Master); music.onValueChanged.AddListener(Music); sfx.onValueChanged.AddListener(SFX); ui.onValueChanged.AddListener(UI);
        closeButton.onClick.AddListener(Close); StartCoroutine(Bind());
    }
    private IEnumerator Bind()
    {
        status.text = "Loading audio preferences...";
        float deadline = Time.realtimeSinceStartup + 5;
        while ((AudioManager.Instance == null || !AudioManager.Instance.HasLoadedVolumeSettings) && Time.realtimeSinceStartup < deadline) yield return null;
        audioService = AudioManager.Instance;
        if (audioService == null || !audioService.HasLoadedVolumeSettings) { status.text = "Audio settings unavailable. The audio service could not initialize."; yield break; }
        master.SetValueWithoutNotify(audioService.MasterVolume); music.SetValueWithoutNotify(audioService.MusicVolume); sfx.SetValueWithoutNotify(audioService.SFXVolume); ui.SetValueWithoutNotify(audioService.UIVolume);
        IsReady = true; SetInteractable(true); Percentages(); status.text = "Changes are saved automatically.";
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(master.gameObject);
    }
    private void OnDisable()
    {
        StopAllCoroutines(); master.onValueChanged.RemoveListener(Master); music.onValueChanged.RemoveListener(Music); sfx.onValueChanged.RemoveListener(SFX); ui.onValueChanged.RemoveListener(UI);
        closeButton.onClick.RemoveListener(Close); if (IsReady && audioService != null) audioService.SaveVolumeSettings(); IsReady = false;
    }
    private void SetInteractable(bool value) { master.interactable = music.interactable = sfx.interactable = ui.interactable = value; }
    private void Percentages()
    { float[] values = { master.value, music.value, sfx.value, ui.value }; for (int i = 0; i < values.Length; i++) percentages[i].SetText("{0}%", Mathf.RoundToInt(values[i] * 100)); }
    private void Master(float value) { if (IsReady) { audioService.SetMasterVolume(value); Changed(); } }
    private void Music(float value) { if (IsReady) { audioService.SetMusicVolume(value); Changed(); } }
    private void SFX(float value) { if (IsReady) { audioService.SetSFXVolume(value); Changed(); } }
    private void UI(float value) { if (IsReady) { audioService.SetUIVolume(value); Changed(); } }
    private void Changed() { Percentages(); audioService.SaveVolumeSettings(); }
    private void Close() { if (Closed != null) Closed.Invoke(); else gameObject.SetActive(false); }
}
