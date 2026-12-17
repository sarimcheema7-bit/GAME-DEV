using System.Collections.Generic;
using UnityEngine;

// Pooled jagged line-renderer bolts for chain lightning. The bolt
// re-jitters every frame while it fades, so it crackles.
public class LightningBolt : MonoBehaviour
{
    private static readonly List<LightningBolt> pool = new();
    private static Material sharedMaterial;

    [Tooltip("Points along the bolt")]
    [SerializeField] private int segments = 10;
    [Tooltip("Sideways jitter, m")]
    [SerializeField] private float jitter = 0.3f;
    [Tooltip("Lifetime, s")]
    [SerializeField] private float lifetime = 0.2f;
    [SerializeField] private float width = 0.08f;

    private LineRenderer line;
    private Vector3 from, to;
    private Color color;
    private float age;

    public static void Configure(Material material) => sharedMaterial = material;

    public static void Spawn(Vector3 from, Vector3 to, Color color)
    {
        LightningBolt bolt = null;
        foreach (var b in pool)
            if (b != null && !b.gameObject.activeSelf) { bolt = b; break; }
        if (bolt == null)
        {
            bolt = new GameObject("LightningBolt").AddComponent<LightningBolt>();
            pool.Add(bolt);
        }
        bolt.Fire(from, to, color);
    }

    void Awake()
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.positionCount = segments;
        line.sharedMaterial = sharedMaterial;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    private void Fire(Vector3 a, Vector3 b, Color c)
    {
        from = a;
        to = b;
        color = c;
        age = 0f;
        gameObject.SetActive(true);
        Rebuild(1f);
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        float k = 1f - age / lifetime;
        if (k <= 0f) { gameObject.SetActive(false); return; }
        Rebuild(k);
    }

    private void Rebuild(float k)
    {
        Vector3 dir = to - from;
        Vector3 side = Vector3.Cross(dir.normalized, Vector3.up);
        for (int i = 0; i < segments; i++)
        {
            float t = i / (segments - 1f);
            Vector3 p = from + dir * t;
            if (i > 0 && i < segments - 1)
                p += side * Random.Range(-jitter, jitter)
                   + Vector3.up * Random.Range(-jitter, jitter);
            line.SetPosition(i, p);
        }
        Color c = color;
        c.a = k;
        line.startColor = line.endColor = c;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPool() => pool.Clear();
}
