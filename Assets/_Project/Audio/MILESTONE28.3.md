# Milestone 28.3 — Audio integration

The existing mixer and persistent audio service now present the completed game with two original fantasy music arrangements and 34 original cues. Gameplay balance, targeting, damage, pooling, reward math and unlock probabilities remain authoritative in their existing components.

## Audio assets and licensing

`EmeraldFrontier.wav` is a 135.5-second, 85 BPM menu composition; `MarchOfTheDefenders.wav` is a 144.9-second, 106 BPM expedition composition. Lute, flute, strings, horns, tuned percussion and filtered noise are synthesized from original arrangements. Music has multiple section variations and circular reflection tails. Tower releases/impacts, banner activation, enemy death, castle damage, four boss ability/passive cues, boss arrival, waves, results, construction/economy and UI/summoning all have catalog entries.

All 36 clips were generated locally without samples, downloads, third-party compositions or paid services. `CREDITS.md` lists every asset, creator, provenance, duration and modifications; `LICENSE.txt` grants redistribution in public repositories/games. `Source/SynthesizeAudio.py` reproduces the assets using standard Python. Source WAVs total about 13.4 MB. No packages were installed.

Source audio is mono 22,050 Hz / 16-bit PCM. Music imports as streaming Vorbis quality 0.7, background loading, no preload; short cues import as Vorbis quality 0.75, decompressed/preloaded for responsive playback. All source assets have nonzero signal, PCM headroom and zero endpoints; source peaks are0.55 music/0.72 effects. These numeric checks do not assess subjective sound quality or guarantee a perfect perceptual loop.

## Integration and ownership

`GameAudioCatalog` owns the two tracks and 34 cue definitions, gains, buses, priorities, rate limits, voice limits and subtle pitch variation. `AudioManager` retains its public foundation APIs, mixer references/parameters, singleton and preference keys. Existing source count remains18: one music, one UI and 16 pooled SFX sources. No AudioSources were added to towers/enemies/projectiles, and no audio objects are instantiated per attack.

Pooled voices track their cue, priority, terminal status and explicit paused flag. Lower integer priorities win. A high-priority event may stop a lower-priority cosmetic voice to satisfy capacity or gain budget; otherwise excessive cues are dropped. Total concurrent SFX source gain is capped at 0.65, UI gain at 0.18. Catalog gains are restrained, Cannon impact0.11 and most cues0.09. Local deterministic pitch variation is at most2.5% for combat cues; it never touches UnityEngine.Random or follows game speed. Storm emits one primary discharge per attack frame, with a90ms secondary limiter. Death cues have a90ms limiter/two-voice cap. Invalid/funds/failure feedback has a400ms limiter. UI uses one exclusive source so hover/click cannot bury reveal feedback with unbounded PlayOneShot overlap.

The single music source uses an unscaled350ms fade out / track switch /350ms fade in. This is a lightweight fade through silence, not simultaneous crossfading; it preserves the original18-source budget. Repeated track selection and menu panel changes do not restart the current track. Scene-loaded cleanup clears old SFX/UI and pause/terminal state; scene controllers select music in Start after cleanup.

`TowerAudioFeedback` observes successful TowerAttack attacks, Arcane BeamFired and Storm LightningSegmentFired, plus one paid Banner activation. `ProjectileAudioFeedback` observes Finished(true), so misses/expired/invalid pooled lives are silent. It belongs to the pooled projectile and survives the firing tower's sale. `SceneAudioController` observes confirmed construction, upgrades/refunds, kills, actual castle HP loss, waves, initialized boss arrivals/abilities, game states and UI/summon presentation events. It owns no targets, damage or currency decisions. The Golem's resistance cue accompanies its initialized passive resistance; no defensive gameplay activation was invented.

Small compatible event additions: TowerInstance.Sold after the actual refund; TowerPlacement.PlacementRejected after rejected placement/access/funds; MainMenuUI/ExpeditionMenuUI.PageChanged only on actual panel changes; TowerSummoningUI.SummonCommitted after persisted transaction, UnlockRevealed at the reveal, SummonFailed on a failed save. UIButtonAudio observes existing Button callbacks, pointer enter and keyboard selection. AudioSettingsUI only renames its private service cache to remove the inherited Component.audio compiler warning. Serialized references/public APIs are preserved.

## Pause, results and cleanup

GameManager events control pause/speed/result audio. Pause marks only currently playing gameplay voices; resume only unpauses those voices. Music/UI remain responsive on unscaled time and retain pitch1 at 2x. Terminal transitions stop all gameplay voices, latch the expedition as ended, then play one protected result cue through SFX while timeScale0. Later UI pause notifications cannot pause that cue or resume ended combat. Restart/menu transitions reset the latch and old voices while retaining volume preferences and one persistent service. The authoring tool resolves the persistent catalog again after each scene load (Unity can unload stack-only asset handles); the saved standalone GameScene reference is verified explicitly. Listeners unsubscribe exactly; re-enabling the scene observer rebinds existing paid towers/boss without replaying entry sounds. There are no per-frame scene searches.

