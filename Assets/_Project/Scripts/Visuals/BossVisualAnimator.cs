using UnityEngine;

// Runs after the shared displacement gait. Only secondary visual pivots are changed.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(BossAbilityController))]
public sealed class BossVisualAnimator : MonoBehaviour
{
    [SerializeField] private Transform crown;
    [SerializeField] private Transform cape;
    [SerializeField] private Transform head;
    [SerializeField] private Transform commandArm;
    private BossAbilityController ability;
    private Quaternion crownRest, capeRest, headRest;
    private float elapsed, commandRemaining;

    private void Awake()
    {
        ability = GetComponent<BossAbilityController>();
        if (crown != null) crownRest = crown.localRotation;
        if (cape != null) capeRest = cape.localRotation;
        if (head != null) headRest = head.localRotation;
    }
    private void OnEnable() { ResetPose(); ability.AbilityActivated += Activate; }
    private void OnDisable() { ability.AbilityActivated -= Activate; ResetPose(); }
    private void Activate(BossAbilityController source) { commandRemaining = .65f; }
    private void ResetPose()
    {
        elapsed = commandRemaining = 0;
        if (crown != null) crown.localRotation = crownRest;
        if (cape != null) cape.localRotation = capeRest;
        if (head != null) head.localRotation = headRest;
    }
    private void LateUpdate()
    {
        if (Time.deltaTime <= 0) return;
        elapsed += Time.deltaTime;
        commandRemaining = Mathf.Max(0, commandRemaining - Time.deltaTime);
        if (crown != null) crown.localRotation = crownRest * Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 3) * 2);
        if (cape != null) cape.localRotation = capeRest * Quaternion.Euler(5 + Mathf.Sin(elapsed * 3.5f) * 5, 0, Mathf.Sin(elapsed * 2) * 2);
        if (head != null) head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(elapsed * 4) * (ability.IsSpeedBurstActive ? 5 : 2), Mathf.Sin(elapsed * 2) * 2, 0);
        if (commandArm != null && commandRemaining > 0)
            commandArm.localRotation *= Quaternion.Euler(-75 * Mathf.Sin(commandRemaining / .65f * Mathf.PI), 0, -12);
    }
}
