using UnityEngine;

// Energy blade: the sword glows (emission pulses softly) and the swing
// trail takes the blade colour. Elemental stances recolour it via SetColor.
public class EnergyBlade : MonoBehaviour
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer blade;
    [SerializeField] private TrailRenderer trail;
    [ColorUsage(false, false)]
    [SerializeField] private Color color = new(0f, 0.9f, 1f);
    [Tooltip("HDR emission intensity of the blade")]
    [SerializeField] private float intensity = 4f;
    [Tooltip("Emission pulse speed, rad/s")]
    [SerializeField] private float pulseSpeed = 3f;
    [Tooltip("Emission pulse depth, 0..1")]
    [SerializeField] private float pulseAmount = 0.25f;

    private MaterialPropertyBlock block;
    private float flash;   // extra brightness after a stance change, decays

    public Color Color => color;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        ApplyTrail();
    }

    public void SetColor(Color c, float flashBoost = 2f)
    {
        color = c;
        flash = flashBoost;
        ApplyTrail();
    }

    private void ApplyTrail()
    {
        if (trail == null) return;
        Color end = color;
        end.a = 0f;
        trail.startColor = color;
        trail.endColor = end;
    }

    void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 4f);
        float k = 1f - pulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
        blade.GetPropertyBlock(block);
        block.SetColor(BaseColorId, color);
        block.SetColor(EmissionId, color * (intensity * k + flash * intensity));
        blade.SetPropertyBlock(block);
    }
}
