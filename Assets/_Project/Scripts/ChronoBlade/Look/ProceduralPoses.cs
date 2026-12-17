using UnityEngine;

// Small procedural touches on top of the Animator (applied in LateUpdate,
// after the animation pose): a forward lean during the dash, and Kael
// glancing at ECHO when he has been idle for a while.
public class ProceduralPoses : MonoBehaviour
{
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private Transform hips;
    [SerializeField] private Transform head;
    [SerializeField] private Transform echo;

    [Header("Dash lean")]
    [Tooltip("Forward lean at the start of a dash, degrees")]
    [SerializeField] private float leanAngle = 22f;
    [Tooltip("Lean recovery time, s")]
    [SerializeField] private float leanRecover = 0.3f;

    [Header("Idle glance at ECHO")]
    [Tooltip("Idle time before Kael looks at ECHO, s")]
    [SerializeField] private float idleDelay = 5f;
    [Tooltip("Largest head turn, degrees")]
    [SerializeField] private float maxHeadTurn = 55f;
    [Tooltip("Glance blend speed")]
    [SerializeField] private float glanceSpeed = 3f;

    private float lean, idleTime, glance;

    void OnEnable() => motor.Dodged += OnDash;
    void OnDisable() => motor.Dodged -= OnDash;

    private void OnDash() => lean = 1f;

    void LateUpdate()
    {
        float dt = Time.deltaTime;

        lean = Mathf.MoveTowards(lean, 0f, dt / leanRecover);
        if (lean > 0f && hips != null)
            hips.rotation = Quaternion.AngleAxis(leanAngle * lean, transform.right) * hips.rotation;

        bool idle = motor.CanMove && motor.PlanarSpeed < 0.1f && motor.IsGrounded;
        idleTime = idle ? idleTime + dt : 0f;
        bool wantGlance = idle && idleTime > idleDelay && echo != null && echo.gameObject.activeInHierarchy;
        glance = Mathf.MoveTowards(glance, wantGlance ? 1f : 0f, dt * glanceSpeed);
        if (glance <= 0f || head == null) return;

        Vector3 to = echo.position - head.position;
        Quaternion turn = Quaternion.FromToRotation(transform.forward, to.normalized);
        float angle = Quaternion.Angle(Quaternion.identity, turn);
        if (angle > maxHeadTurn)
            turn = Quaternion.Slerp(Quaternion.identity, turn, maxHeadTurn / angle);
        head.rotation = Quaternion.Slerp(Quaternion.identity, turn, glance) * head.rotation;
    }
}
