using UnityEngine;

// Decides when to play a slow-motion finisher:
//  - the last enemy of an encounter dies
//  - the third combo hit lands on an enemy at or below 15 % health
//  - the boss changes phase, and the boss's final kill
public class FinisherTriggers : MonoBehaviour
{
    [SerializeField] private PlayerCombat combat;
    [Tooltip("Enemies closer than this count as the same encounter, m")]
    [SerializeField] private float encounterRadius = 14f;
    [Tooltip("Health fraction for a third-hit finisher")]
    [SerializeField] private float lowHealth = 0.15f;

    private BossController boss;
    private Health bossHealth;

    void OnEnable()
    {
        combat.HitLanded += OnHitLanded;
        Health.AnyDamaged += OnAnyDamaged;
    }

    void OnDisable()
    {
        combat.HitLanded -= OnHitLanded;
        Health.AnyDamaged -= OnAnyDamaged;
        if (boss != null) boss.PhaseChanged -= OnBossPhase;
    }

    void Start()
    {
        boss = FindAnyObjectByType<BossController>();
        if (boss == null) return;
        bossHealth = boss.GetComponent<Health>();
        boss.PhaseChanged += OnBossPhase;
    }

    private void OnBossPhase(int phase)
    {
        if (phase >= 2 && bossHealth.IsAlive) Play(boss.transform.position + Vector3.up * 1.5f);
    }

    private void OnHitLanded(IDamageable target, Vector3 point)
    {
        if (!combat.IsFinisher || target is not Health h || !h.IsAlive) return;
        if (h.Current <= h.Max * lowHealth) Play(point);
    }

    // AnyDamaged fires before Died: !IsAlive means this damage killed it
    private void OnAnyDamaged(Health h, float amount, Vector3 point)
    {
        if (h.IsAlive || h.CompareTag("Player")) return;
        if (h == bossHealth || IsLastInEncounter(h)) Play(point);
    }

    private bool IsLastInEncounter(Health killed)
    {
        float r2 = encounterRadius * encounterRadius;
        foreach (var e in EnemyClock.All)
        {
            if (e.Health == null || e.Health == killed || !e.Health.IsAlive) continue;
            if ((e.transform.position - killed.transform.position).sqrMagnitude < r2)
                return false;
        }
        return true;
    }

    private static void Play(Vector3 point)
    {
        if (ChronoDirector.Instance != null) ChronoDirector.Instance.TryFinisher(point);
    }
}
