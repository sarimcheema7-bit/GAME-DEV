using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// One enemy's local time: global ChronoTime x slow status x freeze.
// The AI reads DeltaTime for its timers; the clock drives the animator
// and NavMeshAgent speeds, so the brain sets Base* values, never the raw ones.
[DefaultExecutionOrder(-50)]
public class EnemyClock : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private NavMeshAgent agent;

    private float slowFactor = 1f, slowTimer, freezeTimer;

    // Every active enemy (encounter checks, spawners) without Find calls
    public static readonly List<EnemyClock> All = new();
    public Health Health { get; private set; }

    public float BaseMoveSpeed { get; set; }
    public float BaseAnimatorSpeed { get; set; } = 1f;
    public bool Frozen => freezeTimer > 0f;
    public bool Slowed => slowTimer > 0f;
    public float Scale => Frozen ? 0f
        : (Slowed ? slowFactor : 1f) * ChronoTime.EnemyTimeScale;
    public float DeltaTime => Time.deltaTime * Scale;

    void Awake()
    {
        if (agent != null) BaseMoveSpeed = agent.speed;
        Health = GetComponent<Health>();
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => All.Clear();

    // percent: 0.4 = 40 % slower. Re-applying refreshes, does not stack.
    public void Slow(float percent, float duration)
    {
        slowFactor = Mathf.Clamp01(1f - percent);
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void Freeze(float duration) =>
        freezeTimer = Mathf.Max(freezeTimer, duration);

    public void ClearStatus() => slowTimer = freezeTimer = 0f;

    void Update()
    {
        // Status durations run in game time, not local time: a freeze must end
        slowTimer -= Time.deltaTime;
        freezeTimer -= Time.deltaTime;

        float s = Scale;
        if (animator != null) animator.speed = BaseAnimatorSpeed * s;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.speed = BaseMoveSpeed * s;
            agent.isStopped = s <= 0.01f;
        }
    }
}
