using UnityEngine;
using UnityEngine.AI;

// Skeleton AI: an EnemySensor (vision cone + line of sight + hearing) feeds
// an FSM of state classes (AI/EnemyStates.cs):
//   Patrol → Investigate → Chase → Attack, and from anywhere Stagger (a hit),
//   Frozen (Ice) and Dead. Attack tokens keep at most two attackers on Kael.
// The current state shows as a coloured gizmo and label in the Scene view.
[RequireComponent(typeof(NavMeshAgent), typeof(EnemyClock))]
public class EnemyBrain : MonoBehaviour, IPoolable
{
    private static readonly int AttackId = Animator.StringToHash("Attack");

    [SerializeField] private Transform[] waypoints;
    [SerializeField] private Vision vision;
    [SerializeField] private EnemySensor sensor;
    [SerializeField] private Health playerHealth;
    [SerializeField] private Animator animator;
    [SerializeField] private AttackTokens tokens;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float holdDistance = 3.5f;
    [SerializeField] private float attackCooldown = 1.8f;
    [SerializeField] private float searchDuration = 5f;
    [SerializeField] private float patrolSpeed = 1.5f, chaseSpeed = 3.2f;
    [Tooltip("How long a hit stops the skeleton, s")]
    [SerializeField] private float staggerTime = 0.35f;

    public float AttackRange => attackRange;
    public bool IsAttacking => fsm.Current == attack;
    public bool SeesPlayer => seesPlayer;
    public string StateName => fsm?.Current is EnemyState s ? s.Name : "-";

    // Chrono Rift: always knows where Kael is (no patrol, no losing him)
    public bool Hunt { get; set; }
    public float SpeedMultiplier { get; set; } = 1f;

    // Spawned enemies get their scene references before Awake runs (the
    // spawner instantiates them under an inactive parent)
    public void Init(Health player, AttackTokens attackTokens)
    {
        playerHealth = player;
        tokens = attackTokens;
    }

    private NavMeshAgent agent;
    private EnemyClock clock;   // local time: slow, freeze, bullet-time
    private Health health;
    private Transform player;
    private StateMachine fsm;
    private PatrolState patrol;
    private InvestigateState investigate;
    private ChaseState chase;
    private AttackState attack;
    private StaggerState stagger;
    private FrozenState frozen;
    private DeadState dead;
    private Vector3 home;
    private float staggerTimer;
    private int waypoint;
    private bool seesPlayer;

    // --- what the states use ---
    public float PatrolSpeed => patrolSpeed * SpeedMultiplier;
    public float ChaseSpeed => chaseSpeed * SpeedMultiplier;
    public float HoldDistance => holdDistance;
    public float AttackCooldown => attackCooldown;
    public float SearchDuration => searchDuration;
    public Vector3 LastSeen { get; private set; }
    public Vector3 PointOfInterest { get; private set; }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        clock = GetComponent<EnemyClock>();
        health = GetComponent<Health>();
        player = playerHealth.transform;
        home = transform.position;

        if (sensor == null)
        {
            sensor = gameObject.AddComponent<EnemySensor>();
            if (vision != null) sensor.Configure(vision.Eye, vision.Obstacles);
        }
        sensor.SetTarget(player);

        patrol = new PatrolState(this);
        investigate = new InvestigateState(this);
        chase = new ChaseState(this);
        attack = new AttackState(this);
        stagger = new StaggerState(this);
        frozen = new FrozenState(this);
        dead = new DeadState(this);

        fsm = new StateMachine();
        bool alive() => health == null || health.IsAlive;
        fsm.AddAnyTransition(dead, () => !alive());
        fsm.AddAnyTransition(frozen, () => alive() && clock.Frozen);
        fsm.AddAnyTransition(stagger, () => alive() && !clock.Frozen && staggerTimer > 0f && fsm.Current != stagger);

        fsm.AddTransition(frozen, chase, () => !clock.Frozen && seesPlayer);
        fsm.AddTransition(frozen, investigate, () => !clock.Frozen);
        fsm.AddTransition(stagger, chase, () => staggerTimer <= 0f && seesPlayer);
        fsm.AddTransition(stagger, investigate, () => staggerTimer <= 0f);

