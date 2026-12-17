using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Owns every time effect so they never fight:
//  - bullet-time: enemies at 0.25 speed via ChronoTime, player unaffected
//  - rewind: enemies stopped
//  - slow-motion finishers: the only user of Time.timeScale (besides hitstop/pause)
// Rules: a finisher cancels bullet-time; finishers never start during a rewind.
public class ChronoDirector : MonoBehaviour
{
    public static ChronoDirector Instance { get; private set; }

    [Header("Bullet-time")]
    [Tooltip("Enemy time scale during bullet-time")]
    [SerializeField] private float bulletScale = 0.25f;
    [Tooltip("Bullet-time duration, s")]
    [SerializeField] private float bulletDuration = 2.5f;
    [Tooltip("Post-FX blend in/out time, s (real time)")]
    [SerializeField] private float blendTime = 0.15f;
    [SerializeField] private Volume chronoVolume;
    [Tooltip("Lens distortion at the start of the pulse")]
    [SerializeField] private float pulseDistortion = -0.55f;
    [SerializeField] private float restDistortion = -0.2f;

    [Header("Rewind")]
    [SerializeField] private Volume rewindVolume;

    [Header("Finisher")]
    [Tooltip("Global time scale during a finisher")]
    [SerializeField] private float finisherScale = 0.2f;
    [Tooltip("Finisher duration, s (real time)")]
    [SerializeField] private float finisherDuration = 0.6f;
    [Tooltip("Time to ease back to normal speed, s (real time)")]
    [SerializeField] private float restoreTime = 0.25f;
    [Tooltip("Camera field-of-view punch, degrees")]
    [SerializeField] private float fovPunch = -12f;
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private CinemachineImpulseSource impulse;
    [SerializeField] private GameObject finisherVfx;
    [SerializeField] private GameObject finisherRingVfx;
    [SerializeField] private SoundData finisherSound;

    [Header("Music")]
    [SerializeField] private CombatMusic music;

    private float bulletTimer, baseFov, pulse;
    private LensDistortion distortion;
    private Coroutine finisher;

    public bool BulletTimeActive => bulletTimer > 0f;
    public bool RewindActive { get; private set; }
    public bool CutsceneActive { get; set; }   // enemies hold still during cutscenes
    public bool FinisherActive => finisher != null;
    public float BulletTimeBonus { get; set; }   // "Extended Focus" upgrade

    public event Action BulletTimeStarted;
    public event Action<Vector3> FinisherStarted;

    void Awake()
    {
        Instance = this;
        // .profile makes a runtime copy, so the asset is never modified
        if (chronoVolume != null) chronoVolume.profile.TryGet(out distortion);
        if (playerCamera != null) baseFov = playerCamera.Lens.FieldOfView;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        ChronoTime.EnemyTimeScale = 1f;
    }

    public void StartBulletTime()
    {
        if (RewindActive || FinisherActive || CutsceneActive) return;
        bulletTimer = bulletDuration + BulletTimeBonus;
        pulse = 1f;
        BulletTimeStarted?.Invoke();
    }

    public void EndBulletTime() => bulletTimer = 0f;

    public bool BeginRewind()
    {
        if (RewindActive || FinisherActive) return false;
        EndBulletTime();
        RewindActive = true;
        return true;
    }

    public void EndRewind() => RewindActive = false;

    public bool TryFinisher(Vector3 point)
    {
        if (RewindActive || FinisherActive || Time.timeScale == 0f) return false;
        EndBulletTime();   // the finisher wins
        finisher = StartCoroutine(FinisherRoutine(point));
        FinisherStarted?.Invoke(point);
        return true;
    }

    private IEnumerator FinisherRoutine(Vector3 point)
    {
        HitStop.Instance.Blocked = true;
        Time.timeScale = finisherScale;
        VfxPool.Spawn(finisherVfx, point, Quaternion.identity, 2f);
        VfxPool.Spawn(finisherRingVfx, point, Quaternion.identity, 1f, Color.white);
        SoundPlayer.Instance.Play(finisherSound, point);
        if (impulse != null) impulse.GenerateImpulse(1.2f);

        for (float t = 0f; t < finisherDuration; t += Time.unscaledDeltaTime)
        {
            while (Time.timeScale == 0f) yield return null;   // paused: hold
            // FOV punch in, then ease back during the hold
            float k = t / finisherDuration;
            SetFov(baseFov + fovPunch * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.2f)));
            yield return null;
        }
        SetFov(baseFov);

        for (float t = 0f; t < restoreTime; t += Time.unscaledDeltaTime)
        {
            if (Time.timeScale > 0f)
                Time.timeScale = Mathf.Lerp(finisherScale, 1f, t / restoreTime);
            yield return null;
        }
        if (Time.timeScale > 0f) Time.timeScale = 1f;
        HitStop.Instance.Blocked = false;
        finisher = null;
    }

    private void SetFov(float fov)
    {
        if (playerCamera == null) return;
        var lens = playerCamera.Lens;
        lens.FieldOfView = fov;
        playerCamera.Lens = lens;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale > 0f) bulletTimer -= dt;

        ChronoTime.EnemyTimeScale = RewindActive || CutsceneActive ? 0f
                                  : BulletTimeActive ? bulletScale : 1f;

        float step = dt / Mathf.Max(0.01f, blendTime);
        if (chronoVolume != null)
            chronoVolume.weight = Mathf.MoveTowards(chronoVolume.weight,
                BulletTimeActive ? 1f : 0f, step);
        if (rewindVolume != null)
            rewindVolume.weight = Mathf.MoveTowards(rewindVolume.weight,
                RewindActive ? 1f : 0f, step);

        pulse = Mathf.MoveTowards(pulse, 0f, dt / 0.3f);
        if (distortion != null)
            distortion.intensity.value = Mathf.Lerp(restDistortion, pulseDistortion, pulse);

        if (music != null)
            music.SetTimeWarp(chronoVolume != null ? chronoVolume.weight
                              : BulletTimeActive ? 1f : 0f);
    }
}
