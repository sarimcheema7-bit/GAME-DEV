using UnityEngine;

// Waits, then shrinks and removes a debris chunk
public class ShrinkAway : MonoBehaviour
{
    private float life, age;
    private Vector3 start;

    public void Begin(float seconds)
    {
        life = seconds;
        start = transform.localScale;
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.InverseLerp(life * 0.6f, life, age);
        transform.localScale = start * (1f - k);
        if (age >= life) Destroy(gameObject);
    }
}
