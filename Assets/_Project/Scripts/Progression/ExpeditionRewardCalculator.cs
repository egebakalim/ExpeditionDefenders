public static class ExpeditionRewardCalculator
{
    public const int VictoryBonus = 100;
    public const int CrystalsPerCastleHealth = 2;
    public const int KillsPerCrystal = 10;

    public static int Calculate(
        bool isVictory,
        int castleHealth,
        int totalKills)
        => Breakdown(isVictory, castleHealth, totalKills).Total;

    public static ExpeditionRewardBreakdown Breakdown(bool isVictory, int castleHealth, int totalKills)
        => isVictory ? new ExpeditionRewardBreakdown(VictoryBonus,
            System.Math.Max(0, castleHealth) * CrystalsPerCastleHealth,
            System.Math.Max(0, totalKills) / KillsPerCrystal) : new ExpeditionRewardBreakdown(0, 0, 0);
}

public readonly struct ExpeditionRewardBreakdown
{
    public int Base { get; }
    public int Castle { get; }
    public int Kills { get; }
    public int Total => Base + Castle + Kills;
    public ExpeditionRewardBreakdown(int baseReward, int castleBonus, int killBonus)
    { Base = baseReward; Castle = castleBonus; Kills = killBonus; }
}
