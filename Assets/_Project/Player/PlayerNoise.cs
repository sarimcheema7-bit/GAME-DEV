using UnityEngine;

// Kael makes noise enemies can hear (EnemySensor): running footsteps,
// sword swings and dashes. Walking is quiet.
public class PlayerNoise : MonoBehaviour
{
    [SerializeField] private CharacterController controller;
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private PlayerMotor motor;
    [Tooltip("Faster than this counts as running, m/s")]
    [SerializeField] private float runSpeed = 3.6f;
    [SerializeField] private float footstepRadius = 6f;
    [SerializeField] private float combatRadius = 8f;
    [SerializeField] private float stepInterval = 0.35f;

    private float stepTimer;

    void OnEnable()
    {
        input.AttackPressed += OnAttack;
        motor.Dodged += OnDash;
    }

    void OnDisable()
    {
        input.AttackPressed -= OnAttack;
        motor.Dodged -= OnDash;
    }

    private void OnAttack() => Noise.Emit(transform.position, combatRadius);
    private void OnDash() => Noise.Emit(transform.position, footstepRadius);

    void Update()
    {
        Vector3 v = controller.velocity;
        v.y = 0f;
        if (!controller.isGrounded || v.magnitude < runSpeed) return;
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;
        stepTimer = stepInterval;
        Noise.Emit(transform.position, footstepRadius);
    }
}
