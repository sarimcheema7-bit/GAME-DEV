using System.Collections.Generic;
using TMPro;
using UnityEngine;

// World-space damage numbers, pooled. Coloured by element, bigger for
// weak hits, with a "WEAK!" / "RESIST" tag. Listens to every Health.
public class DamageNumbers : MonoBehaviour
{
    private class Number
    {
        public TextMeshPro text;
        public Vector3 start, drift;
        public float age, scale;
    }

    [SerializeField] private TMP_FontAsset font;
    [Tooltip("Overlay material so numbers draw over the level")]
    [SerializeField] private Material fontMaterial;
    [Tooltip("Fire, Ice, Lightning definitions (number colours)")]
    [SerializeField] private ElementDefinition[] elements;
    [SerializeField] private int poolSize = 32;
    [Tooltip("Base font size in world units")]
    [SerializeField] private float size = 4f;
    [Tooltip("Size multiplier for weak hits")]
    [SerializeField] private float weakScale = 1.5f;
    [Tooltip("Lifetime, s")]
    [SerializeField] private float lifetime = 0.9f;
    [Tooltip("Rise over the lifetime, m")]
    [SerializeField] private float rise = 1.2f;
    [SerializeField] private Color neutral = Color.white;
    [SerializeField] private Color weakTag = new(1f, 0.95f, 0.3f);
    [SerializeField] private Color resistTag = new(0.6f, 0.6f, 0.7f);

    private readonly List<Number> pool = new();
    private readonly List<Number> alive = new();
    private Camera cam;
    private int next;

    void Awake()
    {
        cam = Camera.main;
        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform);
            var t = go.AddComponent<TextMeshPro>();
            t.font = font;
            if (fontMaterial != null) t.fontSharedMaterial = fontMaterial;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = 0.2f;
            go.SetActive(false);
            pool.Add(new Number { text = t });
        }
    }

    void OnEnable() => Health.AnyDamaged += OnDamaged;
    void OnDisable() => Health.AnyDamaged -= OnDamaged;

    private void OnDamaged(Health h, float amount, Vector3 point)
    {
        if (amount <= 0.05f || h.CompareTag("Player")) return;

        Element element = Element.None;
        int affinity = 0;
        if (h.TryGetComponent(out StatusEffects s))
        {
            element = s.LastHit.element;
            affinity = h.LastDamageWasTick ? 0 : s.LastHit.affinity;
        }

        Color c = neutral;
        foreach (var e in elements)
            if (e != null && e.element == element) c = e.color;

        string value = Mathf.RoundToInt(amount).ToString();
        string tag = affinity > 0 ? $"\n<size=55%><color=#{ColorUtility.ToHtmlStringRGB(weakTag)}>WEAK!</color>"
                   : affinity < 0 ? $"\n<size=55%><color=#{ColorUtility.ToHtmlStringRGB(resistTag)}>RESIST</color>"
                   : "";
        float scale = affinity > 0 ? weakScale : h.LastDamageWasTick ? 0.7f : 1f;
        Show(value + tag, c, point, scale);
    }

    private void Show(string text, Color color, Vector3 point, float scale)
    {
        Number n = pool[next];
        next = (next + 1) % pool.Count;
        alive.Remove(n);
        n.text.text = text;
        n.text.color = color;
        n.text.fontSize = size * scale;
        n.scale = scale;
        n.start = point + Vector3.up * 0.4f;
        n.drift = new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
        n.age = 0f;
        n.text.gameObject.SetActive(true);
        alive.Add(n);
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Number n = alive[i];
            n.age += Time.unscaledDeltaTime;   // keeps moving through hitstop
            float t = n.age / lifetime;
            if (t >= 1f)
            {
                n.text.gameObject.SetActive(false);
                alive.RemoveAt(i);
                continue;
            }
            float ease = 1f - (1f - t) * (1f - t);
            n.text.transform.position = n.start + (Vector3.up * rise + n.drift) * ease;
            n.text.transform.rotation = cam.transform.rotation;   // billboard
            // pop: overshoot then settle, fade in the last third
            float pop = t < 0.15f ? Mathf.Lerp(1.6f, 1f, t / 0.15f) : 1f;
            n.text.transform.localScale = Vector3.one * pop;
            n.text.alpha = t > 0.66f ? 1f - (t - 0.66f) / 0.34f : 1f;
        }
    }
}
