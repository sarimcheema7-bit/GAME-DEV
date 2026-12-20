using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BossAttack
{
    public string trigger;          // Animator trigger
    public float minRange, maxRange;
    public float windup = 0.6f;     // from clip start to the end of the hit, s
    public float recovery = 1f;     // vulnerability window after the hit, s
    public int phase = 1;           // available from this phase on
}

// The Hollow King (Guardian). An explicit FSM (AI/BossStates.cs):
//   Phase1 → Transition (roar, invulnerable) → Phase2,
//   and from either phase → Vulnerable after each attack lands, then back.
// Armoured (×0.4 damage) except in the Vulnerable window (×1.5).
public class BossController : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;
    [SerializeField] private UnityEngine.AI.NavMeshAgent agent;
    [SerializeField] private List<BossAttack> attacks;
    [SerializeField] private float phase2Threshold = 0.5f;
    [SerializeField] private float phase2SpeedUp = 1.25f;
    [Tooltip("Phase change roar, s (invulnerable)")]
    [SerializeField] private float transitionTime = 2f;

    [Header("Vulnerability")]
    [SerializeField] private float vulnerableDamage = 1.5f;  // in the window
    [SerializeField] private float armoredDamage = 0.4f;     // outside it

    public int Phase { get; private set; } = 1;
    public bool IsVulnerable { get; private set; }
    public string StateName => fsm?.Current is BossState s ? s.Name : "-";
    public event System.Action<int> PhaseChanged;
    public event System.Action<bool> VulnerabilityChanged;

    private EnemyClock clock;   // slow and bullet-time
    private StateMachine fsm;
    private BossPhaseState phase1, phase2;
    private BossTransitionState transition;
    private BossVulnerableState vulnerable;
    private BossAttack last;
    private bool phaseChangePending, vulnerablePending;

    // --- what the states use ---
    public float BusyTimer { get; set; }
    public float SpeedFactor => Phase == 2 ? phase2SpeedUp : 1f;
    public float TransitionTime => transitionTime;
    public float VulnerableTime => last != null ? last.recovery / SpeedFactor : 0f;
    public BossPhaseState CurrentPhaseState => Phase == 2 ? phase2 : phase1;

    void Awake()
    {
        clock = GetComponent<EnemyClock>();
        phase1 = new BossPhaseState(this, 1);
        phase2 = new BossPhaseState(this, 2);
        transition = new BossTransitionState(this);
        vulnerable = new BossVulnerableState(this);

        fsm = new StateMachine();
        fsm.AddTransition(phase1, transition, () => phaseChangePending);
        fsm.AddTransition(vulnerable, transition, () => phaseChangePending);
        fsm.AddTransition(transition, phase2, () => transition.Done);
        fsm.AddTransition(phase1, vulnerable, () => vulnerablePending);
        fsm.AddTransition(phase2, vulnerable, () => vulnerablePending);
        fsm.AddTransition(vulnerable, phase1, () => vulnerable.Done && Phase == 1);
        fsm.AddTransition(vulnerable, phase2, () => vulnerable.Done && Phase == 2);
        fsm.SetState(phase1);
    }

    void Start()
    {
        if (!agent.isOnNavMesh) agent.Warp(transform.position);
        health.DamageScale = armoredDamage;
    }

    void OnEnable() => health.Changed += OnHealthChanged;

    void OnDisable()
    {
        health.Changed -= OnHealthChanged;
        SetVulnerable(false);
    }

    void Update()
    {
        if (!health.IsAlive || clock.Scale <= 0f) return;
        fsm.Tick(clock.DeltaTime);
    }

    // Phase states: approach, or pick an attack in range
    public void FightTick(float dt)
    {
        BusyTimer -= dt;
        if (BusyTimer > 0f) return;

        float distance = Vector3.Distance(transform.position, player.position);
        BossAttack attack = PickAttack(distance);
        if (attack == null)
        {
            agent.SetDestination(player.position);   // close in
            return;
        }
        agent.ResetPath();
        FacePlayer();
        animator.SetTrigger(attack.trigger);
        BusyTimer = (attack.windup + attack.recovery + 0.5f) / SpeedFactor;
        last = attack;
    }

    // Animation event at the end of an attack's active frames: the King
    // overreached and opens up (Vulnerable)
    public void AttackEnd()
    {
        if (last == null || !health.IsAlive || fsm.Current == transition) return;
        vulnerablePending = true;
    }

    public void BeginVulnerable()
    {
        vulnerablePending = false;
        SetVulnerable(true);
    }

    public void EndVulnerable() => SetVulnerable(false);

    public void BeginTransition()
    {
        phaseChangePending = false;
        vulnerablePending = false;
        Phase = 2;
        SetVulnerable(false);
        animator.SetTrigger("Roar");
        clock.BaseAnimatorSpeed = phase2SpeedUp;   // everything faster
        agent.ResetPath();
        health.Invulnerable = true;
        PhaseChanged?.Invoke(Phase);
    }

    public void EndTransition()
    {
        health.Invulnerable = false;
        BusyTimer = 0f;
    }

    private void SetVulnerable(bool value)
    {
        if (IsVulnerable == value) return;
        IsVulnerable = value;
        health.DamageScale = value ? vulnerableDamage : armoredDamage;
        VulnerabilityChanged?.Invoke(value);
    }

    private BossAttack PickAttack(float distance)
    {
        var options = new List<BossAttack>();
        foreach (var a in attacks)
            if (a.phase <= Phase && distance >= a.minRange
                && distance <= a.maxRange && a != last)   // never the same twice in a row
                options.Add(a);
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }

    private void OnHealthChanged(float current, float max)
    {
        if (Phase == 1 && !phaseChangePending && current / max <= phase2Threshold)
            phaseChangePending = true;
    }

    // Kael died: back to phase 1 and normal speed
    public void ResetFight()
    {
        Phase = 1;
        phaseChangePending = vulnerablePending = false;
        SetVulnerable(false);
        clock.BaseAnimatorSpeed = 1f;
        BusyTimer = 0f;
        last = null;
        health.Invulnerable = false;
        health.ResetFull();
        fsm.SetState(phase1);
        PhaseChanged?.Invoke(Phase);
    }

    private void FacePlayer()
    {
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(to);
    }

    void OnDrawGizmos()
    {
        if (fsm?.Current is not BossState s) return;
        Gizmos.color = s.GizmoColor;
        Gizmos.DrawSphere(transform.position + Vector3.up * 4.2f, 0.3f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 4.7f, s.Name);
#endif
    }
}
