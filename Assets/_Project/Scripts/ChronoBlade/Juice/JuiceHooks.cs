using UnityEngine;

// Feedback that isn't owned by one system: rumble on hits, a cyan flash on
// a perfect dodge, a heavy pulse on finishers and the boss phase change.
public class JuiceHooks : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private PerfectDodge dodge;
    [SerializeField] private PlayerCombat combat;
    [Tooltip("Optional: the boss in this scene")]
    [SerializeField] private BossController boss;
    [SerializeField] private Color perfectFlash = new(0.3f, 0.95f, 1f);
    [SerializeField] private Color phaseFlash = new(1f, 0.25f, 0.4f);
    [Tooltip("Shockwave at the boss when he roars into phase 2")]
    [SerializeField] private GameObject roarVfx;

    void OnEnable()
    {
        health.Damaged += OnDamaged;
        dodge.Performed += OnPerfect;
        combat.HitLanded += OnHit;
        if (boss != null) boss.PhaseChanged += OnBossPhase;
    }

    void Start()
    {
        // ChronoDirector may wake after us
        if (ChronoDirector.Instance != null) ChronoDirector.Instance.FinisherStarted += OnFinisher;
    }

    void OnDisable()
    {
        health.Damaged -= OnDamaged;
        dodge.Performed -= OnPerfect;
        combat.HitLanded -= OnHit;
        if (boss != null) boss.PhaseChanged -= OnBossPhase;
        if (ChronoDirector.Instance != null) ChronoDirector.Instance.FinisherStarted -= OnFinisher;
    }

    private void OnDamaged(float amount, Vector3 _) => Rumble.Pulse(0.45f, 0.35f, 0.18f);
    private void OnHit(IDamageable _, Vector3 __) => Rumble.Pulse(0.1f, 0.25f, 0.06f);
    private void OnFinisher(Vector3 _) => Rumble.Pulse(0.8f, 0.9f, 0.4f);

    private void OnPerfect(Vector3 _)
    {
        ScreenFlash.Flash(perfectFlash, 0.4f);
        Rumble.Pulse(0.15f, 0.8f, 0.22f);
    }

    private void OnBossPhase(int phase)
    {
        if (phase < 2) return;
        ScreenFlash.Flash(phaseFlash, 0.35f);
        if (boss != null)
            VfxPool.Spawn(roarVfx, boss.transform.position + Vector3.up * 0.2f, Quaternion.identity, 2f, phaseFlash);
        Rumble.Pulse(1f, 0.6f, 0.7f);
    }
}
