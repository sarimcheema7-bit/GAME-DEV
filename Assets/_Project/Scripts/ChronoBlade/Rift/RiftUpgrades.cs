using System.Collections.Generic;
using UnityEngine;

// Kael's Chrono Rift upgrades for the current run. Damage and crits go
// through PlayerCombat's IHitModifier hook; the rest tunes the existing
// systems through their upgrade properties.
public class RiftUpgrades : MonoBehaviour, IHitModifier
{
    [SerializeField] private Health health;
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PlayerElements elements;
    [SerializeField] private PlayerChrono chrono;
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private PerfectDodge dodge;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData potion;

    [Header("Effects")]
    [SerializeField] private GameObject shockwaveVfx;
    [SerializeField] private SoundData shockwaveSound;
    [Tooltip("Echo Strike radius, m")]
    [SerializeField] private float shockwaveRadius = 4.5f;
    [Tooltip("Echo Strike damage (before damage upgrades)")]
    [SerializeField] private float shockwaveDamage = 30f;
    [Tooltip("Wildfire jump radius, m")]
    [SerializeField] private float wildfireRadius = 7f;
    [SerializeField] private Color critColor = new(1f, 0.85f, 0.2f);

    private readonly List<UpgradeDefinition> taken = new();
    private readonly Collider[] hits = new Collider[24];
    private float damageBonus, critChance, lifesteal;
    private bool wildfire, echoStrike;

    public IReadOnlyList<UpgradeDefinition> Taken => taken;
    public float DamageMultiplier => 1f + damageBonus;

    void OnEnable()
    {
        Health.AnyDamaged += OnAnyDamaged;
        dodge.Performed += OnPerfectDodge;
    }

    void OnDisable()
    {
        Health.AnyDamaged -= OnAnyDamaged;
        dodge.Performed -= OnPerfectDodge;
    }

    public void Apply(UpgradeDefinition card)
    {
        taken.Add(card);
        switch (card.effect)
        {
            case UpgradeEffect.Damage: damageBonus += card.value; break;
            case UpgradeEffect.DashCooldown: motor.Charges.RechargeTime *= 1f - card.value; break;
            case UpgradeEffect.DashCharge: motor.Charges.SetMax(motor.Charges.Max + 1); break;
            case UpgradeEffect.Wildfire: wildfire = true; break;
            case UpgradeEffect.DeepFreeze: elements.FreezeHitsReduction += 1; break;
            case UpgradeEffect.StormChain: elements.ExtraChains += 1; break;
            case UpgradeEffect.VitalCore: health.SetMax(health.Max + card.value, card.value); break;
            case UpgradeEffect.Lifesteal: lifesteal += card.value; break;
            case UpgradeEffect.ChronoBattery: chrono.GainMultiplier += card.value; break;
            case UpgradeEffect.QuickRewind: rewind.CooldownReduction += card.value; break;
            case UpgradeEffect.ExtendedFocus:
                if (ChronoDirector.Instance != null) ChronoDirector.Instance.BulletTimeBonus += card.value;
                break;
            case UpgradeEffect.PotionPouch: inventory.Inventory.TryAdd(potion); break;
            case UpgradeEffect.CriticalPulse: critChance += card.value; break;
            case UpgradeEffect.EchoStrike: echoStrike = true; break;
            case UpgradeEffect.GlassBlade:
                damageBonus += card.value;
                health.SetMax(health.Max * (1f - card.value2));
                break;
        }
    }

    // --- IHitModifier ---
    public float ModifyDamage(GameObject target, float damage)
    {
        damage *= DamageMultiplier;
        if (critChance > 0f && Random.value < critChance)
        {
            damage *= 2f;
            ChronoPopup.Show("CRIT", critColor);
        }
        return damage;
    }

    // Lifesteal heals from any damage enemies take while Kael lives
    private void OnAnyDamaged(Health target, float amount, Vector3 point)
    {
        if (lifesteal <= 0f || target == health || !health.IsAlive) return;
        health.Heal(amount * lifesteal);
    }

    // RiftDirector reports every enemy death
    public void OnEnemyDied(Health enemy)
    {
        if (!wildfire || !enemy.TryGetComponent(out StatusEffects status) || !status.DiedBurning) return;
        var fire = Stance(Element.Fire);
        if (fire == null) return;
        Health next = Nearest(enemy.transform.position, wildfireRadius, enemy);
        if (next == null || !next.TryGetComponent(out StatusEffects nextStatus)) return;
        nextStatus.ApplyBurn(fire.burnDps, fire.burnDuration);
        LightningBolt.Spawn(enemy.transform.position + Vector3.up, next.transform.position + Vector3.up, fire.color);
    }

    // Echo Strike: a perfect dodge sends out a shockwave in the current element
    private void OnPerfectDodge(Vector3 at)
    {
        if (!echoStrike) return;
        var e = elements.Current;
        Color c = e != null ? e.color : new Color(0f, 0.9f, 1f);
        VfxPool.Spawn(shockwaveVfx, at + Vector3.up * 0.1f, Quaternion.identity, 1.2f, c);
        SoundPlayer.Instance.Play(shockwaveSound, at);

        int n = Physics.OverlapSphereNonAlloc(at, shockwaveRadius, hits, combat.Hittable,
                                              QueryTriggerInteraction.Collide);
        var struck = new HashSet<Health>();
        for (int i = 0; i < n; i++)
        {
            if (!hits[i].TryGetComponent(out Health h) || h == health || !h.IsAlive || !struck.Add(h)) continue;
            h.TakeDamage(shockwaveDamage * DamageMultiplier, h.transform.position + Vector3.up);
            if (e == null || !h.TryGetComponent(out StatusEffects s)) continue;
            if (e.element == Element.Fire) s.ApplyBurn(e.burnDps, e.burnDuration);
            else if (e.element == Element.Ice) s.ApplyIce(e, 1);
        }
    }

    private ElementDefinition Stance(Element element)
    {
        int i = elements.IndexOf(element);
        return i >= 0 ? elements.Stances[i] : null;
    }

    private Health Nearest(Vector3 from, float radius, Health except)
    {
        int n = Physics.OverlapSphereNonAlloc(from, radius, hits, combat.Hittable,
                                              QueryTriggerInteraction.Collide);
        Health best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (!hits[i].TryGetComponent(out Health h) || h == except || h == health || !h.IsAlive) continue;
            float d = (h.transform.position - from).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = h; }
        }
        return best;
    }
}
