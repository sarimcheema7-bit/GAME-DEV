using System;
using UnityEngine;

// Perfect dodge: an enemy hit lands on Kael's dash i-frames within the
// window after the dash started. Triggers bullet-time.
public class PerfectDodge : MonoBehaviour
{
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private Health health;
    [Tooltip("Max time between dash start and the blocked hit, s (difficulty sets it)")]
    [SerializeField] private float window = 0.2f;
    [Tooltip("Minimum time between perfect dodges, s")]
    [SerializeField] private float cooldown = 1f;
    [SerializeField] private SoundData perfectSound;
    [SerializeField] private Color popupColor = new(0f, 0.9f, 1f);

    private float nextAllowed;

    public float Window { get => window; set => window = value; }
    public event Action<Vector3> Performed;   // meter, Echo Strike, stats

    void OnEnable() => health.Blocked += OnBlocked;
    void OnDisable() => health.Blocked -= OnBlocked;

    private void OnBlocked(Vector3 hitPoint)
    {
        if (Time.time < nextAllowed) return;
        if (Time.time - motor.LastDashTime > window) return;
        nextAllowed = Time.time + cooldown;

        SoundPlayer.Instance.Play(perfectSound, transform.position);
        ChronoPopup.Show("PERFECT", popupColor);
        if (ChronoDirector.Instance != null) ChronoDirector.Instance.StartBulletTime();
        Performed?.Invoke(transform.position);
    }
}
