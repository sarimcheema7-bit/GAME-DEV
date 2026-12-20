using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private Health health;
    [SerializeField] private Transform cameraTransform;

    [Header("Бег")]
    [SerializeField] private float moveSpeed = 5.5f;     // обычный бег
    [SerializeField] private float sprintSpeed = 8.5f;   // с Shift
    [SerializeField] private float acceleration = 40f;
    [SerializeField] private float turnSharpness = 16f;

    [Header("Прыжок")]
    [SerializeField] private float jumpHeight = 1.1f;
    [SerializeField] private float gravity = -25f;

    [Header("Рывок (ChronoBlade dash, replaces the roll)")]
    [Tooltip("Distance covered by one dash, m")]
    [SerializeField] private float dashDistance = 5f;
    [Tooltip("Dash duration, s")]
    [SerializeField] private float dashDuration = 0.15f;
    [Tooltip("I-frames from the dash start, s")]
    [SerializeField] private float dashInvulnerableTime = 0.2f;
    [Tooltip("Dash charges")]
    [SerializeField] private int dashCharges = 2;
    [Tooltip("Time to refill one charge, s")]
    [SerializeField] private float dashRecharge = 0.6f;

    private CharacterController controller;
    private Vector3 planarVelocity;
    private float verticalVelocity;
    private Vector3 dodgeDirection;
    private float dodgeTimer, invulnerableTimer, dashTravelled;

    public bool CanMove { get; set; } = true;
    public bool IsGrounded => controller.isGrounded;
    public bool IsDodging => dodgeTimer > 0f;
    public float PlanarSpeed => planarVelocity.magnitude;
    public float VerticalSpeed => verticalVelocity;
    public DashCharges Charges { get; private set; }
    public float DashDuration => dashDuration;
    public float LastDashTime { get; private set; } = -100f;
    public Vector3 DashDirection => dodgeDirection;
    public float BaseDashRecharge => dashRecharge;

    public event Action Jumped;
    public event Action Dodged;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null) cameraTransform = Camera.main.transform;
        Charges = new DashCharges(dashCharges, dashRecharge);
    }

    void OnEnable()
    {
        input.JumpPressed += TryJump;
        input.DodgePressed += TryDodge;
    }

    void OnDisable()
    {
        input.JumpPressed -= TryJump;
        input.DodgePressed -= TryDodge;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Charges.Tick(dt);
        UpdateInvulnerability(dt);

        bool dashing = IsDodging;
        if (dashing) UpdateDodge(dt);
        else UpdateWalk(dt);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * dt;

        controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

        if (dashing && !IsDodging)
            planarVelocity = dodgeDirection * moveSpeed;   // keep some momentum
    }

    private void UpdateWalk(float dt)
    {
        Vector3 wish = Vector3.zero;
        if (CanMove)
        {
            wish = CameraRelative(input.Move)
                 * (input.Sprint ? sprintSpeed : moveSpeed);
            if (wish.sqrMagnitude > 0.01f)
                FaceDirection(wish, dt);
        }
        planarVelocity = Vector3.MoveTowards(planarVelocity, wish,
                                             acceleration * dt);
    }

    // Distance-exact: the last step covers only what is left, so the dash
    // is always dashDistance long whatever the frame rate
    private void UpdateDodge(float dt)
    {
        dodgeTimer -= dt;
        float step = Mathf.Min(dashDistance / dashDuration * dt,
                               dashDistance - dashTravelled);
        dashTravelled += step;
        planarVelocity = dt > 0f ? dodgeDirection * (step / dt) : Vector3.zero;
        if (dashTravelled >= dashDistance - 0.001f) dodgeTimer = 0f;
    }

    // I-frames can outlast the dash itself by a few frames: forgiving timing
    private void UpdateInvulnerability(float dt)
    {
        if (invulnerableTimer <= 0f) return;
        invulnerableTimer -= dt;
        if (invulnerableTimer <= 0f) health.Invulnerable = false;
    }

    private void TryJump()
    {
        if (!CanMove || !controller.isGrounded || IsDodging) return;
        verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
        Jumped?.Invoke();
    }

    private void TryDodge()
    {
        if (!CanMove || IsDodging || !health.IsAlive) return;
        if (!Charges.TryConsume()) return;

        Vector3 dir = CameraRelative(input.Move);
        dodgeDirection = dir.sqrMagnitude > 0.01f ? dir.normalized
                                                  : transform.forward;
        transform.rotation = Quaternion.LookRotation(dodgeDirection);
        dodgeTimer = dashDuration;
        dashTravelled = 0f;
        invulnerableTimer = dashInvulnerableTime;
        health.Invulnerable = true;
        LastDashTime = Time.time;
        Dodged?.Invoke();
    }

    private Vector3 CameraRelative(Vector2 move)
    {
        Vector3 f = cameraTransform.forward; f.y = 0f; f.Normalize();
        Vector3 r = cameraTransform.right;   r.y = 0f; r.Normalize();
        return f * move.y + r * move.x;
    }

    private void FaceDirection(Vector3 direction, float dt)
    {
        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, target,
            1f - Mathf.Exp(-turnSharpness * dt));
    }

    // Толчок, который затухает с ускорением, — рывок при ударе
    public void Nudge(Vector3 velocity) => planarVelocity = velocity;

    // Jump pads: an upward launch (the CharacterController has no rigidbody to push)
    public void Launch(float upSpeed, Vector3 planar)
    {
        verticalVelocity = upSpeed;
        planarVelocity = planar;
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;   // иначе контроллер «откатит» позицию
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = true;
        planarVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }
}
