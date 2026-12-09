
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewExpeditionWaveData",
    menuName = "Expedition Defenders/Wave Data")]
public class ExpeditionWaveData : ScriptableObject
{
    [SerializeField]
    private WaveDefinition[] waves =
    {
        new WaveDefinition(6, 20f, 30),
        new WaveDefinition(8, 20f, 35),
        new WaveDefinition(10, 20f, 40),
        new WaveDefinition(12, 20f, 45),
        new WaveDefinition(8, 20f, 60, true),

        new WaveDefinition(12, 25f, 55),
        new WaveDefinition(14, 25f, 60),
        new WaveDefinition(16, 25f, 65),
        new WaveDefinition(18, 25f, 70),
        new WaveDefinition(12, 25f, 85, true),

        new WaveDefinition(18, 30f, 80),
        new WaveDefinition(20, 30f, 85),
        new WaveDefinition(22, 30f, 90),
        new WaveDefinition(24, 30f, 95),
        new WaveDefinition(16, 30f, 110, true),

        new WaveDefinition(24, 35f, 105),
        new WaveDefinition(26, 35f, 110),
        new WaveDefinition(28, 35f, 115),
        new WaveDefinition(30, 35f, 120),
        new WaveDefinition(20, 35f, 150, true)
    };

    public int WaveCount =>
        waves != null ? waves.Length : 0;

    public WaveDefinition GetWave(int waveNumber)
    {
        int index = waveNumber - 1;

        if (index < 0 || index >= WaveCount)
        {
            return null;
        }

        return waves[index];
    }
}
