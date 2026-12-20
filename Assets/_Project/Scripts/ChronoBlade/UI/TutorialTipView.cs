using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Shows tutorial tips one after another: slides in, holds, fades out.
// Waits while the game is paused (story dialogue), so it isn't missed.
public class TutorialTipView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text keys;
    [SerializeField] private TMP_Text text;
    [SerializeField] private float hold = 6f;
    [SerializeField] private float fade = 0.35f;

    private readonly Queue<(string, string)> queue = new();
    private Coroutine running;
    private Vector2 home;

    void Awake()
    {
        home = ((RectTransform)transform).anchoredPosition;
        group.alpha = 0f;
    }

    void OnEnable() => TutorialTip.Shown += Enqueue;
    void OnDisable() => TutorialTip.Shown -= Enqueue;

    private void Enqueue(string k, string t)
    {
        queue.Enqueue((k, t));
        running ??= StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var rt = (RectTransform)transform;
        while (queue.Count > 0)
        {
            while (GamePause.IsPaused) yield return null;
            var (k, t) = queue.Dequeue();
            keys.text = k;
            text.text = t;
            for (float x = 0f; x < fade; x += Time.unscaledDeltaTime)
            {
                float a = x / fade;
                group.alpha = a;
                rt.anchoredPosition = home + Vector2.left * (40f * (1f - a));
                yield return null;
            }
            group.alpha = 1f;
            rt.anchoredPosition = home;
            for (float x = 0f; x < hold; x += GamePause.IsPaused ? 0f : Time.unscaledDeltaTime) yield return null;
            for (float x = 0f; x < fade; x += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - x / fade;
                yield return null;
            }
            group.alpha = 0f;
        }
        running = null;
    }
}
