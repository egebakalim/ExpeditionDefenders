using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class GameAudioRegression
{
    static EnemyHealth Enemy(Vector3 position)
    { var e = spawner.SpawnEnemy(); e.enabled = false; e.transform.position = position; Physics.SyncTransforms(); return e.GetComponent<EnemyHealth>(); }
    static void ClearEnemies() { foreach (var h in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) h.TakeDamage(1000000); }
    static TowerInstance Build(string kind)
    {
        var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Project/ScriptableObjects/Towers/TD_" + kind + ".asset");
        placement.BeginPlacement(data); typeof(GroundPointer).GetProperty("GroundNormal").SetValue(Find<GroundPointer>(), Vector3.up); Physics.SyncTransforms(); Vector3? site = null;
        for (float z = -15; z <= 15 && !site.HasValue; z += 3.4f) for (float x = -15; x <= 15; x += 3.4f) if ((bool)Call(placement, "IsPlacementValid", new Vector3(x, 0, z))) { site = new Vector3(x, 0, z); break; }
        if (!site.HasValue) throw new Exception("No valid site for " + kind);
        TowerInstance result = null; Action<TowerInstance> built = value => result = value; placement.TowerConstructed += built; int before = gold.CurrentGold;
        Call(placement, "PlaceTower", site.Value); placement.TowerConstructed -= built; placement.CancelPlacement();
        Check(result != null && result.IsConstructed && before - gold.CurrentGold == data.Cost, kind + ": actual free-form placement/purchase transaction succeeds");
        result.GetComponent<TowerAttack>().enabled = false; return result;
    }
    static IEnumerable Gameplay()
    {
        // Every offensive tower goes through real TowerAttack.LateUpdate target acquisition and cooldown.
        string[] kinds = { "Archer", "Cannon", "Frost", "Arcane", "Storm", "WarBanner" };
        AudioCue[] fires = { AudioCue.ArcherFire, AudioCue.CannonFire, AudioCue.FrostFire, AudioCue.ArcaneFire, AudioCue.StormFire, AudioCue.BannerActivate };
        AudioCue[] impacts = { AudioCue.ArcherImpact, AudioCue.CannonImpact, AudioCue.FrostImpact, AudioCue.ArcaneImpact, AudioCue.StormImpact };
        TowerInstance archer = null;
        for (int i = 0; i < kinds.Length; i++)
        {
            audio.StopAllSFX(); foreach (var x in Wait(.12f)) yield return x;
            int built = audio.PlayCount(AudioCue.Build), fired = audio.PlayCount(fires[i]); var tower = Build(kinds[i]);
            Check(audio.PlayCount(AudioCue.Build) == built + 1, kinds[i] + ": confirmed construction audio once");
            if (i == 0) archer = tower;
            if (i < 5)
            {
                int impact = audio.PlayCount(impacts[i]); var enemy = Enemy(tower.transform.position + Vector3.right * 2.5f); float hp = enemy.CurrentHealth;
                if (i == 4) { Enemy(enemy.transform.position + Vector3.forward); Enemy(enemy.transform.position + Vector3.forward * 2); }
                tower.GetComponent<TowerAttack>().enabled = true;
                foreach (var x in Until(() => audio.PlayCount(fires[i]) > fired, kinds[i] + " actual attack")) yield return x;
                tower.GetComponent<TowerAttack>().enabled = false;
                foreach (var x in Until(() => audio.PlayCount(impacts[i]) > impact, kinds[i] + " actual impact")) yield return x;
                Check(enemy.IsDead || enemy.CurrentHealth < hp, kinds[i] + ": confirmed impact follows actual damage");
                if (i == 4) Check(audio.PlayCount(AudioCue.StormFire) == fired + 1 && audio.PlayCount(AudioCue.StormImpact) == impact + 1, "Three-link Storm produces one discharge and rate-limited secondary cue");
                ClearEnemies();
            }
            else
            {
                Check(audio.PlayCount(AudioCue.BannerActivate) == fired + 1, "Paid Banner activation plays once");
                foreach (var x in Wait(.3f)) yield return x;
                Check(audio.PlayCount(AudioCue.BannerActivate) == fired + 1, "Continuous Banner aura does not emit per-frame sounds");
            }
        }
        audio.StopAllSFX(); foreach (var x in Wait(.5f)) yield return x;
        var sceneObserver = Find<SceneAudioController>(); sceneObserver.enabled = false; sceneObserver.enabled = true;
        foreach (var x in Frames()) yield return x;
        placement.BeginPlacement(archer.Data); int invalid = audio.PlayCount(AudioCue.Invalid);
        Call(placement, "PlaceTower", archer.transform.position); Call(placement, "PlaceTower", archer.transform.position); placement.CancelPlacement();
        Check(audio.PlayCount(AudioCue.Invalid) == invalid + 1, "Overlapping construction attempts emit one rate-limited invalid-location cue");
        int upgraded = audio.PlayCount(AudioCue.Upgrade); Check(archer.TryUpgrade() && audio.PlayCount(AudioCue.Upgrade) == upgraded + 1, "Observer rebind preserves committed upgrade cue with no duplicate subscriptions");
        int balance = gold.CurrentGold; gold.TrySpend(balance); upgraded = audio.PlayCount(AudioCue.Upgrade);
        Check(!archer.TryUpgrade() && audio.PlayCount(AudioCue.Upgrade) == upgraded, "Rejected upgrade emits no upgrade success");
        placement.BeginPlacement(archer.Data); int insufficient = audio.PlayCount(AudioCue.InsufficientGold);
        var spot = new Vector3(20, 0, 20); // Find a valid empty location before testing funds.
        for (int z = -20; z < 20; z += 3) for (int x = -20; x < 20; x += 3) if ((bool)Call(placement, "IsPlacementValid", new Vector3(x, 0, z))) spot = new Vector3(x, 0, z);
        Call(placement, "PlaceTower", spot); Call(placement, "PlaceTower", spot);
        Check(audio.PlayCount(AudioCue.InsufficientGold) == insufficient + 1, "Repeated insufficient-gold attempts rate-limit rejection audio"); placement.CancelPlacement(); gold.AddGold(balance);
        foreach (var x in Wait(.4f)) yield return x; audio.StopAllSFX();
        // Miss: kill the launch target before the pooled projectile updates.
        var attack = archer.GetComponent<ArcherAttack>(); var origin = Field<Transform>(archer.GetComponent<TowerAttack>(), "firePoint").position;
        var target = Enemy(archer.transform.position + Vector3.right * 5); int hitCount = audio.PlayCount(AudioCue.ArcherImpact);
        Check(attack.TryAttack(target, origin, 1), "Real pooled arrow launches for miss fixture"); target.TakeDamage(100000);
        foreach (var x in Wait(.4f)) yield return x;
        Check(audio.PlayCount(AudioCue.ArcherImpact) == hitCount, "Lost/recycled target produces no successful-hit cue");
        audio.StopAllSFX(); foreach (var x in Wait(.2f)) yield return x;
        target = Enemy(archer.transform.position + Vector3.right * 5); hitCount = audio.PlayCount(AudioCue.ArcherImpact); int sales = audio.PlayCount(AudioCue.Sell); int beforeSale = gold.CurrentGold, refund = archer.SellValue;
        Check(attack.TryAttack(target, origin, 1), "Real arrow launches before sale"); Check(archer.TrySell() && gold.CurrentGold == beforeSale + refund && audio.PlayCount(AudioCue.Sell) == sales + 1, "Confirmed sale/refund plays once after tower deactivation");
        foreach (var x in Until(() => audio.PlayCount(AudioCue.ArcherImpact) == hitCount + 1, "sold tower projectile impact")) yield return x;
        Check(target.CurrentHealth == 99, "In-flight projectile audio/damage survives sold tower"); ClearEnemies();
        foreach (var x in Wait(.15f)) yield return x; audio.StopAllSFX();
        int deaths = audio.PlayCount(AudioCue.EnemyDeath); var victim = Enemy(Vector3.zero); victim.TakeDamage(100000);
        Check(audio.PlayCount(AudioCue.EnemyDeath) == deaths + 1 && !victim.gameObject.activeSelf, "Enemy death cue follows actual kill and immediate return to pool");
        foreach (var x in Wait(.15f)) yield return x; audio.StopAllSFX();
        var castle = Find<CastleHealth>(); int damaged = audio.PlayCount(AudioCue.CastleDamage); castle.TakeDamage(1);
        Check(audio.PlayCount(AudioCue.CastleDamage) == damaged + 1, "Real castle damage produces feedback");
        // Meaningful boss activations use their actual timers/threshold damage, not fabricated presentation callbacks.
        var roster = AssetDatabase.LoadAssetAtPath<BossRoster>("Assets/_Project/ScriptableObjects/Enemies/BR_Standard.asset");
        foreach (int wave in new[] { 5, 10, 15, 20 })
        {
            audio.StopAllSFX(); foreach (var x in Wait(.12f)) yield return x; var def = roster.GetBoss(wave); int arrivals = audio.PlayCount(AudioCue.BossArrival), shields = audio.PlayCount(AudioCue.GolemShield);
            var boss = spawner.SpawnBoss(def, EnemyDifficulty.Calculate(def.EnemyData, 1), (data, count) => { for (int n = 0; n < count; n++) spawner.SpawnEnemy(data, EnemyDifficulty.Calculate(data, 1)); }); boss.enabled = false; var ability = boss.GetComponent<BossAbilityController>();
            Check(audio.PlayCount(AudioCue.BossArrival) == arrivals + 1, "Wave " + wave + ": initialized boss arrival cue");
            var cue = wave == 5 ? AudioCue.KingSummon : wave == 10 ? AudioCue.AlphaBurst : wave == 20 ? AudioCue.TitanSummon : AudioCue.GolemShield; int countBefore = audio.PlayCount(cue);
            if (wave == 5 || wave == 10) Field(ability, "abilityTimer", .01f);
            else if (wave == 20) boss.GetComponent<EnemyHealth>().TakeDamage(def.EnemyData.BaseMaxHealth * .3f);
            foreach (var x in Frames(5)) yield return x;
            Check(wave == 15 ? audio.PlayCount(cue) == shields + 1 && ability.IncomingDamageMultiplier < 1 : audio.PlayCount(cue) == countBefore + 1, "Wave " + wave + ": authoritative boss ability/passive resistance cue"); ClearEnemies();
        }
        foreach (var x in Wait(.15f)) yield return x; audio.StopAllSFX(); audio.PlayCue(AudioCue.CannonImpact);
        int voices = audio.PlayingGameplayVoices; game.Pause(); int paused = audio.PausedVoiceCount; var music = Field<AudioSource>(audio, "musicSource"); int samples = music.timeSamples;
        Check(voices > 0 && paused == voices && audio.PlayingGameplayVoices == 0, "Pause tracks only valid playing gameplay voices");
        Check(!audio.PlayCue(AudioCue.ArcherFire) && audio.PlayCue(AudioCue.UIConfirm), "Pause rejects new combat and permits UI");
        foreach (var x in Wait(.2f)) yield return x;
        Check(music.isPlaying && music.pitch == 1 && music.timeSamples != samples, "Music keeps playing at normal speed while paused"); game.Resume();
        Check(audio.PausedVoiceCount == 0 && audio.PlayingGameplayVoices > 0, "Resume restores explicitly paused voices"); game.SetDoubleSpeed();
        Check(Time.timeScale == 2 && music.pitch == 1 && Field<AudioSource[]>(audio, "sfxSources").All(s => s.pitch < 1.11f), "2x affects gameplay event timing without doubling audio pitch"); game.SetNormalSpeed();
        audio.StopAllSFX(); int drops = audio.DroppedCues;
        for (int i = 0; i < 100; i++) audio.PlaySFX(audio.Catalog.Get(AudioCue.EnemyDeath).clip, .09f);
        Check(audio.PlayingGameplayVoices <= 7 && audio.GetComponentsInChildren<AudioSource>().Length == 18, "Dense combat respects voice and aggregate-gain budgets");
        Check(audio.PlayCue(AudioCue.BossArrival), "Important boss cue steals low-priority saturated voices");
        Services("Dense combat"); audio.StopAllSFX();
        // Real short wave fixture reaches authoritative victory.
        var waves = Find<WaveManager>(); var dataClone = Object.Instantiate(Field<ExpeditionWaveData>(waves, "waveData")); Field(dataClone, "waves", new[] { new WaveDefinition(1, .1f, 7) }); Field(waves, "waveData", dataClone);
        int waveStarts = audio.PlayCount(AudioCue.WaveStart), waveEnds = audio.PlayCount(AudioCue.WaveComplete), victories = audio.PlayCount(AudioCue.Victory);
        Check(waves.StartNextWave(), "Short runtime-only wave starts through authoritative API");
        foreach (var x in Until(() => spawner.ActiveCount > 0, "wave enemy")) yield return x; ClearEnemies();
        foreach (var x in Until(() => game.CurrentState == GameState.Victory, "real victory")) yield return x;
        Check(audio.PlayCount(AudioCue.WaveStart) == waveStarts + 1 && audio.PlayCount(AudioCue.WaveComplete) == waveEnds + 1, "Actual wave start/completion cues once");
        Check(audio.PlayCount(AudioCue.Victory) == victories + 1 && Time.timeScale == 0 && audio.ExpeditionEnded && audio.PlayingGameplayVoices == 0, "Victory stops combat and starts exactly one terminal cue at timeScale0");
        Check(Field<AudioSource[]>(audio, "sfxSources").Any(s => s.clip == audio.Catalog.Get(AudioCue.Victory).clip && s.isPlaying), "Victory terminal source is playing while timeScale is zero");
        audio.EndExpedition(true); audio.SetGameplayPaused(false); audio.SetGameplayPaused(true);
        Check(audio.PlayCount(AudioCue.Victory) == victories + 1 && audio.PausedVoiceCount == 0 && !audio.PlayCue(AudioCue.ArcherFire), "Terminal latch prevents duplicate result and stale combat resumption");
        Check(audio.PlayCue(AudioCue.UIConfirm), "Results UI remains audible");
        var identity = audio; game.RestartExpedition(); foreach (var x in Frames(10)) yield return x; Object.Destroy(dataClone); BindGame();
        Check(audio == identity && !audio.ExpeditionEnded && !audio.GameplayPaused && audio.PlayingGameplayVoices == 0, "Actual restart retains singleton and clears old expedition audio"); Services("Restart");
        foreach (var x in Wait(.15f)) yield return x; audio.PlayCue(AudioCue.CannonImpact); game.Pause(); int defeats = audio.PlayCount(AudioCue.Defeat);
        Find<CastleHealth>().TakeDamage(1000); foreach (var x in Frames()) yield return x;
        Check(game.CurrentState == GameState.Defeat && Time.timeScale == 0 && audio.PlayCount(AudioCue.Defeat) == defeats + 1 && audio.PausedVoiceCount == 0, "Real defeat while paused stops paused combat and plays terminal cue once");
        game.Resume(); audio.EndExpedition(false); Check(audio.PlayCount(AudioCue.Defeat) == defeats + 1 && !audio.PlayCue(AudioCue.CannonFire), "Defeat cannot resume combat or repeat cue");
        Click(Find<ExpeditionMenuUI>(), "resultMainMenuButton"); foreach (var x in Frames(10)) yield return x; foreach (var x in Wait(.8f)) yield return x;
        Check(Find<MainMenuUI>() != null && audio.CurrentMusic == audio.Catalog.menuMusic && !audio.GameplayPaused && !audio.ExpeditionEnded, "Actual results navigation restores menu music and resets pause/terminal state"); Services("Return to MainMenu");
        Check(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "No missing scripts after full audio scene lifecycle");
    }
}
