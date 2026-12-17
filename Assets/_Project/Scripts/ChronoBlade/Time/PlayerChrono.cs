using UnityEngine;

// Fills the Chrono Meter: hits, kills and perfect dodges
public class PlayerChrono : MonoBehaviour
{
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PerfectDodge dodge;
    [Tooltip("Meter per hit landed")]
    [SerializeField] private float perHit = 5f;
    [Tooltip("Meter per kill")]
    [SerializeField] private float perKill = 15f;
    [Tooltip("Meter per perfect dodge")]
    [SerializeField] private float perPerfectDodge = 35f;
    [SerializeField] private float max = 100f;

    public ChronoMeter Meter { get; private set; }
    public float GainMultiplier { get; set; } = 1f;   // "Chrono Battery" upgrade

    void Awake() => Meter = new ChronoMeter(max);

    void OnEnable()
    {
        combat.HitLanded += OnHit;
        dodge.Performed += OnPerfect;
        Health.AnyDamaged += OnAnyDamaged;
    }

    void OnDisable()
    {
        combat.HitLanded -= OnHit;
        dodge.Performed -= OnPerfect;
        Health.AnyDamaged -= OnAnyDamaged;
    }

    public void Add(float amount) => Meter.Add(amount * GainMultiplier);

    private void OnHit(IDamageable target, Vector3 point) => Add(perHit);
    private void OnPerfect(Vector3 at) => Add(perPerfectDodge);

    // AnyDamaged fires before Died, so !IsAlive means this damage was the kill
    private void OnAnyDamaged(Health h, float amount, Vector3 point)
    {
        if (!h.IsAlive && !h.CompareTag("Player")) Add(perKill);
    }
}
