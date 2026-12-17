using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class SpeakerStyle
{
    public Speaker speaker;
    public string displayName = "ECHO";
    public Color color = new(0.5f, 0.96f, 1f);
    public SoundData blip;
}

// Plays dialogue sequences one after another through DialogueView.
// E / A completes the typing, then moves to the next line.
public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner Instance { get; private set; }

    [SerializeField] private DialogueView view;
    [SerializeField] private PlayerInputReader playerInput;
    [SerializeField] private SpeakerStyle[] speakers;
    [Tooltip("Characters typed per second")]
    [SerializeField] private float typeSpeed = 45f;
    [Tooltip("Auto-advance for barks whose lines have none, s")]
    [SerializeField] private float barkHold = 2.6f;
    [Tooltip("Characters between voice blips")]
    [SerializeField] private int blipEvery = 3;

    private readonly Queue<(DialogueSequence seq, Action done)> queue = new();
    private InputAction advance;
    private Coroutine running;
    private bool advanceRequested;

    public bool IsPlaying => running != null;

    // Same as pressing E / A: finish typing, or go to the next line
    public void Advance() => advanceRequested = true;

    private bool AdvancePressed()
    {
        bool pressed = advance.WasPressedThisFrame() || advanceRequested;
        advanceRequested = false;
        return pressed;
    }
    public event Action<Speaker> LineStarted;

    void Awake()
    {
        Instance = this;
        advance = InputSystem.actions.FindAction("Player/Interact");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        GamePause.Set(this, false);
    }

    public void Play(DialogueSequence seq, Action done = null)
    {
        if (seq == null || seq.lines == null || seq.lines.Length == 0) { done?.Invoke(); return; }
        queue.Enqueue((seq, done));
        if (running == null) running = StartCoroutine(Run());
    }

    // Cutscene skip: drop everything still queued
    public void StopAll()
    {
        queue.Clear();
        if (running != null) StopCoroutine(running);
        running = null;
        view.Hide();
        Pause(false);
    }

    public SpeakerStyle Style(Speaker s)
    {
        foreach (var style in speakers) if (style.speaker == s) return style;
        return speakers.Length > 0 ? speakers[0] : new SpeakerStyle();
    }

    private IEnumerator Run()
    {
        while (queue.Count > 0)
        {
            var (seq, done) = queue.Dequeue();
            if (seq.pausesGame) Pause(true);
            foreach (var line in seq.lines)
                yield return PlayLine(seq, line);
            if (seq.pausesGame) Pause(false);
            view.Hide();
            done?.Invoke();
        }
        running = null;
    }

    private IEnumerator PlayLine(DialogueSequence seq, DialogueLine line)
    {
        var style = Style(line.speaker);
        string header = string.IsNullOrEmpty(seq.headerOverride) ? style.displayName : seq.headerOverride;
        view.Show(header, style.color, line.text, !seq.pausesGame && line.autoAdvance <= 0f);
        LineStarted?.Invoke(line.speaker);
        advanceRequested = false;
        yield return null;   // the key that started the sequence must not skip line one

        int total = line.text.Length, shown = 0;
        float typed = 0f;
        while (shown < total)
        {
            if (AdvancePressed()) { shown = total; break; }
            typed += Time.unscaledDeltaTime * typeSpeed;
            int now = Mathf.Min(total, (int)typed);
            if (now / blipEvery > shown / blipEvery && style.blip != null)
                SoundPlayer.Instance.Play(style.blip, transform.position);
            shown = now;
            view.SetVisible(shown);
            yield return null;
        }
        view.SetVisible(total);
        yield return null;

        float hold = line.autoAdvance > 0f ? line.autoAdvance
                   : seq.pausesGame ? -1f : barkHold;
        for (float t = 0f; hold < 0f || t < hold; t += Time.unscaledDeltaTime)
        {
            if (AdvancePressed()) break;
            yield return null;
        }
    }

    private void Pause(bool value)
    {
        GamePause.Set(this, value);
        if (playerInput != null) playerInput.enabled = !value;   // no swing when the box closes
    }
}
