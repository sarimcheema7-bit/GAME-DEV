using UnityEngine;

// Main menu backdrop: the camera circles the Chrono Rift arena slowly,
// bobbing a little, always looking at its centre
public class MenuOrbitCamera : MonoBehaviour
{
    [SerializeField] private Vector3 target = new(0f, 1.5f, 0f);
    [SerializeField] private float radius = 26f;
    [SerializeField] private float height = 11f;
    [Tooltip("Orbit speed, deg/s")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float bob = 1.2f;

    private float angle = 200f;

    void LateUpdate()
    {
        angle += speed * Time.unscaledDeltaTime;
        float a = angle * Mathf.Deg2Rad;
        float y = height + Mathf.Sin(Time.unscaledTime * 0.3f) * bob;
        transform.position = target + new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius);
        transform.LookAt(target);
    }
}
