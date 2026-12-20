using UnityEngine;

// An enemy's senses, polled by the FSM: a vision cone (110°, 12 m) with a
// line-of-sight raycast, and hearing (6 m) for footsteps and combat noise.
public class EnemySensor : MonoBehaviour
{
    [SerializeField] private Transform eye;
    [Tooltip("Vision cone, degrees")]
    [SerializeField] private float viewAngle = 110f;
    [Tooltip("Vision range, m")]
    [SerializeField] private float viewRange = 12f;
    [Tooltip("Hearing radius, m")]
    [SerializeField] private float hearingRange = 6f;
    [SerializeField] private LayerMask obstacles;

    private Transform target;
    private bool heard;

    public bool SeesTarget { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    public Vector3 HeardPosition { get; private set; }

    public void Configure(Transform eyeTransform, LayerMask obstacleMask)
    {
        eye = eyeTransform;
        obstacles = obstacleMask;
    }

    public void SetTarget(Transform t) => target = t;

    void OnEnable() => Noise.Emitted += OnNoise;
    void OnDisable() => Noise.Emitted -= OnNoise;

    // Returns true once per noise heard (the FSM consumes it)
    public bool ConsumeHeard()
    {
        bool h = heard;
        heard = false;
        return h;
    }

    public void Sense()
    {
        SeesTarget = target != null && CanSee(target.position + Vector3.up * 1.2f);
        if (SeesTarget) LastKnownPosition = target.position;
    }

    private bool CanSee(Vector3 point)
    {
        Vector3 from = eye != null ? eye.position : transform.position + Vector3.up * 1.5f;
        Vector3 forward = eye != null ? eye.forward : transform.forward;
        Vector3 to = point - from;
        if (to.sqrMagnitude > viewRange * viewRange) return false;
        if (Vector3.Angle(forward, to) > viewAngle * 0.5f) return false;
        return !Physics.Raycast(from, to.normalized, to.magnitude, obstacles, QueryTriggerInteraction.Ignore);
    }

    private void OnNoise(Vector3 position, float loudness)
    {
        float reach = Mathf.Min(loudness, hearingRange);
        if ((position - transform.position).sqrMagnitude > reach * reach) return;
        heard = true;
        HeardPosition = position;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 from = eye != null ? eye.position : transform.position + Vector3.up * 1.5f;
        Vector3 forward = eye != null ? eye.forward : transform.forward;
        Gizmos.color = SeesTarget ? Color.red : Color.yellow;
        Gizmos.DrawLine(from, from + Quaternion.Euler(0, -viewAngle / 2, 0) * forward * viewRange);
        Gizmos.DrawLine(from, from + Quaternion.Euler(0, viewAngle / 2, 0) * forward * viewRange);
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, hearingRange);
    }
}
