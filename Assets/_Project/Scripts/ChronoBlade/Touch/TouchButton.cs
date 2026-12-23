using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

// Holds a virtual gamepad button down while a finger is on it, with a
// press flash so the player can feel it without haptics
public class TouchButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
{
    [InputControl(layout = "Button")]
    [SerializeField] private string buttonPath = "<Gamepad>/buttonSouth";
    [SerializeField] private Graphic face;
    [Tooltip("Scale while pressed")]
    [SerializeField] private float pressedScale = 0.88f;

    private Color idleColor;
    private int pointers;

    protected override string controlPathInternal
    {
        get => buttonPath;
        set => buttonPath = value;
    }

    void Awake()
    {
        if (face != null) idleColor = face.color;
    }

    protected override void OnDisable()
    {
        if (pointers > 0 && control != null) SendValueToControl(0f);   // hidden mid-press
        pointers = 0;
        Show(false);
        base.OnDisable();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointers++ == 0)
        {
            SendValueToControl(1f);
            Show(true);
        }
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointers == 0 || --pointers > 0) return;
        SendValueToControl(0f);
        Show(false);
    }

    private void Show(bool pressed)
    {
        transform.localScale = Vector3.one * (pressed ? pressedScale : 1f);
        if (face == null) return;
        var c = idleColor;
        if (pressed) c = new Color(Mathf.Min(1f, c.r + 0.35f), Mathf.Min(1f, c.g + 0.35f), Mathf.Min(1f, c.b + 0.35f), Mathf.Min(1f, c.a + 0.3f));
        face.color = c;
    }
}
