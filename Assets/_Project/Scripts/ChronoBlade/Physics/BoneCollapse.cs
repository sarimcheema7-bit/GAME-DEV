using System.Collections;
using UnityEngine;

// A dying skeleton collapses into rigidbody bone pieces, which then
// dissolve (the Dissolve Shader Graph). Pieces come from a shared pool.
public class BoneCollapse : MonoBehaviour, IPoolable
{
    private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");

    [SerializeField] private Health health;
    [Tooltip("Body renderers hidden when it falls apart")]
    [SerializeField] private Renderer[] body;
    [SerializeField] private Material boneMaterial;
    [Tooltip("Wait after death before collapsing (the death clip starts), s")]
    [SerializeField] private float delay = 0.45f;
    [SerializeField] private float settleTime = 1.6f;
    [SerializeField] private float dissolveTime = 1.2f;
    [SerializeField] private Color edgeColor = new(0f, 0.9f, 1f);

    // skull, ribcage, pelvis, two arms, two legs, spine
    private static readonly (Vector3 pos, Vector3 size)[] Pieces =
    {
        (new(0f, 1.75f, 0f), new(0.32f, 0.32f, 0.32f)),
        (new(0f, 1.3f, 0f), new(0.5f, 0.42f, 0.3f)),
        (new(0f, 0.9f, 0f), new(0.42f, 0.18f, 0.26f)),
        (new(-0.38f, 1.25f, 0f), new(0.1f, 0.55f, 0.1f)),
        (new(0.38f, 1.25f, 0f), new(0.1f, 0.55f, 0.1f)),
        (new(-0.14f, 0.45f, 0f), new(0.11f, 0.7f, 0.11f)),
        (new(0.14f, 0.45f, 0f), new(0.11f, 0.7f, 0.11f)),
        (new(0f, 1.1f, -0.05f), new(0.08f, 0.5f, 0.08f)),
    };

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    private void OnDied() => StartCoroutine(Collapse());

    public void OnSpawn()
    {
        foreach (var r in body) if (r != null) r.enabled = true;
    }

    private IEnumerator Collapse()
    {
        yield return new WaitForSeconds(delay);
        foreach (var r in body) if (r != null) r.enabled = false;

        var pieces = new Rigidbody[Pieces.Length];
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < Pieces.Length; i++)
        {
            var (pos, size) = Pieces[i];
            var rb = BonePool.Get(boneMaterial);
            rb.transform.SetPositionAndRotation(transform.TransformPoint(pos), transform.rotation);
            rb.transform.localScale = size;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Random.insideUnitSphere * 6f;
            rb.AddForce((Random.insideUnitSphere + Vector3.up * 0.3f) * 1.8f, ForceMode.VelocityChange);
            block.SetFloat(DissolveId, 0f);
            block.SetColor(EdgeColorId, edgeColor);
            rb.GetComponent<Renderer>().SetPropertyBlock(block);
            pieces[i] = rb;
        }

        yield return new WaitForSeconds(settleTime);
        for (float t = 0f; t < dissolveTime; t += Time.deltaTime)
        {
            block.SetFloat(DissolveId, t / dissolveTime);
            foreach (var p in pieces) p.GetComponent<Renderer>().SetPropertyBlock(block);
            yield return null;
        }
        foreach (var p in pieces) BonePool.Release(p);
    }
}

// Pool of bone pieces (cube rigidbodies on the Debris layer)
public static class BonePool
{
    private static readonly System.Collections.Generic.Stack<Rigidbody> free = new();
    private static Transform root;

    public static Rigidbody Get(Material material)
    {
        while (free.Count > 0)
        {
            var rb = free.Pop();
            if (rb == null) continue;   // its scene unloaded
            rb.gameObject.SetActive(true);
            rb.GetComponent<Renderer>().sharedMaterial = material;
            return rb;
        }
        if (root == null) root = new GameObject("BonePool").transform;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Bone";
        go.transform.SetParent(root, false);
        int debris = LayerMask.NameToLayer("Debris");
        if (debris >= 0) go.layer = debris;
        go.GetComponent<Renderer>().sharedMaterial = material;
        var body = go.AddComponent<Rigidbody>();
        body.mass = 0.2f;
        return body;
    }

    public static void Release(Rigidbody rb)
    {
        if (rb == null) return;
        rb.gameObject.SetActive(false);
        free.Push(rb);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        free.Clear();
        root = null;
    }
}
