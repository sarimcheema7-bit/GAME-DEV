using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Pooled one-shot effects: no Instantiate/Destroy per hit.
// Optionally tints every ParticleSystem's start colour (element sparks).
public class VfxPool : MonoBehaviour
{
    private static VfxPool instance;
    private readonly Dictionary<GameObject, Queue<GameObject>> free = new();
    private readonly Dictionary<GameObject, Color[]> originalColors = new();

    private static VfxPool Instance
    {
        get
        {
            if (instance == null)
                instance = new GameObject("VfxPool").AddComponent<VfxPool>();
            return instance;
        }
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position,
        Quaternion rotation, float lifetime, Color? tint = null)
    {
        if (prefab == null) return null;
        return Instance.SpawnInternal(prefab, position, rotation, lifetime, tint);
    }

    private GameObject SpawnInternal(GameObject prefab, Vector3 position,
        Quaternion rotation, float lifetime, Color? tint)
    {
        if (!free.TryGetValue(prefab, out var queue))
            free[prefab] = queue = new Queue<GameObject>();

        GameObject go = null;
        while (queue.Count > 0 && go == null) go = queue.Dequeue();
        if (go == null)
        {
            go = Instantiate(prefab, transform);
            go.SetActive(false);
            var systems = go.GetComponentsInChildren<ParticleSystem>(true);
            var colors = new Color[systems.Length];
            for (int i = 0; i < systems.Length; i++)
                colors[i] = systems[i].main.startColor.color;
            originalColors[go] = colors;
        }

        go.transform.SetPositionAndRotation(position, rotation);
        Tint(go, tint);
        go.SetActive(true);   // particle systems with Play On Awake restart
        StartCoroutine(Return(prefab, go, lifetime));
        return go;
    }

    private void Tint(GameObject go, Color? tint)
    {
        var systems = go.GetComponentsInChildren<ParticleSystem>(true);
        var colors = originalColors[go];
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            Color c = colors[i];
            if (tint.HasValue)
            {
                c = tint.Value;
                c.a = colors[i].a;
            }
            main.startColor = c;
        }
    }

    private IEnumerator Return(GameObject prefab, GameObject go, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);
        if (go == null) yield break;
        go.SetActive(false);
        free[prefab].Enqueue(go);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
