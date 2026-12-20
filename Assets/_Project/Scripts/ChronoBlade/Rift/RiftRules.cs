// Chrono Rift numbers that don't need Unity objects (unit-tested)
public static class RiftRules
{
    public const float HealthPerWave = 0.08f;

    // wave is 1-based: wave 1 = ×1, wave 6 = ×1.4 (Normal difficulty)
    public static float HealthScale(int wave, float perWave = HealthPerWave) => 1f + perWave * (wave - 1);

    // Best run: more waves cleared wins; at equal waves (a full clear) the
    // faster time wins. A time of 0 means "no full clear yet".
    public static bool IsNewBest(int waves, float time, bool cleared, int bestWaves, float bestTime)
    {
        if (waves != bestWaves) return waves > bestWaves;
        return cleared && (bestTime <= 0f || time < bestTime);
    }

    public static string FormatTime(float seconds)
    {
        int s = (int)seconds;
        return $"{s / 60}:{s % 60:00}";
    }
}
