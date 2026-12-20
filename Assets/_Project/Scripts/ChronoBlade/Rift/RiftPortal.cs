using UnityEngine;

// An enemy spawn portal: a neon ring that spins slowly and flares when
// something comes through
public class RiftPortal : MonoBehaviour
{
    [SerializeField] private Transform ring;
    [SerializeField] private Light glow;
    [SerializeField] private GameObject spawnVfx;
    [SerializeField] private SoundData spawnSound;
    [SerializeField] private Color color = new(1f, 0.17f, 0.84f);
    [Tooltip("Ring spin, deg/s")]
    [SerializeField] private float spin = 40f;
    [SerializeField] private float idleIntensity = 2f;
    [SerializeField] private float flareIntensity = 14f;

    private float flare;

    public Vector3 SpawnPoint => transform.position;

    public void Flare()
    {
        flare = 1f;
        VfxPool.Spawn(spawnVfx, transform.position + Vector3.up * 0.1f, Quaternion.identity, 1.2f, color);
        SoundPlayer.Instance.Play(spawnSound, transform.position);
    }

    void Update()
    {
        flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 1.5f);
        if (ring != null)
        {
            ring.Rotate(0f, spin * (1f + flare * 6f) * Time.deltaTime, 0f, Space.Self);
            ring.localScale = Vector3.one * (1f + 0.15f * flare);
        }
        if (glow != null)
            glow.intensity = idleIntensity + (flareIntensity - idleIntensity) * flare * flare
                           + 0.4f * Mathf.Sin(Time.time * 3f + transform.position.x);
    }
}
