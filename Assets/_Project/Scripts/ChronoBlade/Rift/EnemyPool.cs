using System;
using System.Collections.Generic;
using UnityEngine;

// Object pool for spawned enemies (Chrono Rift waves). A dead enemy goes
// back to the pool instead of being destroyed; when it comes out again,
// every IPoolable on it resets its last life.
public class EnemyPool : MonoBehaviour
{
    private readonly Dictionary<GameObject, Stack<PooledEnemy>> free = new();
    private Transform holder;   // inactive: new instances wait here for their setup

    void Awake()
    {
        holder = new GameObject("PoolHolder").transform;
        holder.SetParent(transform, false);
        holder.gameObject.SetActive(false);
    }

    public int Created { get; private set; }
    public int Reused { get; private set; }

    // setup runs before the enemy wakes (new) or before it's re-enabled (reused)
    public GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent, Action<GameObject> setup)
    {
        if (free.TryGetValue(prefab, out var stack))
            while (stack.Count > 0)
            {
                var pooled = stack.Pop();
                if (pooled == null) continue;
                var go = pooled.gameObject;
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(pos, rot);
                setup?.Invoke(go);
                go.SetActive(true);
                foreach (var p in go.GetComponents<IPoolable>()) p.OnSpawn();
                Reused++;
                return go;
            }

        var fresh = Instantiate(prefab, pos, rot, holder);
        var tag = fresh.AddComponent<PooledEnemy>();
        tag.Init(this, prefab);
        setup?.Invoke(fresh);
        fresh.transform.SetParent(parent, true);
        Created++;
        return fresh;
    }

    public void Release(PooledEnemy enemy)
    {
        enemy.gameObject.SetActive(false);
        enemy.transform.SetParent(holder, false);
        if (!free.TryGetValue(enemy.Prefab, out var stack)) free[enemy.Prefab] = stack = new Stack<PooledEnemy>();
        stack.Push(enemy);
    }
}
