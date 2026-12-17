using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Dash feedback: fading cyan "ghost" copies of the knight along the dash
// path plus a whoosh. Ghosts are pooled: their meshes are baked once per spawn.
public class DashFeedback : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private PlayerMotor motor;
    [Tooltip("Knight renderers copied into each ghost")]
    [SerializeField] private Renderer[] sources;
    [Tooltip("Additive unlit material for the ghosts")]
    [SerializeField] private Material ghostMaterial;
    [ColorUsage(true, true)]
    [SerializeField] private Color ghostColor = new(0f, 1.2f, 1.6f, 0.55f);
    [Tooltip("Ghosts spawned per dash")]
    [SerializeField] private int ghostsPerDash = 4;
    [Tooltip("Ghost pool size: enough for two quick dashes")]
    [SerializeField] private int poolSize = 8;
    [Tooltip("Time between ghost spawns, s")]
    [SerializeField] private float spawnInterval = 0.04f;
    [Tooltip("Ghost fade-out time, s")]
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private SoundData whoosh;

    private class Ghost
    {
        public GameObject root;
        public MeshFilter[] filters;
        public MeshRenderer[] renderers;
        public Mesh[] baked;
        public float age;
    }

    private readonly List<Ghost> pool = new();
    private readonly List<Ghost> alive = new();
    private MaterialPropertyBlock block;
    private Transform poolRoot;
    private int next;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        poolRoot = new GameObject("DashGhosts").transform;   // not parented: ghosts stay in place
        for (int i = 0; i < poolSize; i++) pool.Add(CreateGhost(i));
    }

    void OnEnable() => motor.Dodged += OnDodged;
    void OnDisable() => motor.Dodged -= OnDodged;

    void OnDestroy()
    {
        if (poolRoot != null) Destroy(poolRoot.gameObject);
        foreach (var g in pool)
            foreach (var m in g.baked) if (m != null) Destroy(m);
    }

    private Ghost CreateGhost(int index)
    {
        var g = new Ghost
        {
            root = new GameObject($"Ghost_{index}"),
            filters = new MeshFilter[sources.Length],
            renderers = new MeshRenderer[sources.Length],
            baked = new Mesh[sources.Length],
        };
        g.root.transform.SetParent(poolRoot);
        for (int i = 0; i < sources.Length; i++)
        {
            var part = new GameObject(sources[i].name);
            part.transform.SetParent(g.root.transform);
            g.filters[i] = part.AddComponent<MeshFilter>();
            g.renderers[i] = part.AddComponent<MeshRenderer>();
            g.renderers[i].sharedMaterial = ghostMaterial;
            g.renderers[i].shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            g.renderers[i].receiveShadows = false;
            if (sources[i] is SkinnedMeshRenderer)
                g.baked[i] = new Mesh { name = "GhostBake" };
        }
        g.root.SetActive(false);
        return g;
    }

    private void OnDodged()
    {
        SoundPlayer.Instance.Play(whoosh, transform.position);
        StartCoroutine(SpawnGhosts());
    }

    private IEnumerator SpawnGhosts()
    {
        for (int i = 0; i < ghostsPerDash; i++)
        {
            SpawnGhost();
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    public void SpawnGhost()
    {
        Ghost g = pool[next];
        next = (next + 1) % pool.Count;
        alive.Remove(g);

        for (int i = 0; i < sources.Length; i++)
        {
            Renderer src = sources[i];
            Transform part = g.filters[i].transform;
            bool visible = src != null && src.enabled
                           && src.gameObject.activeInHierarchy;
            part.gameObject.SetActive(visible);
            if (!visible) continue;

            if (src is SkinnedMeshRenderer skinned)
            {
                skinned.BakeMesh(g.baked[i], true);
                g.filters[i].sharedMesh = g.baked[i];
                part.SetPositionAndRotation(src.transform.position,
                                            src.transform.rotation);
                part.localScale = Vector3.one;
            }
            else
            {
                g.filters[i].sharedMesh =
                    src.GetComponent<MeshFilter>().sharedMesh;
                part.SetPositionAndRotation(src.transform.position,
                                            src.transform.rotation);
                part.localScale = src.transform.lossyScale;
            }
        }
        g.age = 0f;
        g.root.SetActive(true);
        SetAlpha(g, 1f);
        alive.Add(g);
    }

    void Update()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Ghost g = alive[i];
            g.age += Time.deltaTime;
            float k = 1f - g.age / fadeTime;
            if (k <= 0f)
            {
                g.root.SetActive(false);
                alive.RemoveAt(i);
                continue;
            }
            SetAlpha(g, k);
        }
    }

    private void SetAlpha(Ghost g, float k)
    {
        Color c = ghostColor;
        c.a *= k;
        block.SetColor(BaseColorId, c);
        foreach (var r in g.renderers) r.SetPropertyBlock(block);
    }
}
