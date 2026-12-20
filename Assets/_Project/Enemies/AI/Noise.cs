using System;
using UnityEngine;

// Sounds enemies can hear: footsteps when running, sword swings, hits.
// The emitter says how far it carries; each EnemySensor checks its own
// hearing radius too.
public static class Noise
{
    public static event Action<Vector3, float> Emitted;   // position, loudness radius

    public static void Emit(Vector3 position, float radius) => Emitted?.Invoke(position, radius);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Emitted = null;
}
