using UnityEngine;

// Frost Vault jump pad: launches Kael (CharacterController) and pushes any
// rigidbody on it with AddForce. The pad glows brighter for a moment.
[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    [Tooltip("Kael's launch speed, m/s")]
    [SerializeField] private float launchSpeed = 13f;
    [Tooltip("Forward push while airborne, m/s")]
    [SerializeField] private float forwardSpeed = 4f;
    [Tooltip("Impulse for rigidbodies (debris, bones)")]
    [SerializeField] private float rigidbodyForce = 9f;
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

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null && !other.attachedRigidbody.isKinematic)
        {
            other.attachedRigidbody.AddForce(Vector3.up * rigidbodyForce, ForceMode.VelocityChange);
            Pulse();
        }
        else if (other.CompareTag("Player") && other.TryGetComponent(out PlayerMotor motor))
        {
            motor.Launch(launchSpeed, transform.forward * forwardSpeed);
            SoundPlayer.Instance.Play(launchSound, transform.position);
            Pulse();
        }
    }

    private void Pulse() => flash = 1f;

    void Update()
    {
        if (glow == null || flash <= 0f) return;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2f);
        block.SetColor(EmissionId, baseEmission * (1f + 3f * flash));
        glow.SetPropertyBlock(block);
    }
}
