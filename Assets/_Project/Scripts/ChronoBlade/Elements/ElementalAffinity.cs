using UnityEngine;

// What an enemy is weak to and resists. A small spinning neon diamond in
// the weakness colour floats above its head.
public class ElementalAffinity : MonoBehaviour
{
    [SerializeField] private Element weakness;
    [SerializeField] private Element resistance;
    [SerializeField] private Health health;
    [Tooltip("Fire, Ice, Lightning definitions (for icon materials)")]
    [SerializeField] private ElementDefinition[] definitions;
    [SerializeField] private Renderer icon;
    [Tooltip("Icon spin, deg/s")]
    [SerializeField] private float spin = 120f;
    [Tooltip("Icon bob height, m")]
    [SerializeField] private float bob = 0.08f;

    private Vector3 iconStart;

    public Element Weakness => weakness;
    public Element Resistance => resistance;

    void Awake()
    {
        if (icon != null) iconStart = icon.transform.localPosition;
        RefreshIcon();
    }

    public int Compare(Element attack) =>
        ElementMath.Affinity(attack, weakness, resistance);

    public void Set(Element weak, Element resist)
    {
        weakness = weak;
        resistance = resist;
        RefreshIcon();
    }

    public ElementDefinition Definition(Element e)
    {
        foreach (var d in definitions)
            if (d != null && d.element == e) return d;
        return null;
    }

    private void RefreshIcon()
    {
        if (icon == null) return;
        var def = Definition(weakness);
        icon.gameObject.SetActive(def != null);
        if (def != null) icon.sharedMaterial = def.neonMaterial;
    }

    void Update()
    {
        if (icon == null || !icon.gameObject.activeSelf) return;
        if (health != null && !health.IsAlive) { icon.gameObject.SetActive(false); return; }
        Transform t = icon.transform;
        t.localPosition = iconStart + Vector3.up * (Mathf.Sin(Time.time * 3f) * bob);
        t.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
    }
}
