using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class UIButtonAudio : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [SerializeField] private AudioCue clickCue = AudioCue.UIClick;
    private Button button;
    private void Awake() { button = GetComponent<Button>(); }
    private void OnEnable() { button.onClick.AddListener(Click); }
    private void OnDisable() { button.onClick.RemoveListener(Click); }
    private void Click() { if (button.IsInteractable() && AudioManager.Instance != null) AudioManager.Instance.PlayCue(clickCue); }
    private void Hover() { if (button.IsInteractable() && AudioManager.Instance != null) AudioManager.Instance.PlayCue(AudioCue.UIHover); }
    public void OnPointerEnter(PointerEventData data) { Hover(); }
    public void OnSelect(BaseEventData data) { Hover(); }
}
