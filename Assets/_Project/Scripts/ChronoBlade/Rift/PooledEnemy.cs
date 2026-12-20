using UnityEngine;

// Marks a pooled enemy: where it goes back to and its unscaled max health
public class PooledEnemy : MonoBehaviour
{
    public EnemyPool Pool { get; private set; }
    public GameObject Prefab { get; private set; }
    public float BaseMaxHealth { get; private set; }

    public void Init(EnemyPool pool, GameObject prefab)
    {
        Pool = pool;
        Prefab = prefab;
        var h = GetComponent<Health>();
        BaseMaxHealth = h != null ? h.Max : 0f;
    }

    public void Release() => Pool.Release(this);
}
