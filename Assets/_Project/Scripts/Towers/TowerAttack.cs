using System;
using UnityEngine;

[RequireComponent(typeof(TowerTargeting))]
public class TowerAttack : MonoBehaviour
{
    [Header("Tower Configuration")]
    [SerializeField] private TowerData towerData;

    [Header("References")]
    [SerializeField] private Transform firePoint;

    [Header("Target Searching")]
    [SerializeField, Min(0.01f)]
    private float searchInterval = 0.15f;

    [Header("Debug")]
    [SerializeField] private bool logAttacks = true;

    private TowerInstance instance;
    private TowerTargeting targeting;
    private ITowerAttackBehaviour attackBehaviour;
    private WarBannerAura supportAura;

    private float attackTimer;
    private float searchTimer;

    public TowerData Data => towerData;
    public float EffectiveDamage => instance != null ? instance.Damage : towerData.Damage;
    public float EffectiveRange => instance != null ? instance.AttackRange : towerData.AttackRange;
    private float BaseCooldown => instance != null ? instance.AttackCooldown : towerData.AttackCooldown;
    public float AttackSpeedMultiplier => supportAura != null ? 1f : WarBannerAura.GetAttackSpeedMultiplier(instance);
    public float EffectiveCooldown => BaseCooldown / AttackSpeedMultiplier;

    public event Action<EnemyHealth> TargetAcquired;
    public event Action<EnemyHealth> AttackSucceeded;

    private void Awake()
    {
        instance = GetComponent<TowerInstance>();
        targeting = GetComponent<TowerTargeting>();
        supportAura = GetComponent<WarBannerAura>();

        attackBehaviour =
            GetComponent<ITowerAttackBehaviour>();

        if (towerData == null)
        {
            Debug.LogError(
                "TowerAttack requires TowerData.",
                this);

            enabled = false;
            return;
        }

        if (attackBehaviour == null && supportAura == null)
        {
            Debug.LogError(
                "Tower requires an attack behaviour.",
                this);

            enabled = false;
        }
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;

        if (supportAura != null || deltaTime <= 0f ||
            (instance != null && !instance.CanOperate))
            return;

        attackTimer = Mathf.Max(
            0f, attackTimer - deltaTime * AttackSpeedMultiplier);

        searchTimer = Mathf.Max(
            0f, searchTimer - deltaTime);

        if (attackTimer > 0f ||
            searchTimer > 0f)
        {
            return;
        }

        EnemyHealth target = targeting.FindTarget(
            EffectiveRange);

        if (target == null)
        {
            searchTimer = searchInterval;
            return;
        }

        TargetAcquired?.Invoke(target);

        if (Attack(target))
        {
            // Store remaining cooldown in base-speed seconds.
            attackTimer = BaseCooldown;
        }
        else
        {
            searchTimer = searchInterval;
        }
    }

    private bool Attack(EnemyHealth target)
    {
        if (target == null ||
            target.IsDead ||
            !target.isActiveAndEnabled)
        {
            return false;
        }

        Vector3 origin = firePoint != null
            ? firePoint.position
            : transform.position + Vector3.up * 1.5f;

        Vector3 targetPosition =
            target.transform.position + Vector3.up;

        float damage = EffectiveDamage;
        bool attackSucceeded =
            attackBehaviour.TryAttack(
                target,
                origin,
                damage);

        if (!attackSucceeded)
            return false;

        AttackSucceeded?.Invoke(target);

        Debug.DrawLine(
            origin,
            targetPosition,
            Color.yellow,
            0.2f);

        if (logAttacks)
        {
            Debug.Log(
                $"{towerData.TowerName} attacked " +
                $"{target.name}. " +
                $"Attack damage: {damage}. " +
                $"Current HP: {target.CurrentHealth}/" +
                $"{target.MaxHealth}");
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (towerData == null)
            return;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            Application.isPlaying ? EffectiveRange : towerData.AttackRange);
    }
}