## Executed verification

Unity 6000.3.29f1 compiled the actual runtime and Editor assemblies successfully. The final Console inspection showed no compiler errors/warnings before the final reference check; focused tests abort/report any unexpected Error, Assert or Exception.

- Focused audio regression: **136 passed, zero failures**, across two Play sessions. Includes34 valid cue imports, MainMenu and direct cold GameScene startup, routing/source counts, scene music/navigation, four real sliders and cold preferences, failed saved summon with no success cues, three persisted unlocks/reveals, six real purchased towers, real TowerAttack target acquisition, each offensive impact, controlled Storm chain/Banner activation, upgrades/rejections/invalid sites/refunds, missed and sold-tower projectiles, real kills/pooling/castle damage, all boss arrival/ability/passive cues, pause/resume/2x, dense voice budgeting/priority stealing, authoritative short-wave victory, paused defeat, protected terminal source playback, duplicate-terminal rejection, actual restart and results navigation.
- Existing progression/UI compatibility: **242 passed, zero failures**, across three Play sessions. Includes actual Input System construction, ownership/purchases, three saved unlocks, waves, victory/Titan defeat, failed persistence/retry/discard, restart/menu lifecycle, isolated disk loads and layout/input checks. This suite was run after the runtime event integration; subsequent changes only corrected Editor authoring/catalog assignment and strengthened the direct-start fixture.
- Saved configuration audit: **33 passed, zero failures**. Confirms catalog references in both scenes, original preference existence/values, cleared isolation, production settings/build indices, six preview prefabs without scripts/colliders, scene/button observers and no missing scripts.
- Separate offline inspection checked all 36 source WAVs for expected duration/header, nonzero signal, peak headroom and zero endpoint samples; all 36 importers use the intended compression/load type. Existing `.meta` bytes are unchanged. Real progression primary and backup SHA256 hashes match the pre-task snapshot.

Final Play Mode total: **378 assertions passed**; including the separate 33 saved-configuration assertions: **411 passed, zero failures**. Reports: `Library/M28.3-Regression.txt`, `Library/M24-25-Regression.txt`, `Library/M28.3-ProductionAudit.txt`.

The saved-scene audit caught an unassigned catalog on GameScene's own audio service, which the already configured persistent MainMenu service had masked. Authoring now resolves the catalog after each scene load, saves that reference explicitly and checks assignment. The final cold session launches directly into GameScene to prevent that coverage gap.

Fixtures route progression only under Library and restore all four original PlayerPrefs keys, including absence of a key. Real save primary/backup hashes are checked against the pre-task snapshot. Production references/settings, GUIDs, build indices, Git index and file scope are audited separately.

## Changed files

New runtime scripts: Scripts/Audio/GameAudioCatalog.cs, SceneAudioController.cs, TowerAudioFeedback.cs, ProjectileAudioFeedback.cs and UIButtonAudio.cs. New Editor tools: GameAudioBuilder.cs, GameAudioAudit.cs, GameAudioRegression.cs and GameAudioRegression.Gameplay.cs. New audio: AC_Game.asset,36 WAVs, their import metadata, source/analysis, credits/license and this report.

Modified scripts: AudioManager.cs; TowerInstance.cs; TowerPlacement.cs; MainMenuUI.cs; TowerSummoningUI.cs; ExpeditionMenuUI.cs; AudioSettingsUI.cs. Modified assets: MainMenu/GameScene; AudioService prefab; six purchased tower prefabs; Arrow/Cannonball/Frost projectile prefabs. Matching previews, artwork, footprints, gameplay data and mixer remain unchanged. AGENTS.md documents the milestone. Existing earlier unstaged work is preserved.

## Manual acceptance

Listen on headphones and speakers at normal and maximum sliders: judge music timbre, menu/battle distinction, loop joins, fade timing and15–25-minute fatigue. Exercise dense Cannon/Storm combat at 1x/2x to judge perceived loudness and intelligibility. Listen during pause/resume, actual victory/defeat and scene transitions; verify UI and committed reveal cues remain clear. Numerical headroom and source-state assertions are not a listening or acoustic clipping test. Hardware profiling and standalone behavior remain outside this task. No standalone build, staging, commit, push or publication was performed. The original mixer defaults remain Master 0 dB, Music −15 dB, SFX −6 dB and UI −10 dB when no saved preference overrides them.

## Repeatable Editor commands

From a saved MainMenu or GameScene in Edit Mode, use Tools > ExpeditionDefenders > Milestone 28.3: Integrate Audio Assets and Observers; Run Focused Audio Regression; Verify Saved Audio Configuration. Authoring uses existing asset identities and does not regenerate artwork. Tests restore the starting scene and route disposable saves under Library. Do not edit runtime scripts during the multi-session test run.