        fsm.AddTransition(patrol, chase, () => seesPlayer);
        fsm.AddTransition(patrol, investigate, HeardNoise);
        fsm.AddTransition(investigate, chase, () => seesPlayer);
        fsm.AddTransition(investigate, patrol, () => investigate.Done);
        fsm.AddTransition(chase, attack, () => seesPlayer && InRange(attackRange) && TryTakeToken());
        fsm.AddTransition(chase, investigate, () => !seesPlayer && Arrived() && LookAt(LastSeen));
        fsm.AddTransition(attack, chase, () => !InRange(attackRange + 0.6f) || !playerHealth.IsAlive);
    }

    void OnEnable()
    {
        if (health != null) health.Damaged += OnDamaged;
    }

    void Start()
    {
        // The agent may wake before the NavMeshSurface loads its data: place it again
        if (!agent.isOnNavMesh) agent.Warp(transform.position);
        fsm.SetState(patrol);
    }

    void Update()
    {
        sensor.Sense();
        seesPlayer = playerHealth.IsAlive && (Hunt || sensor.SeesTarget);
        if (seesPlayer) LastSeen = player.position;
        staggerTimer -= clock.DeltaTime;
        // time stopped (rewind, cutscene): hold, but still notice freezing
        if (clock.Scale <= 0f && !clock.Frozen) return;
        fsm.Tick(clock.DeltaTime);
    }

    void OnDisable()
    {
        if (health != null) health.Damaged -= OnDamaged;
        if (fsm != null && health != null && !health.IsAlive) fsm.SetState(dead);
        ReleaseToken();
        Disengage();
    }

    private void OnDamaged(float amount, Vector3 point)
    {
        if (health.LastDamageWasTick || !health.IsAlive) return;   // burn ticks don't stagger
        staggerTimer = staggerTime;
        sensor.SetTarget(player);
        PointOfInterest = player.position;   // hit from behind: turn and look
    }

    // A new noise this frame: it becomes the point of interest
    public bool HeardNoise()
    {
        if (!sensor.ConsumeHeard()) return false;
        PointOfInterest = sensor.HeardPosition;
        return true;
    }

    private bool LookAt(Vector3 p)
    {
        PointOfInterest = p;
        return true;
    }

    // --- actions for the states ---
    public void SetSpeed(float speed) => clock.BaseMoveSpeed = speed;
    public void MoveTo(Vector3 p) { if (agent.isOnNavMesh) agent.SetDestination(p); }
    public void Stop() { if (agent.isOnNavMesh) agent.ResetPath(); }
    public void TriggerAttack() => animator.SetTrigger(AttackId);   // damage comes from animation events
    public bool TryTakeToken() => tokens.TryAcquire(this);
    public void ReleaseToken() { if (tokens != null) tokens.Release(this); }
    public void Engage() => CombatMusic.Engaged.Add(this);
    public void Disengage() => CombatMusic.Engaged.Remove(this);

    public void FacePlayer(float dt)
    {
        Vector3 look = player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 10f * dt);
    }

    public bool InRange(float range) =>
        (player.position - transform.position).sqrMagnitude <= range * range;

    public bool Arrived() =>
        !agent.isOnNavMesh || !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance;

    public void GoToWaypoint() => MoveTo(waypoints.Length > 0 ? waypoints[waypoint].position : home);

    public void NextWaypoint()
    {
        if (waypoints.Length == 0) return;
        waypoint = (waypoint + 1) % waypoints.Length;
        GoToWaypoint();
    }

    // Back from the pool (Chrono Rift): a fresh life at the new spot
    public void OnSpawn()
    {
        home = transform.position;
        staggerTimer = 0f;
        if (!agent.isOnNavMesh) agent.Warp(transform.position);
        fsm.SetState(patrol);
    }

    void OnDrawGizmos()
    {
        if (fsm?.Current is not EnemyState s) return;
        Gizmos.color = s.GizmoColor;
        Gizmos.DrawSphere(transform.position + Vector3.up * 2.6f, 0.18f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2.95f, s.Name);
#endif
    }
}
