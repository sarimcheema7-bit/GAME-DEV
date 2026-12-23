using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Scrolling credits (UI Toolkit, Credits.uxml) over a dark screen; any skip
// input ends them early
public class CreditsRoll : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [TextArea(6, 20)]
    [SerializeField] private string credits = "";
    [Tooltip("Scroll speed, px per second (panel units)")]
    [SerializeField] private float speed = 90f;
    [Tooltip("Fade in/out time, s")]
    [SerializeField] private float fade = 1f;

    private InputAction skip, submit;
    private VisualElement root, content;

    void Start()
    {
        skip = InputSystem.actions.FindAction("Player/Pause");
        submit = InputSystem.actions.FindAction("Player/Interact");
        root = document.rootVisualElement.Q("credits-root");
        content = root.Q("credits-content");
        var text = new Label(credits) { enableRichText = true };
        text.AddToClassList("credits-line");
        content.Add(text);
        root.AddToClassList("hidden");
    }

    public static bool Rolling { get; private set; }   // touch controls hide during the credits

    void OnDestroy() => Rolling = false;

    public void Play(Action done) => StartCoroutine(Run(done));

    private IEnumerator Run(Action done)
    {
        Rolling = true;
        root.style.opacity = 0f;
        root.RemoveFromClassList("hidden");
        yield return null;   // one frame for layout
        // start just below the screen, stop with the last line at mid-screen
        float height = root.layout.height;
        float y = height;
        float end = -content.layout.height + height * 0.5f;
        content.style.top = y;

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            root.style.opacity = t / fade;
            yield return null;
        }
        root.style.opacity = 1f;

        while (y > end)
        {
            if (skip.WasPressedThisFrame() || submit.WasPressedThisFrame()) break;
            y -= speed * Time.unscaledDeltaTime;
            content.style.top = y;
            yield return null;
        }

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            root.style.opacity = 1f - t / fade;
            yield return null;
        }
        Rolling = false;
        done?.Invoke();
    }
}
