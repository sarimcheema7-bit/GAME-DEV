using UnityEngine;

// Raises a channel (EnemyKilled) when this Health dies, with this object as payload
public class RaiseOnDeath : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private GameEvent channel;

    void OnEnable() => health.Died += OnDied;
    void OnDisable() => health.Died -= OnDied;

    private void OnDied()
    {
        if (channel != null) channel.Raise(gameObject);
    }
}
