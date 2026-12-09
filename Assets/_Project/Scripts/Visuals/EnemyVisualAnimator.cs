using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyMovement))]
public class EnemyVisualAnimator : MonoBehaviour
{
    public enum Gait { Goblin, Wolf, Golem, Shaman }
    [SerializeField] private Gait gait;
    [SerializeField] private Transform body;
    [SerializeField] private Transform[] legs;
    [SerializeField] private Transform[] knees;
    [SerializeField] private Transform[] arms;
    [SerializeField] private Transform tail;
    [SerializeField] private Transform staff;
    [SerializeField] private float strideLength = 1.6f;
    [SerializeField] private float legSwing = 25;
    [SerializeField] private float armSwing = 20;
    [SerializeField] private float bodyBob = .035f;

    private EnemyMovement movement;
    private Vector3 lastPosition;
    private Vector3 bodyRest;
    private Quaternion bodyRotation;
    private Quaternion[] legRest, kneeRest, armRest;
    private Quaternion tailRest, staffRest;
    private float phase;
    private float idleTime;

    private void Awake()
    {
        movement = GetComponent<EnemyMovement>();
        bodyRest = body.localPosition; bodyRotation = body.localRotation;
        legRest = Cache(legs); kneeRest = Cache(knees); armRest = Cache(arms);
        if (tail != null) tailRest = tail.localRotation;
        if (staff != null) staffRest = staff.localRotation;
    }
    private static Quaternion[] Cache(Transform[] bones)
    {
        var rest = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
        return rest;
    }
    private void OnEnable() { ResetPose(); lastPosition = transform.position; }
    private void OnDisable() { ResetPose(); }
    private void ResetPose()
    {
        phase = 0; idleTime = 0;
        if (legRest == null) return;
        body.SetLocalPositionAndRotation(bodyRest, bodyRotation);
        for (int i = 0; i < legs.Length; i++) legs[i].localRotation = legRest[i];
        for (int i = 0; i < knees.Length; i++) knees[i].localRotation = kneeRest[i];
        for (int i = 0; i < arms.Length; i++) arms[i].localRotation = armRest[i];
        if (tail != null) tail.localRotation = tailRest;
        if (staff != null) staff.localRotation = staffRest;
    }
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        var delta = transform.position - lastPosition; delta.y = 0;
        lastPosition = transform.position;
        // Displacement already includes scaled time, difficulty and status effects. Do not multiply it again.
        float distance = Mathf.Min(delta.magnitude, movement.EffectiveMoveSpeed * dt * 2);
        if (movement.HasReachedEnd) distance = 0;
        phase = (phase + distance * Mathf.PI * 2 / Mathf.Max(.1f, strideLength)) % (Mathf.PI * 2);
        idleTime += dt;
        float moving = distance > .00001f ? 1 : 0;
        float wave = Mathf.Sin(phase);
        for (int i = 0; i < legs.Length; i++)
        {
            float offset = gait == Gait.Wolf ? (i < 2 ? i * .45f : Mathf.PI + (i - 2) * .45f) : i * Mathf.PI;
            float step = Mathf.Sin(phase + offset) * moving;
            legs[i].localRotation = legRest[i] * Quaternion.Euler(step * legSwing, 0, 0);
            if (i < knees.Length)
                knees[i].localRotation = kneeRest[i] * Quaternion.Euler(Mathf.Max(0, -step) * 32, 0, 0);
        }
        for (int i = 0; i < arms.Length; i++)
            arms[i].localRotation = armRest[i] * Quaternion.Euler(-Mathf.Sin(phase + i * Mathf.PI) * armSwing * moving, 0, 0);
        float bob = (gait == Gait.Wolf ? Mathf.Sin(phase * 2) * .5f + .5f : Mathf.Abs(wave)) * bodyBob * moving;
        body.localPosition = bodyRest + Vector3.up * (bob + Mathf.Sin(idleTime * 1.7f) * .006f);
        body.localRotation = bodyRotation * Quaternion.Euler(gait == Gait.Wolf ? wave * 3 * moving : 0, wave * 2 * moving,
            gait == Gait.Golem ? wave * 4 * moving : -wave * 1.7f * moving);
        if (tail != null) tail.localRotation = tailRest * Quaternion.Euler(wave * 8, Mathf.Sin(idleTime * 5) * 12, 0);
        if (staff != null) staff.localRotation = staffRest * Quaternion.Euler(wave * 3 * moving, 0, Mathf.Sin(idleTime * 2) * 2);
    }
}
