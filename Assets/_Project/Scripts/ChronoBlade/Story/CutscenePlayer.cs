using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

// Plays a Timeline cutscene: player input off, enemies held, HUD hidden,
// letterbox bars in. Esc / Start skips to the end.
public class CutscenePlayer : MonoBehaviour
{
    public static CutscenePlayer Current { get; private set; }
    private static int skipFrame = -1;

    // The pause menu ignores Esc while a cutscene runs (and on the frame it was skipped)
    public static bool BlocksPause => Current != null || Time.frameCount == skipFrame;

    [SerializeField] private PlayableDirector director;
    [SerializeField] private bool skippable = true;

    [Header("Scene hooks")]
    [SerializeField] private PlayerInputReader playerInput;
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private CanvasGroup hud;
    [SerializeField] private RectTransform letterboxTop, letterboxBottom;
    [SerializeField] private CanvasGroup skipHint;
    [Tooltip("Gameplay orbit camera, recentred behind Kael when control returns")]
    [SerializeField] private CinemachineOrbitalFollow orbit;
    [Tooltip("Letterbox bar height, px")]
    [SerializeField] private float barHeight = 110f;
    [Tooltip("Bar slide time, s")]
    [SerializeField] private float barTime = 0.4f;

    private InputAction skip;
    private Action onDone;
    private bool finishing;

    public PlayableDirector Director => director;
    public bool IsPlaying => Current == this;

    void Awake()
    {
        skip = InputSystem.actions.FindAction("Player/Pause");
        director.playOnAwake = false;
        director.stopped += OnStopped;
    }

    void OnDestroy()
    {
        if (director != null) director.stopped -= OnStopped;
        if (Current == this) Current = null;
    }

    public void Play(Action done = null)
    {
        if (Current != null) Current.Finish();
        Current = this;
        onDone = done;
        finishing = false;
        SetGameplay(false);
        director.time = 0;
        director.Play();
    }

    void Update()
    {
        if (!IsPlaying) return;
        if (skippable && skip.WasPressedThisFrame())
        {
            skipFrame = Time.frameCount;
            if (DialogueRunner.Instance != null) DialogueRunner.Instance.StopAll();
            director.time = director.duration;   // jump to the end: final camera, end state
            director.Evaluate();
            director.Stop();
        }
    }

    private void OnStopped(PlayableDirector _)
    {
        if (IsPlaying) Finish();
    }

    private void Finish()
    {
        if (finishing) return;
        finishing = true;
        Current = null;
        RecentreCamera();
        SetGameplay(true);
        var done = onDone;
        onDone = null;
        done?.Invoke();
    }

    // World-space orbit: yaw = Kael's facing, pitch = the default
    private void RecentreCamera()
    {
        if (orbit == null || motor == null) return;
        orbit.HorizontalAxis.Value = motor.transform.eulerAngles.y;
        orbit.VerticalAxis.Value = orbit.VerticalAxis.Center;
    }

    private void SetGameplay(bool on)
    {
        if (playerInput != null) playerInput.enabled = on;
        if (motor != null) motor.CanMove = on;
        if (ChronoDirector.Instance != null) ChronoDirector.Instance.CutsceneActive = !on;
        StopAllCoroutines();
        StartCoroutine(Bars(on ? 0f : 1f));
    }

    private IEnumerator Bars(float target)
    {
        float start = letterboxTop != null ? letterboxTop.sizeDelta.y / barHeight : 0f;
        for (float t = 0f; t < barTime; t += Time.unscaledDeltaTime)
        {
            Apply(Mathf.Lerp(start, target, t / barTime));
            yield return null;
        }
        Apply(target);
    }

    private void Apply(float k)
    {
        if (letterboxTop != null) letterboxTop.sizeDelta = new Vector2(0f, barHeight * k);
        if (letterboxBottom != null) letterboxBottom.sizeDelta = new Vector2(0f, barHeight * k);
        if (hud != null) hud.alpha = 1f - k;
        if (skipHint != null) skipHint.alpha = skippable ? k : 0f;
    }
}
