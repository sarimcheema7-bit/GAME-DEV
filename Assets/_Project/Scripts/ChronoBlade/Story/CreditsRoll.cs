using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Scrolling credits over a dark panel; any skip input ends them early
public class CreditsRoll : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform content;
    [Tooltip("Scroll speed, px per second")]
    [SerializeField] private float speed = 90f;
    [Tooltip("Fade in/out time, s")]
    [SerializeField] private float fade = 1f;

    private InputAction skip, submit;

    void Awake()
    {
        group.alpha = 0f;
        group.blocksRaycasts = false;
        skip = InputSystem.actions.FindAction("Player/Pause");
        submit = InputSystem.actions.FindAction("Player/Interact");
    }

    public void Play(Action done) => StartCoroutine(Run(done));

    private IEnumerator Run(Action done)
    {
        // Content hangs from its top edge on the bottom of the screen: start just
        // out of sight, stop with the last line at mid-screen
        float height = ((RectTransform)content.parent).rect.height;
        content.anchoredPosition = Vector2.zero;
        float end = content.rect.height + height * 0.5f;

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / fade;
            yield return null;
        }
        group.alpha = 1f;

        while (content.anchoredPosition.y < end)
        {
            if (skip.WasPressedThisFrame() || submit.WasPressedThisFrame()) break;
            content.anchoredPosition += Vector2.up * (speed * Time.unscaledDeltaTime);
            yield return null;
        }

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / fade;
            yield return null;
        }
        done?.Invoke();
    }
}
