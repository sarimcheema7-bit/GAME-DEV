using UnityEngine;

// Elemental statuses on an enemy: burn (damage over time, orange flicker),
// ice slow, and freeze (holds the pose with an ice tint).
public class StatusEffects : MonoBehaviour, IPoolable
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    public struct HitInfo
    {
        public Element element;
        public int affinity;   // +1 weak, -1 resist
    }

    [SerializeField] private Health health;
    [SerializeField] private EnemyClock clock;
    [Tooltip("Body renderers tinted by statuses")]
    [SerializeField] private Renderer[] renderers;
    [Tooltip("Bosses can be slowed but not frozen")]
    [SerializeField] private bool canFreeze = true;
    [SerializeField] private Color frozenTint = new(0.55f, 0.85f, 1.3f);
    [SerializeField] private Color burnGlow = new(1f, 0.35f, 0f);
    [Tooltip("Burn flicker emission intensity")]
    [SerializeField] private float burnIntensity = 1.6f;
    [Tooltip("Looping embers while burning (child particle system)")]
    [SerializeField] private ParticleSystem burnFx;
    [Tooltip("Pooled shard burst when the enemy freezes solid")]
    [SerializeField] private GameObject freezeVfx;

    private readonly BurnStatus burn = new();
    private readonly FreezeBuildup freeze = new();
    private MaterialPropertyBlock block;
    private bool tinted, wasFrozen, wasBurning;

    // What the last hit was, for damage numbers and popups
    public HitInfo LastHit { get; private set; }
    public bool Burning => burn.Active;
    public bool DiedBurning { get; private set; }   // "Wildfire" spreads the flames
    public bool Frozen => clock.Frozen;
    public event System.Action<Element> Applied;   // fx hooks (Wildfire, etc.)

    void Awake() => block = new MaterialPropertyBlock();
    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    public void MarkHit(Element element, int affinity) =>
        LastHit = new HitInfo { element = element, affinity = affinity };

    public void ApplyBurn(float dps, float duration)
    {
        if (!health.IsAlive) return;
        burn.Apply(dps, duration);
        Applied?.Invoke(Element.Fire);
    }

    // Returns true if this hit froze the enemy
    public bool ApplyIce(ElementDefinition ice, int hitsNeeded)
    {
        if (!health.IsAlive) return false;
        clock.Slow(ice.slowPercent, ice.slowDuration);
        Applied?.Invoke(Element.Ice);
        if (!canFreeze || !freeze.AddHit(Time.time, hitsNeeded, ice.freezeWindow))
            return false;
        clock.Freeze(ice.freezeDuration);
        VfxPool.Spawn(freezeVfx, transform.position + Vector3.up * 1f, Quaternion.identity, 1f, ice.color);
        return true;
    }

    void Update()
    {
        float damage = burn.Tick(Time.deltaTime);
        if (damage > 0f && health.IsAlive)
        {
            MarkHit(Element.Fire, 0);
            health.TakeTickDamage(damage, transform.position + Vector3.up * 1.2f);
        }
    }

    // Writes only the properties a status needs, so other effects that use
    // property blocks (hit flash, the boss's vulnerability glow) still work
    void LateUpdate()
    {
        bool frozen = clock.Frozen, burning = burn.Active;
        if (burnFx != null && burning != burnFx.isEmitting)
        {
            if (burning) burnFx.Play();
            else burnFx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        bool ended = tinted && (!frozen && wasFrozen || !burning && wasBurning);
        wasFrozen = frozen;
        wasBurning = burning;
        if (ended) foreach (var r in renderers) r.SetPropertyBlock(null);
        tinted = frozen || burning;
        if (!tinted) return;

        float flicker = 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 12f, 0f);
        foreach (var r in renderers)
        {
            r.GetPropertyBlock(block);
            if (frozen) block.SetColor(BaseColorId, frozenTint);
            if (burning) block.SetColor(EmissionId, burnGlow * (burnIntensity * flicker));
            r.SetPropertyBlock(block);
        }
    }

    public void OnSpawn() => DiedBurning = false;

    private void OnDied()
    {
        DiedBurning = burn.Active;
        burn.Clear();
        freeze.Clear();
        clock.ClearStatus();
    }
}
