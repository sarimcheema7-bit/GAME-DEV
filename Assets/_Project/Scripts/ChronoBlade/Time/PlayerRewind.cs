using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Rewind (R / RB): records Kael at 20 Hz for 3 s; on use, plays the
// buffer backwards over 0.6 s and restores the earlier health.
// Enemies are stopped and Kael is invulnerable meanwhile.
public class PlayerRewind : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PlayerChrono chrono;
    [SerializeField] private Health health;
    [SerializeField] private Animator animator;
    [SerializeField] private DashFeedback ghosts;

    [Tooltip("Seconds of history kept")]
    [SerializeField] private float historySeconds = 3f;
    [Tooltip("Snapshots per second")]
    [SerializeField] private float sampleRate = 20f;
    [Tooltip("Playback duration, s")]
    [SerializeField] private float playbackTime = 0.6f;
    [Tooltip("Meter cost")]
    [SerializeField] private float cost = 50f;
    [Tooltip("Cooldown after use, s")]
    [SerializeField] private float cooldown = 10f;
    [Tooltip("Ghosts left along the rewind path")]
    [SerializeField] private int ghostCount = 6;
    [SerializeField] private SoundData rewindSound;
    [SerializeField] private SoundData deniedSound;

    private RewindBuffer buffer;
    private float sampleTimer, cooldownTimer;

    public bool Rewinding { get; private set; }
    public bool Unlocked { get; set; } = true;   // the story unlocks it in Chapter 3
    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);
    public float Cooldown => cooldown;
    public float Cost => cost;
    public float CooldownReduction { get; set; }   // "Quick Rewind" upgrade
    public bool Ready => Unlocked && !Rewinding && cooldownTimer <= 0f
                         && chrono.Meter.Value >= cost && buffer.Count > 1;

    public event Action Started, Finished;

    void Awake() => buffer = RewindBuffer.ForSeconds(historySeconds, sampleRate);

    void OnEnable()
    {
        input.RewindPressed += TryRewind;
        health.Died += buffer.Clear;
    }

    void OnDisable()
    {
        input.RewindPressed -= TryRewind;
        health.Died -= buffer.Clear;
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;
        if (Rewinding || !health.IsAlive) return;
        sampleTimer -= Time.deltaTime;
        if (sampleTimer > 0f) return;
        sampleTimer = 1f / sampleRate;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        buffer.Push(new RewindSnapshot
        {
            position = transform.position,
            rotation = transform.rotation,
            health = health.Current,
            stateHash = state.fullPathHash,
            normalizedTime = state.normalizedTime,
        });
    }

    private void TryRewind()
    {
        if (!Unlocked) return;
        if (!health.IsAlive || !Ready || ChronoDirector.Instance == null
            || !ChronoDirector.Instance.BeginRewind())
        {
            if (!Rewinding) SoundPlayer.Instance.Play(deniedSound, transform.position);
            return;
        }
        chrono.Meter.TrySpend(cost);
        StartCoroutine(RewindRoutine());
    }

    private IEnumerator RewindRoutine()
    {
        Rewinding = true;
        Started?.Invoke();
        combat.ResetCombo();
        motor.CanMove = false;
        health.Invulnerable = true;
        animator.speed = 0f;   // poses come from the recorded states
        SoundPlayer.Instance.Play(rewindSound, transform.position);

        int nextGhost = 1;
        for (float t = 0f; t < playbackTime; t += Time.unscaledDeltaTime)
        {
            float k = t / playbackTime;
            Apply(buffer.Sample(k));
            if (ghosts != null && k * ghostCount >= nextGhost)
            {
                ghosts.SpawnGhost();
                nextGhost++;
            }
            yield return null;
        }

        RewindSnapshot end = buffer.Oldest;
        // Never end inside geometry: snap to the NavMesh if one is near
        if (NavMesh.SamplePosition(end.position, out var hit, 1.5f, NavMesh.AllAreas))
            end.position = hit.position;
        Apply(end);
        health.SetCurrent(Mathf.Max(health.Current, end.health));

        buffer.Clear();
        animator.speed = 1f;
        health.Invulnerable = false;
        motor.CanMove = true;
        cooldownTimer = Mathf.Max(1f, cooldown - CooldownReduction);
        Rewinding = false;
        ChronoDirector.Instance.EndRewind();
        Finished?.Invoke();
    }

    private void Apply(RewindSnapshot s)
    {
        motor.Teleport(s.position, s.rotation);
        animator.Play(s.stateHash, 0, s.normalizedTime % 1f);
    }
}
