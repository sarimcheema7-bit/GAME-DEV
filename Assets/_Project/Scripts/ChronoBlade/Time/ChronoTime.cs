using UnityEngine;

// Enemy-only time scale. Bullet-time and rewind slow or stop enemies
// through this value while the player keeps normal speed. Time.timeScale
// is used only for short global slow-motion finishers.
public static class ChronoTime
{
    public static float EnemyTimeScale { get; set; } = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => EnemyTimeScale = 1f;
}
