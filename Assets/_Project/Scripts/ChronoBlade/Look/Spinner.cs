using UnityEngine;

// Constant rotation for decorative neon pieces (menu rings, holograms)
public class Spinner : MonoBehaviour
{
    [Tooltip("Degrees per second around each local axis")]
    [SerializeField] private Vector3 speed = new(0f, 30f, 0f);

    void Update() => transform.Rotate(speed * Time.unscaledDeltaTime, Space.Self);
}
