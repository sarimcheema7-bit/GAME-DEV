using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

// Drag anywhere in this area to turn the camera. Feeds a virtual mouse delta,
// so the camera keeps the gain it has for the mouse; the buttons on top of the
// area take their own touches first.
public class TouchLookArea : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [InputControl(layout = "Vector2")]
    [SerializeField] private string deltaPath = "<Mouse>/delta";
    [Tooltip("Screen pixels of drag -> mouse delta; the Settings camera sensitivity applies on top")]
    [SerializeField] private float sensitivity = 0.6f;

    private int pointerId = int.MinValue;

    protected override string controlPathInternal
    {
        get => deltaPath;
        set => deltaPath = value;
    }

    protected override void OnDisable()
    {
        pointerId = int.MinValue;
        base.OnDisable();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId == int.MinValue) pointerId = e.pointerId;
    }

    // Pointer delta resets itself every input update, so only movement is sent
    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != pointerId) return;
        // pixels -> 1080p reference, so a swipe turns the same on any screen
        float scale = sensitivity * 1080f / Mathf.Max(1, Screen.height);
        SendValueToControl(e.delta * scale);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == pointerId) pointerId = int.MinValue;
    }
}
