using System;
using System.Collections.Generic;
using UnityEngine;

// Kael's elemental blade: three stances (1/2/3, D-pad), weakness multipliers
// applied through PlayerCombat's IHitModifier hook, statuses applied when a
// hit lands, and chain lightning.
public class PlayerElements : MonoBehaviour, IHitModifier
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private CombatFeedback feedback;
    [SerializeField] private EnergyBlade blade;
    [Tooltip("Fire, Ice, Lightning — in key order")]
    [SerializeField] private ElementDefinition[] stances;
    [Tooltip("Stances available from the start (the story unlocks the rest)")]
    [SerializeField] private bool[] unlocked = { true, true, true };
    [Tooltip("Blade colour with no stance")]
    [SerializeField] private Color neutralColor = new(0f, 0.9f, 1f);

    [Header("Rules")]
    [Tooltip("Stance switch cooldown, s")]
    [SerializeField] private float switchCooldown = 0.4f;
    [SerializeField] private float weakMultiplier = 1.5f;
    [SerializeField] private float resistMultiplier = 0.5f;

    [Header("Feedback")]
    [SerializeField] private GameObject stanceRingVfx;
    [SerializeField] private SoundData switchSound;
    [SerializeField] private Material boltMaterial;
    [SerializeField] private Animator animator;

    private static readonly int StanceId = Animator.StringToHash("Stance");
    private readonly Collider[] chainHits = new Collider[16];
    private readonly List<Health> chainTargets = new();
    private float cooldown, lastBaseDamage;

    public ElementDefinition Current { get; private set; }
    public IReadOnlyList<ElementDefinition> Stances => stances;

    // Upgrade hooks (Chrono Rift cards)
    public int ExtraChains { get; set; }
    public int FreezeHitsReduction { get; set; }

    public event Action<ElementDefinition> StanceChanged;
    public event Action UnlocksChanged;

    void Awake() => LightningBolt.Configure(boltMaterial);

    void OnEnable()
    {
        input.StancePressed += TrySwitch;
        combat.HitLanded += OnHitLanded;
    }

    void OnDisable()
    {
        input.StancePressed -= TrySwitch;
        combat.HitLanded -= OnHitLanded;
    }

    void Start()
    {
        for (int i = 0; i < stances.Length; i++)
            if (IsUnlocked(i)) { SetStance(i, false); return; }
        SetStance(-1, false);
    }

    void Update() => cooldown -= Time.deltaTime;

    public bool IsUnlocked(int index) =>
        index >= 0 && index < unlocked.Length && unlocked[index];

    public void SetUnlocked(Element element, bool value)
    {
        int i = IndexOf(element);
        if (i < 0) return;
        unlocked[i] = value;
        UnlocksChanged?.Invoke();
        if (value && Current == null) SetStance(i, true);
        if (!value && Current == stances[i]) SetStance(-1, false);
    }

    public int IndexOf(Element element)
    {
        for (int i = 0; i < stances.Length; i++)
            if (stances[i].element == element) return i;
        return -1;
    }

    // The story equips a freshly unlocked stance
    public void SelectStance(Element element)
    {
        int i = IndexOf(element);
        if (IsUnlocked(i) && Current != stances[i]) SetStance(i, true);
    }

    private void TrySwitch(int index)
    {
        if (cooldown > 0f || !IsUnlocked(index)) return;
        if (Current == stances[index]) return;
        SetStance(index, true);
    }

    private void SetStance(int index, bool withEffects)
    {
        Current = index >= 0 ? stances[index] : null;
        Color c = Current != null ? Current.color : neutralColor;
        blade.SetColor(c, withEffects ? 2f : 0f);
        feedback.HitTint = Current != null ? Current.color : null;
        if (withEffects)
        {
            cooldown = switchCooldown;
            VfxPool.Spawn(stanceRingVfx, transform.position + Vector3.up * 0.05f,
                          Quaternion.identity, 1f, c);
            SoundPlayer.Instance.Play(switchSound, transform.position);
            if (animator != null) animator.SetTrigger(StanceId);
        }
        StanceChanged?.Invoke(Current);
    }

    // --- IHitModifier: weakness multiplier, remembered for the popups ---
    public float ModifyDamage(GameObject target, float damage)
    {
        Element e = Current != null ? Current.element : Element.None;
        int affinity = target.TryGetComponent(out ElementalAffinity a) ? a.Compare(e) : 0;
        if (target.TryGetComponent(out StatusEffects s)) s.MarkHit(e, affinity);
        lastBaseDamage = damage;
        return damage * ElementMath.Multiplier(affinity, weakMultiplier, resistMultiplier);
    }

    private void OnHitLanded(IDamageable target, Vector3 point)
    {
        if (Current == null || target is not Component c) return;
        SoundPlayer.Instance.Play(Current.hitSound, point);
        c.TryGetComponent(out StatusEffects status);

        switch (Current.element)
        {
            case Element.Fire:
                if (status != null) status.ApplyBurn(Current.burnDps, Current.burnDuration);
                break;
            case Element.Ice:
                if (status != null && status.ApplyIce(Current,
                        Mathf.Max(1, Current.freezeHits - FreezeHitsReduction)))
                    ChronoPopup.Show("FROZEN", Current.color);
                break;
            case Element.Lightning:
                Chain(c.GetComponent<Health>(), point);
                break;
        }
    }

    // The bolt jumps from the struck enemy to the nearest others in range
    private void Chain(Health first, Vector3 point)
    {
        if (first == null) return;
        int count = Physics.OverlapSphereNonAlloc(first.transform.position,
            Current.chainRadius, chainHits, combat.Hittable, QueryTriggerInteraction.Collide);
        chainTargets.Clear();
        for (int i = 0; i < count; i++)
            if (chainHits[i].TryGetComponent(out Health h) && h != first && h.IsAlive
                && !chainTargets.Contains(h) && !h.CompareTag("Player"))
                chainTargets.Add(h);
        Vector3 origin = first.transform.position;
        chainTargets.Sort((x, y) =>
            (x.transform.position - origin).sqrMagnitude
            .CompareTo((y.transform.position - origin).sqrMagnitude));

        Vector3 from = point;
        int jumps = Mathf.Min(chainTargets.Count, Current.chainCount + ExtraChains);
        for (int i = 0; i < jumps; i++)
        {
            Health h = chainTargets[i];
            Vector3 to = h.transform.position + Vector3.up * 1.1f;
            LightningBolt.Spawn(from, to, Current.color);
            int affinity = h.TryGetComponent(out ElementalAffinity a) ? a.Compare(Current.element) : 0;
            if (h.TryGetComponent(out StatusEffects s)) s.MarkHit(Element.Lightning, affinity);
            h.TakeDamage(lastBaseDamage * Current.chainDamage
                         * ElementMath.Multiplier(affinity, weakMultiplier, resistMultiplier), to);
            VfxPool.Spawn(Current.hitVfx, to, Quaternion.identity, 1.5f, Current.color);
            from = to;
        }
    }
}
