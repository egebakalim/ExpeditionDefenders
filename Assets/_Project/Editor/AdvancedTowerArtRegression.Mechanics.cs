using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class AdvancedTowerArtRegression
{
    static IEnumerator Mechanics()
    {
        var archer = towers[0]; var arcane = towers[3]; var banner = towers[4]; var storm = towers[5];
        foreach (var tower in towers)
        {
            var data = tower.Data; var preview = Object.Instantiate(data.PreviewPrefab); var previewMeshes = preview.GetComponentsInChildren<MeshFilter>(true).Select(m => m.sharedMesh).ToArray();
            Check(preview.GetComponentsInChildren<MonoBehaviour>(true).Length == 0 && preview.GetComponentsInChildren<Collider>(true).Length == 0, data.TowerName + ": preview has no combat/aura/economy scripts or colliders");
            Check(previewMeshes.Length > 0 && previewMeshes.All(m => tower.GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh == m)), data.TowerName + ": preview uses the same authored model meshes"); Object.Destroy(preview);
            Check(tower.GetComponentsInChildren<Collider>(true).Length == 2 && tower.GetComponent<BoxCollider>().size.x == data.Footprint.x && tower.GetComponent<BoxCollider>().size.z == data.Footprint.y, data.TowerName + ": original footprint and two placement/selection colliders retained");
        }
        var arc = arcane.GetComponent<ArcaneAttack>(); Vector3 from = Field<Transform>(arcane.GetComponent<TowerAttack>(), "firePoint").position;
        Vector3 capturedFrom = default, capturedTo = default; bool bossFlag = false; int beams = 0;
        Action<Vector3, Vector3, bool> shot = (a, b, boss) => { capturedFrom = a; capturedTo = b; bossFlag = boss; beams++; }; arc.BeamFired += shot;
        var normal = Enemy(arcane.transform.position + Vector3.forward * 3); var impact = normal.GetComponent<EnemyVisualFeedback>().ImpactPosition;
        Check(arc.TryAttack(normal, from, arcane.Damage) && normal.CurrentHealth == 65 && beams == 1 && !bossFlag, "Arcane L1 normal damage remains35, successful presentation emits once");
        Check(capturedFrom == from && capturedTo == impact && ActiveSegments().Any(l => l.GetPosition(0) == from && l.GetPosition(l.positionCount - 1) == impact), "Arcane pooled beam uses the actual captured origin and enemy impact point");
        var bossEnemy = Boss(15, arcane.transform.position + Vector3.forward * 3.8f); float hp = bossEnemy.CurrentHealth;
        Check(arc.TryAttack(bossEnemy, from, 35) && Mathf.Approximately(bossEnemy.CurrentHealth, hp - 52.5f) && bossFlag, "Arcane boss multiplier2 and Ancient Golem resistance25% remain authoritative");
        var bossStrong = Field<PooledCombatEffect>(arcane.GetComponent<TowerEnergyFeedback>(), "bossImpact"); Check(Object.FindObjectsByType<PooledCombatEffect>(FindObjectsSortMode.None).Any(e => e.SourcePrefab == bossStrong), "Boss attack requests the stronger pooled impact family");
        ClearEnemies(); normal = Enemy(new Vector3(7, 0, 5)); normal.TakeDamage(90); impact = normal.GetComponent<EnemyVisualFeedback>().ImpactPosition; uint life = normal.LifeVersion;
        Check(arc.TryAttack(normal, from, 35) && !normal.gameObject.activeSelf && capturedTo == impact, "Lethal Arcane damage pools enemy immediately but still emits original captured impact");
        var dead = normal; EnemyHealth reused = null; var spawned = new List<EnemyHealth>();
        for (int i = 0; i < 64 && reused == null; i++) { var e = Enemy(new Vector3(14 + i, 0, 15)); spawned.Add(e); if (e == dead) reused = e; }
        Check(reused != null && reused.LifeVersion != life && reused.CurrentHealth == 100 && capturedTo == impact, "Pooled enemy reuse restores health and does not move a previously captured beam endpoint"); ClearEnemies(); arc.BeamFired -= shot;
        foreach (var x in Wait(.7f)) yield return x;
        var chain = storm.GetComponent<StormAttack>(); from = Field<Transform>(storm.GetComponent<TowerAttack>(), "firePoint").position;
        var enemies = new List<EnemyHealth>(); for (int i = 0; i < 5; i++) enemies.Add(Enemy(new Vector3(i * 2.5f, 0, 0)));
        // Duplicate colliders must not add duplicate links.
        var extra = enemies[1].gameObject.AddComponent<SphereCollider>(); extra.isTrigger = true; extra.radius = .3f;
        var segments = new List<(Vector3 from, Vector3 to)>(); Action<Vector3, Vector3> link = (a, b) => segments.Add((a, b)); chain.LightningSegmentFired += link;
        var expected = enemies.Select(e => e.GetComponent<EnemyVisualFeedback>().ImpactPosition).ToArray();
        Check(chain.TryAttack(enemies[0], from, 40), "Storm actual chain accepts valid target");
        float[] remaining = { 60, 72, 80.4f, 86.28f, 100 };
        for (int i = 0; i < 5; i++) Check(Mathf.Abs(enemies[i].CurrentHealth - remaining[i]) < .001f, "Storm target" + i + ":40damage with.7 falloff, max4 unique targets");
        Check(segments.Count == 4 && segments.Select(s => s.to).Distinct().Count() == 4 && segments[0].from == from && Enumerable.Range(0, 4).All(i => segments[i].to == expected[i] && (i == 0 || segments[i].from == expected[i - 1])), "Lightning follows actual successful nearest-neighbor order, no duplicate hits or extra physics search");
        Check(ActiveSegments().Count(l => l.name == "Captured Segment") >= 4 && ActiveSegments().Where(l => l.positionCount == 13).Any(l => Vector3.Distance(l.GetPosition(5), Vector3.Lerp(l.GetPosition(0), l.GetPosition(12), 5f / 12)) > .01f), "Pooled lightning has bounded jagged segments with exact endpoints");
        Check(Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Count(l => l.enabled && l.name == "Segment Outline" && l.positionCount == 13) >= 4, "Captured lightning has matching pooled dark outlines for snow/terrain contrast");
        foreach (var x in Capture("Storm-ActualChain")) yield return x; Object.Destroy(extra); ClearEnemies(); segments.Clear();
        var first = Enemy(new Vector3(0, 0, 0)); var second = Enemy(new Vector3(2, 0, 0)); var third = Enemy(new Vector3(4, 0, 0));
        // Recycle the upcoming link inside the first hit's synchronous health callback.
        var oldSecondLife = second.LifeVersion; EnemyHealth nextLife = null;
        Action<EnemyHealth> recycle = null; recycle = e =>
        {
            e.OnHealthChanged -= recycle; second.TakeDamage(10000);
            for (int i = 0; i < 64 && nextLife == null; i++) { var fresh = Enemy(new Vector3(30 + i, 0, 20)); if (fresh == second) nextLife = fresh; }
        };
        first.OnHealthChanged += recycle; chain.TryAttack(first, from, 40);
        Check(nextLife != null && nextLife.LifeVersion != oldSecondLife && nextLife.CurrentHealth == 100 && third.CurrentHealth == 100 && segments.Count == 1, "Storm refuses a recycled upcoming life and emits no stale segment or damage beyond the invalid link"); ClearEnemies(); chain.LightningSegmentFired -= link;
        var origin = banner.transform.position; archer.transform.position = origin + Vector3.left * 3; arcane.transform.position = origin + Vector3.forward * 3.5f; storm.transform.position = origin + Vector3.right * 3.5f;
        foreach (var x in Wait(.15f)) yield return x;
        var buff = archer.GetComponent<TowerSupportVisual>(); var aura = banner.GetComponent<TowerSupportVisual>();
        Check(Mathf.Approximately(archer.GetComponent<TowerAttack>().AttackSpeedMultiplier, 1.2f) && Mathf.Approximately(buff.DisplayedMultiplier, 1.2f), "Banner buffs offensive tower and its single visual indicator by actual20%");
        Check(buff.DisplayedRadius > archer.Data.Footprint.magnitude * .5f && Field<MeshRenderer>(buff, "emblem").transform.localPosition.z < -archer.Data.Footprint.y * .5f, "Receiver halo and crest remain visible outside opaque foundation bounds without colliders");
        Check(aura.DisplayedRadius == banner.AttackRange && aura.DisplayedRadius == 5, "L1 banner ground aura matches actual5-unit radius");
        Check(banner.TryUpgrade() && banner.Level == 2, "Banner purchase upgrade uses existing transaction"); foreach (var x in Wait(.15f)) yield return x;
        Check(aura.DisplayedRadius == 6 && Mathf.Approximately(buff.DisplayedMultiplier, 1.3f), "Banner L2 aura/receiver feedback update to radius6/30%");
        var stronger = Build("WarBanner"); stronger.transform.position = origin + Vector3.back * 3.4f; stronger.TryUpgrade(); stronger.TryUpgrade(); foreach (var x in Wait(.15f)) yield return x;
        Check(Mathf.Approximately(buff.DisplayedMultiplier, 1.4f) && archer.GetComponents<TowerSupportVisual>().Length == 1 && archer.GetComponent<TowerAttack>().AttackSpeedMultiplier == 1.4f, "Overlapping banners show only strongest40% contribution without stacking indicators");
        CameraPose(origin, 9); foreach (var x in Frames()) yield return x; foreach (var x in Capture("Banner-Supporting-Towers")) yield return x;
        int beforeSell = gold.CurrentGold, refund = stronger.SellValue; Check(stronger.TrySell() && gold.CurrentGold == beforeSell + refund, "Selling strongest banner refunds the existing70% investment once"); foreach (var x in Wait(.15f)) yield return x;
        Check(Mathf.Approximately(buff.DisplayedMultiplier, 1.3f), "Selling stronger banner correctly reveals weaker30% visual contribution");
        banner.GetComponent<WarBannerAura>().enabled = false; foreach (var x in Wait(.15f)) yield return x;
        Check(buff.DisplayedMultiplier == 1 && !Field<LineRenderer>(buff, "ring").enabled && !Field<LineRenderer>(aura, "ring").enabled, "Disabling last banner clears receiver and source aura indicators"); banner.GetComponent<WarBannerAura>().enabled = true;
        foreach (var t in new[] { arcane, banner, storm })
        {
            var footprint = t.GetComponent<BoxCollider>().size; int colliders = t.GetComponentsInChildren<Collider>(true).Length;
            while (t.Level < 3) Check(t.TryUpgrade(), t.Data.TowerName + ": next paid upgrade succeeds");
            Check(Field<GameObject>(t.GetComponent<TowerArtAnimator>(), "level2").activeSelf && Field<GameObject>(t.GetComponent<TowerArtAnimator>(), "level3").activeSelf && t.GetComponentsInChildren<Collider>(true).Length == colliders && t.GetComponent<BoxCollider>().size == footprint, t.Data.TowerName + ": L3 ornaments/gems change artwork without changing footprint/colliders");
        }
        foreach (var x in Wait(.15f)) yield return x; Check(aura.DisplayedRadius == 7 && buff.DisplayedMultiplier == 1.4f, "L3 banner aura radius7 and40% contribution match real gameplay");
        CameraPose(origin, 9); foreach (var x in Frames()) yield return x; foreach (var x in Capture("Advanced-Level3")) yield return x;
        bossEnemy = Boss(15, arcane.transform.position + Vector3.left * 3); hp = bossEnemy.CurrentHealth;
        CameraPose((arcane.transform.position + bossEnemy.transform.position) * .5f, 8.5f);
        foreach (var x in Wait(2.2f)) yield return x; // Let the boss announcement finish before the combat capture.
        arcane.GetComponent<TowerAttack>().enabled = true;
        foreach (var x in Until(() => bossEnemy.CurrentHealth < hp, "actual automatic upgraded Arcane attack")) yield return x; arcane.GetComponent<TowerAttack>().enabled = false;
        Check(Mathf.Approximately(bossEnemy.CurrentHealth, hp - 105), "Automatic L3 Arcane attack preserves70x2x.75 damage and firing animation path");
        foreach (var x in Capture("Arcane-Attacking-Boss")) yield return x; ClearEnemies();
        // Existing projectile families and slow feedback still operate with the extended effect lifecycle.
        for (int i = 0; i < 3; i++)
        {
            var e = Enemy(towers[i].transform.position + Vector3.forward * 2); float initial = e.CurrentHealth; var behavior = towers[i].GetComponent<ITowerAttackBehaviour>();
            Check(behavior.TryAttack(e, Field<Transform>(towers[i].GetComponent<TowerAttack>(), "firePoint").position, towers[i].Damage), Kinds[i] + ": existing projectile attack launches");
            foreach (var x in Until(() => e.CurrentHealth < initial, Kinds[i] + " projectile impact")) yield return x;
            Check(Mathf.Approximately(e.CurrentHealth, initial - towers[i].Damage), Kinds[i] + ": projectile still deals configured damage");
            if (i == 2) Check(e.GetComponent<EnemyStatusEffects>().IsSlowed, "Frost slow/indicator remains active"); ClearEnemies();
        }
        foreach (var x in Wait(1.3f)) yield return x; int stableCount = pool.TotalCount;
        var fx = Field<PooledCombatEffect>(arcane.GetComponent<TowerEnergyFeedback>(), "beam");
        for (int i = 0; i < 12; i++) { pool.PlaySegment(fx, Vector3.zero, Vector3.forward * 4); foreach (var x in Wait(.28f)) yield return x; }
        Check(pool.TotalCount == stableCount && pool.ActiveCount == 0, "Steady repeated beam attacks reuse prewarmed effects without growth/Instantiate per attack");
        pool.PlaySegment(fx, Vector3.one, Vector3.right * 4); var live = Object.FindObjectsByType<PooledCombatEffect>(FindObjectsSortMode.None).First(e => e.SourcePrefab == fx); float elapsed = Field<float>(live, "elapsed");
        game.SetDoubleSpeed(); game.Pause(); var crystal = Field<Transform>(arcane.GetComponent<TowerVisualFeedback>(), "floatingCrystal"); Vector3 scale = crystal.localScale; Quaternion rotation = crystal.localRotation;
        foreach (var x in Wait(.2f, true)) yield return x;
        Check(Field<float>(live, "elapsed") == elapsed && crystal.localScale == scale && crystal.localRotation == rotation, "Pause freezes pooled beam and tower animation using scaled time");
        game.Resume(); Check(Time.timeScale == 2 && game.SelectedSpeed == 2, "Resume preserves selected2x simulation"); foreach (var x in Wait(.15f, true)) yield return x;
        Check(!live.gameObject.activeSelf, "2x simulation finishes and returns the beam to its pool"); game.SetNormalSpeed();
        pool.PlaySegment(fx, from, capturedTo); beforeSell = gold.CurrentGold; refund = arcane.SellValue; var oldBeam = Object.FindObjectsByType<PooledCombatEffect>(FindObjectsSortMode.None).First(e => e.SourcePrefab == fx);
        Check(arcane.TrySell() && gold.CurrentGold == beforeSell + refund && oldBeam.gameObject.activeSelf, "Sold tower refunds once while its independent pooled beam survives"); foreach (var x in Wait(.3f)) yield return x; Check(!oldBeam.gameObject.activeSelf, "Independent beam finishes normally after its source tower is sold");
        var oldPool = pool; var oldGame = game; var oldRing = Field<LineRenderer>(buff, "ring"); game.RestartExpedition();
        foreach (var x in Until(() => oldGame == null && Find<GameManager>() != null, "real gameplay restart")) yield return x;
        Check(oldPool == null && oldRing == null && Find<CombatEffectPool>().ActiveCount == 0 && Object.FindObjectsByType<TowerSupportVisual>(FindObjectsSortMode.None).Length == 0, "Restart destroys old effects and buff indicators; no contributions persist");
        Check(SceneManager.GetActiveScene().buildIndex == 1 && Time.timeScale == 1 && Find<GoldManager>().CurrentGold == 350, "Actual restart retains gameplay scene1, resets350gold and1x");
        SceneManager.LoadScene("MainMenu"); foreach (var x in Frames(5)) yield return x;
        var menu = Find<MainMenuUI>(); Field<Button>(menu, "collectionButton").onClick.Invoke(); foreach (var x in Frames()) yield return x;
        Check(Object.FindObjectsByType<TowerCardUI>(FindObjectsSortMode.None).Length == 6 && Object.FindObjectsByType<TowerSigilGraphic>(FindObjectsSortMode.None).Length >= 6, "Updated six final identity sigils appear in actual collection without changing data"); foreach (var x in Capture("Collection")) yield return x;
        Field<Button>(menu, "summoningButton").onClick.Invoke(); foreach (var x in Frames()) yield return x;
        Check(!Field<Button>(Find<TowerSummoningUI>(), "summonButton").interactable && Field<TMP_Text>(Find<TowerSummoningUI>(), "status").text.Contains("complete"), "Summoning correctly presents persisted completed collection after visual integration");
    }
    static LineRenderer[] ActiveSegments() => Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l => l.enabled && l.gameObject.activeInHierarchy && l.name == "Captured Segment").ToArray();
}
