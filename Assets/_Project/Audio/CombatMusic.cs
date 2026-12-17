using System.Collections.Generic;
using UnityEngine;

public class CombatMusic : MonoBehaviour
{
    public static readonly HashSet<object> Engaged = new();

    [SerializeField] private AudioSource explore, combat;   // синхронный старт
    [SerializeField] private float fadeSpeed = 0.7f;

    [Header("Time warp (bullet-time): low-pass + pitch down")]
    [SerializeField] private float warpPitch = 0.8f;
    [SerializeField] private float warpCutoff = 900f;
    private AudioLowPassFilter[] filters;
    private float warp;

    // 0 = normal, 1 = full bullet-time muffling
    public void SetTimeWarp(float amount) => warp = Mathf.Clamp01(amount);

    void Awake() => filters = new[]
    {
        explore.GetComponent<AudioLowPassFilter>(),
        combat.GetComponent<AudioLowPassFilter>(),
    };

    void Start()
    {
        double start = AudioSettings.dspTime + 0.1;
        explore.PlayScheduled(start);
        combat.PlayScheduled(start);
        combat.volume = 0f;
    }

    void Update()
    {
        float target = Engaged.Count > 0 ? 1f : 0f;
        combat.volume = Mathf.MoveTowards(combat.volume, target,
                                          fadeSpeed * Time.deltaTime);
        explore.volume = 1f - combat.volume * 0.6f;

        float pitch = Mathf.Lerp(1f, warpPitch, warp);
        explore.pitch = combat.pitch = pitch;
        float cutoff = Mathf.Lerp(22000f, warpCutoff, warp);
        foreach (var f in filters) if (f != null) f.cutoffFrequency = cutoff;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Engaged.Clear();
}
