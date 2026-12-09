using UnityEngine;

[RequireComponent(typeof(TowerAttack))]
public class TowerVisualFeedback : MonoBehaviour
{
    [SerializeField] private Transform yawPivot;
    [SerializeField] private Transform pitchPivot;
    [SerializeField] private Transform recoilTransform;
    [SerializeField] private Transform floatingCrystal;
    [SerializeField] private Transform firePoint;
    [SerializeField] private PooledCombatEffect firingEffect;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float recoilDistance = .18f;
    [SerializeField] private float recoveryTime = .25f;

    private TowerAttack attack;
    private CombatEffectPool effectPool;
    private EnemyHealth target;
    private EnemyVisualFeedback targetVisual;
    private uint targetLife;
    private Vector3 recoilRest;
    private Vector3 crystalRest;
    private Vector3 crystalScale;
    private Quaternion crystalRotation;
    private float pulse;
    private float phase;

    private void Awake()
    {
        attack = GetComponent<TowerAttack>();
        effectPool = FindFirstObjectByType<CombatEffectPool>();
        if (recoilTransform != null) recoilRest = recoilTransform.localPosition;
        if (floatingCrystal != null)
        {
            crystalRest = floatingCrystal.localPosition;
            crystalScale = floatingCrystal.localScale;
            crystalRotation = floatingCrystal.localRotation;
        }
    }

    private void OnEnable()
    {
        attack.TargetAcquired += PrepareShot;
        attack.AttackSucceeded += HandleAttack;
    }

    private void OnDisable()
    {
        attack.TargetAcquired -= PrepareShot;
        attack.AttackSucceeded -= HandleAttack;
    }

    private void PrepareShot(EnemyHealth enemy)
    {
        target = enemy;
        targetVisual = enemy.GetComponent<EnemyVisualFeedback>();
        targetLife = enemy.LifeVersion;
        Aim(true);
    }

    private void HandleAttack(EnemyHealth enemy)
    {
        pulse = 1f;
        if (effectPool != null && firePoint != null)
            effectPool.Play(firingEffect, firePoint.position, firePoint.rotation);
    }

    private void Update()
    {
        float delta = Time.deltaTime;
        if (delta <= 0) return;
        phase += delta;
        Aim(false);
        pulse = Mathf.MoveTowards(pulse, 0, delta / Mathf.Max(.01f, recoveryTime));
        if (recoilTransform != null)
            recoilTransform.localPosition = recoilRest + Vector3.back * (recoilDistance * pulse);
        if (floatingCrystal != null)
        {
            floatingCrystal.localPosition = crystalRest + Vector3.up * (Mathf.Sin(phase * 2) * .08f);
            floatingCrystal.localRotation = crystalRotation * Quaternion.Euler(0, phase * 30, 0);
            floatingCrystal.localScale = crystalScale * (1 + pulse * .15f);
        }
    }

    private void Aim(bool immediate)
    {
        if (yawPivot == null || target == null || !target.isActiveAndEnabled ||
            target.IsDead || target.LifeVersion != targetLife) return;
        Vector3 aimPoint = targetVisual != null ? targetVisual.ImpactPosition : target.transform.position + Vector3.up;
        Vector3 direction = aimPoint - yawPivot.position;
        direction.y = 0;
        if (direction.sqrMagnitude < .0001f) return;
        Quaternion rotation = Quaternion.LookRotation(direction);
        yawPivot.rotation = immediate ? rotation :
            Quaternion.RotateTowards(yawPivot.rotation, rotation, turnSpeed * Time.deltaTime);
        if (pitchPivot != null)
        {
            Vector3 localDirection = yawPivot.InverseTransformDirection(aimPoint - pitchPivot.position);
            float pitch = -Mathf.Atan2(localDirection.y,
                new Vector2(localDirection.x, localDirection.z).magnitude) * Mathf.Rad2Deg;
            Quaternion localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -70, 70), 0, 0);
            pitchPivot.localRotation = immediate ? localRotation :
                Quaternion.RotateTowards(pitchPivot.localRotation, localRotation, turnSpeed * Time.deltaTime);
        }
    }
}
