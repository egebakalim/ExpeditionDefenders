public static class ExpeditionRewardCalculator
{
    public const int VictoryBonus = 100;
    public const int CrystalsPerCastleHealth = 2;
    public const int KillsPerCrystal = 10;

    public static int Calculate(
        bool isVictory,
        int castleHealth,
        int totalKills)
    {
        if (!isVictory)
            return 0;

        int healthBonus =
            System.Math.Max(0, castleHealth)
            * CrystalsPerCastleHealth;

        int killBonus =
            System.Math.Max(0, totalKills)
            / KillsPerCrystal;

        return VictoryBonus
            + healthBonus
            + killBonus;
    }
}