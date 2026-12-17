using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float max = 100f;
    [SerializeField] private float hitInvulnerability = 0.4f;

    public float Current { get; private set; }
    public float Max => max;
    public bool IsAlive => Current > 0f;
    public bool Invulnerable { get; set; }
    public float DamageScale { get; set; } = 1f;   // броня, окна уязвимости
    public bool LastDamageWasTick { get; private set; }   // урон от горения и т. п.

    public event Action<float, float> Changed;
    public event Action<float, Vector3> Damaged;   // урон, точка удара
    public event Action Died;
    public event Action<Vector3> Blocked;          // удар пришёлся в неуязвимость (рывок)

    // Any Health took damage: damage numbers, meters, lifesteal
    public static event Action<Health, float, Vector3> AnyDamaged;

    private float invulnerableUntil;

    void Awake() => Current = max;

    public void TakeDamage(float amount, Vector3 hitPoint)
    {
        if (!IsAlive) return;
        if (Invulnerable) { Blocked?.Invoke(hitPoint); return; }
        if (Time.time < invulnerableUntil) return;
        invulnerableUntil = Time.time + hitInvulnerability;
        Apply(amount, hitPoint, false);
    }

    // Damage over time: ignores (and does not start) the hit-invulnerability
    // window, so ticks never block real hits
    public void TakeTickDamage(float amount, Vector3 hitPoint)
    {
        if (!IsAlive || Invulnerable) return;
        Apply(amount, hitPoint, true);
    }

    private void Apply(float amount, Vector3 hitPoint, bool tick)
    {
        amount *= DamageScale;
        Current = Mathf.Max(0f, Current - amount);
        LastDamageWasTick = tick;
        Damaged?.Invoke(amount, hitPoint);
        AnyDamaged?.Invoke(this, amount, hitPoint);
        Changed?.Invoke(Current, max);
        if (!IsAlive) Died?.Invoke();
    }

    public void Heal(float amount)
    {
        if (!IsAlive) return;
        Current = Mathf.Min(max, Current + amount);
        Changed?.Invoke(Current, max);
    }

    // Rewind restores an earlier health value
    public void SetCurrent(float value)
    {
        if (!IsAlive) return;
        Current = Mathf.Clamp(value, 1f, max);
        Changed?.Invoke(Current, max);
    }

    public void ResetFull()
    {
        Current = max;
        Changed?.Invoke(Current, max);
    }

    // Upgrades and difficulty: change the maximum, keeping the same fraction
    // unless healDelta says otherwise
    public void SetMax(float value, float healDelta = 0f)
    {
        max = Mathf.Max(1f, value);
        Current = Mathf.Clamp(Current + healDelta, IsAlive ? 1f : 0f, max);
        Changed?.Invoke(Current, max);
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => AnyDamaged = null;
}
