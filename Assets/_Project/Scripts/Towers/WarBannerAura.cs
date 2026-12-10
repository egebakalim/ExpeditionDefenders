using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TowerInstance))]
public class WarBannerAura : MonoBehaviour
{
    private static readonly Unity.Profiling.ProfilerMarker PerformanceMarker = new Unity.Profiling.ProfilerMarker("ED.BannerQuery");

    [Header("Attack Speed Bonuses (fractions)")]
    [SerializeField, Range(0f, 1f)] private float level1Bonus = .2f;
    [SerializeField, Range(0f, 1f)] private float level2Bonus = .3f;
    [SerializeField, Range(0f, 1f)] private float level3Bonus = .4f;

    private static readonly HashSet<WarBannerAura> activeBanners = new();
    private TowerInstance instance;

    public float Radius => instance != null ? instance.AttackRange : 0f;
    public float AttackSpeedBonus => BonusForLevel(instance != null ? instance.Level : 1);

    public float BonusForLevel(int level)
    {
        return Mathf.Clamp01(level >= 3 ? level3Bonus : level == 2 ? level2Bonus : level1Bonus);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => activeBanners.Clear();

    private void Awake() => instance = GetComponent<TowerInstance>();
    private void OnEnable() => activeBanners.Add(this);
    private void OnDisable() => activeBanners.Remove(this);
    private void OnDestroy() => activeBanners.Remove(this);

    // Pure query: no permanent modifications to shared TowerData or target towers.
    public static float GetAttackSpeedMultiplier(TowerInstance receiver)
    {
        using var performanceSample = PerformanceMarker.Auto();
        if (receiver == null || !receiver.IsConstructed || receiver.IsSold ||
            !receiver.isActiveAndEnabled || receiver.GetComponent<WarBannerAura>() != null)
            return 1f;

        float strongest = 0f;
        foreach (WarBannerAura banner in activeBanners)
        {
            if (banner == null || !banner.isActiveAndEnabled || banner.instance == null ||
                !banner.instance.IsConstructed || banner.instance.IsSold ||
                !banner.instance.isActiveAndEnabled || banner.gameObject.scene != receiver.gameObject.scene)
                continue;

            float radius = banner.Radius;
            if (radius <= 0f) continue;
            if ((receiver.transform.position - banner.transform.position).sqrMagnitude > radius * radius)
                continue;

            strongest = Mathf.Max(strongest, banner.AttackSpeedBonus);
        }
        return 1f + strongest;
    }
}
