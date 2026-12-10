using System;
using UnityEngine;

public enum AudioCue
{
    ArcherFire, ArcherImpact, CannonFire, CannonImpact, FrostFire, FrostImpact,
    ArcaneFire, ArcaneImpact, BannerActivate, StormFire, StormImpact, EnemyDeath,
    CastleDamage, BossArrival, KingSummon, AlphaBurst, GolemShield, TitanSummon,
    WaveStart, WaveComplete, Victory, Defeat, Build, Upgrade, Sell, Invalid,
    InsufficientGold, UIHover, UIClick, UINavigate, UIConfirm, UIFail,
    SummonAnticipation, UnlockReveal
}
public enum AudioBus { Gameplay, UI, Terminal }

[CreateAssetMenu(menuName = "ExpeditionDefenders/Audio Catalog")]
public sealed class GameAudioCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public AudioCue cue;
        public AudioClip clip;
        public AudioBus bus;
        [Range(0, 1)] public float gain = .1f;
        [Range(0, 256)] public int priority = 150; // Smaller is more important.
        [Min(0)] public float minimumInterval = .05f;
        [Min(1)] public int maximumVoices = 2;
        [Range(0, .1f)] public float pitchVariation = .025f;
    }
    public AudioClip menuMusic, expeditionMusic;
    [Range(0, 1)] public float musicGain = .55f;
    public Entry[] entries = Array.Empty<Entry>();
    public Entry Get(AudioCue cue)
    {
        // Only 34 entries; no allocations or runtime mutation of shared assets.
        foreach (var entry in entries) if (entry != null && entry.cue == cue) return entry;
        return null;
    }
}
