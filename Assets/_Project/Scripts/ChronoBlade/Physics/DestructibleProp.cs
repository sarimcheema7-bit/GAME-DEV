using UnityEngine;

// A neon crate or pylon that breaks into rigidbody chunks when its Health
// runs out. The chunks are on the Debris layer (they hit the floor and each
// other, never Kael or enemies), then shrink away.
[RequireComponent(typeof(Health))]
public class DestructibleProp : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private GameObject visual;
    [SerializeField] private Material chunkMaterial;
    [SerializeField] private Vector3 size = new(1.5f, 1.5f, 1.5f);
    [Tooltip("Chunks per side (3 → 27 chunks)")]
    [SerializeField] private int split = 3;
    [SerializeField] private float explosionForce = 6f;
    [SerializeField] private float chunkLife = 3.5f;
    [SerializeField] private SoundData breakSound;
    [SerializeField] private GameObject breakVfx;
    [SerializeField] private Color vfxColor = new(1f, 0.17f, 0.84f);

    void OnEnable() => health.Died += Break;
    void OnDisable() => health.Died -= Break;

    private void Break()
    {
        int debris = LayerMask.NameToLayer("Debris");
        Vector3 cell = new(size.x / split, size.y / split, size.z / split);
        Vector3 origin = transform.position + Vector3.up * (size.y * 0.5f);
        for (int x = 0; x < split; x++)
            for (int y = 0; y < split; y++)
                for (int z = 0; z < split; z++)
                {
                    var chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    chunk.name = "Debris";
                    if (debris >= 0) chunk.layer = debris;
                    chunk.transform.position = origin + transform.rotation * Vector3.Scale(
                        new Vector3(x + 0.5f - split * 0.5f, y + 0.5f - split * 0.5f, z + 0.5f - split * 0.5f), cell);
                    chunk.transform.rotation = transform.rotation;
                    chunk.transform.localScale = cell * 0.92f;
                    if (chunkMaterial != null) chunk.GetComponent<Renderer>().sharedMaterial = chunkMaterial;
                    var rb = chunk.AddComponent<Rigidbody>();
                    rb.mass = 0.3f;
                    rb.AddExplosionForce(explosionForce, origin - Vector3.up * 0.4f, size.magnitude, 0.6f, ForceMode.VelocityChange);
                    chunk.AddComponent<ShrinkAway>().Begin(chunkLife);
                }
        if (visual != null) visual.SetActive(false);
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
        SoundPlayer.Instance.Play(breakSound, origin);
        VfxPool.Spawn(breakVfx, origin, Quaternion.identity, 1.5f, vfxColor);
        Destroy(gameObject, chunkLife + 0.5f);
    }
}
