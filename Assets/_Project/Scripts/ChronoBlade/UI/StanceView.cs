using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Stance indicator: three element icons, the active one glowing and
// enlarged, locked ones greyed out
public class StanceView : MonoBehaviour
{
    [SerializeField] private PlayerElements elements;
    [Tooltip("One per stance, in key order")]
    [SerializeField] private Image[] icons;
    [SerializeField] private TMP_Text[] labels;
    [SerializeField] private TMP_Text activeName;
    [SerializeField] private Color locked = new(0.35f, 0.35f, 0.4f, 0.35f);
    [Tooltip("Inactive icon alpha")]
    [SerializeField] private float inactiveAlpha = 0.35f;
    [Tooltip("Active icon scale")]
    [SerializeField] private float activeScale = 1.25f;

    void OnEnable()
    {
        elements.StanceChanged += OnChanged;
        elements.UnlocksChanged += Redraw;
    }

    void OnDisable()
    {
        elements.StanceChanged -= OnChanged;
        elements.UnlocksChanged -= Redraw;
    }

    void Start() => Redraw();

    private void OnChanged(ElementDefinition _) => Redraw();

    private void Redraw()
    {
        var stances = elements.Stances;
        for (int i = 0; i < icons.Length && i < stances.Count; i++)
        {
            bool unlocked = elements.IsUnlocked(i);
            bool active = elements.Current == stances[i];
            Color c = stances[i].color;
            c.a = active ? 1f : inactiveAlpha;
            icons[i].color = unlocked ? c : locked;
            labels[i].text = unlocked ? (i + 1).ToString() : "-";
            labels[i].alpha = unlocked ? (active ? 1f : 0.5f) : 0.3f;
            icons[i].rectTransform.localScale = Vector3.one * (active ? activeScale : 1f);
        }
        if (activeName != null)
        {
            var cur = elements.Current;
            activeName.text = cur != null ? cur.displayName.ToUpperInvariant() : "";
            activeName.color = cur != null ? cur.color : Color.white;
        }
    }
}
