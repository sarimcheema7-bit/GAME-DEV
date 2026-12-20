using UnityEngine;

// Frost Vault jump pad. The launch itself is the prefab's Script Graph
// (VS_JumpPad): On Trigger Enter -> Kael? PlayerMotor.Launch : rigidbody?
// AddForce, with the speeds as Object variables. This component is only the
// feedback: a sound and a brief brighter glow.
[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    [SerializeField] private Renderer glow;
    [SerializeField] private SoundData launchSound;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock block;
    private Color baseEmission;
    private float flash;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (glow != null) baseEmission = glow.sharedMaterial.GetColor(EmissionId);
    }

    public void LaunchFeedback()
    {
        SoundPlayer.Instance.Play(launchSound, transform.position);
        Pulse();
    }

    public void Pulse() => flash = 1f;

    void Update()
    {
        if (glow == null || flash <= 0f) return;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2f);
        block.SetColor(EmissionId, baseEmission * (1f + 3f * flash));
        glow.SetPropertyBlock(block);
    }
}
