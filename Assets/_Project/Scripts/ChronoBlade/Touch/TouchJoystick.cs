using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

// Floating thumbstick: the ring appears under the thumb wherever it lands in
// this area and drives a virtual gamepad stick (left stick = Move)
public class TouchJoystick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [InputControl(layout = "Vector2")]
    [SerializeField] private string stickPath = "<Gamepad>/leftStick";
    [SerializeField] private RectTransform ring;
    [SerializeField] private RectTransform knob;
    [Tooltip("Knob travel at full tilt, canvas units")]
    [SerializeField] private float radius = 110f;
    [Tooltip("Ring alpha while no thumb is on it")]
    [SerializeField] private float idleAlpha = 0.35f;

    private RectTransform area;
    private CanvasGroup ringGroup;
    private Vector2 restPosition;
    private int pointerId = int.MinValue;

    protected override string controlPathInternal
    {
        get => stickPath;
        set => stickPath = value;
    }

    void Awake()
    {
        area = (RectTransform)transform;
        ringGroup = ring.GetComponent<CanvasGroup>();
        restPosition = ring.anchoredPosition;
        SetIdle();
    }

    protected override void OnDisable()
    {
        pointerId = int.MinValue;
        SetIdle();
        base.OnDisable();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId != int.MinValue) return;
        pointerId = e.pointerId;
        ring.anchoredPosition = ToArea(e);
        knob.anchoredPosition = Vector2.zero;
        if (ringGroup != null) ringGroup.alpha = 1f;
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != pointerId) return;
        Vector2 offset = Vector2.ClampMagnitude(ToArea(e) - ring.anchoredPosition, radius);
        knob.anchoredPosition = offset;
        SendValueToControl(offset / radius);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != pointerId) return;
        pointerId = int.MinValue;
        SetIdle();
    }

    private void SetIdle()
    {
        if (ring == null) return;
        ring.anchoredPosition = restPosition;
        knob.anchoredPosition = Vector2.zero;
        if (ringGroup != null) ringGroup.alpha = idleAlpha;
        if (control != null) SendValueToControl(Vector2.zero);   // no device before OnEnable
    }

    // Pointer position in the area's local space (same space as the ring's anchoredPosition)
    private Vector2 ToArea(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local);
        return local;
    }
}
