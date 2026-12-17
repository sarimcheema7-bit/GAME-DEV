using UnityEngine;

// The Hollow King's core: a dim ember normally, a bright pulsing beacon
// during the vulnerability window, so players know when to strike.
public class BossCorePulse : MonoBehaviour
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private BossController boss;
    [SerializeField] private Health health;
    [SerializeField] private Renderer core;
    [SerializeField] private Light coreLight;
    [ColorUsage(false, false)]
    [SerializeField] private Color color = new(1f, 0.17f, 0.84f);
    [Tooltip("Emission when armoured")]
    [SerializeField] private float idleIntensity = 1.5f;
    [Tooltip("Peak emission during the vulnerability window")]
    [SerializeField] private float openIntensity = 10f;
    [Tooltip("Pulse speed in the window, rad/s")]
    [SerializeField] private float pulseSpeed = 12f;

    private MaterialPropertyBlock block;

    void Awake() => block = new MaterialPropertyBlock();

    public void SetColor(Color c) => color = c;

    void LateUpdate()
    {
        float intensity = idleIntensity;
        if (!health.IsAlive) intensity = 0f;
        else if (boss.IsVulnerable)
            intensity = Mathf.Lerp(idleIntensity, openIntensity,
                0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));

        core.GetPropertyBlock(block);
        block.SetColor(EmissionId, color * intensity);
        core.SetPropertyBlock(block);
        if (coreLight != null)
        {
            coreLight.color = color;
            coreLight.intensity = intensity * 0.4f;
        }
    }
}
