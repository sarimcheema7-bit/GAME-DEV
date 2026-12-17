using System;
using UnityEngine;

// Chrono Meter: 0..Max, filled by combat, spent by Rewind. Pure logic.
public class ChronoMeter
{
    public float Value { get; private set; }
    public float Max { get; }
    public float Fraction => Value / Max;

    public event Action Changed;

    public ChronoMeter(float max = 100f) => Max = max;

    public void Add(float amount)
    {
        if (amount <= 0f) return;
        float before = Value;
        Value = Math.Min(Max, Value + amount);
        if (Value != before) Changed?.Invoke();
    }

    public bool TrySpend(float cost)
    {
        if (Value < cost) return false;
        Value -= cost;
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        Value = 0f;
        Changed?.Invoke();
    }
}

// The player at one moment, for Rewind
public struct RewindSnapshot
{
    public Vector3 position;
    public Quaternion rotation;
    public float health;
    public int stateHash;
    public float normalizedTime;
}

// Fixed-size ring buffer of snapshots: the newest overwrites the oldest
public class RewindBuffer
{
    private readonly RewindSnapshot[] items;
    private int head;   // next write index

    public int Count { get; private set; }
    public int Capacity => items.Length;

    public RewindBuffer(int capacity) => items = new RewindSnapshot[Math.Max(1, capacity)];

    // 20 Hz for 3 s = 60 snapshots
    public static RewindBuffer ForSeconds(float seconds, float rate) =>
        new((int)Math.Round(seconds * rate));

    public void Push(RewindSnapshot s)
    {
        items[head] = s;
        head = (head + 1) % items.Length;
        if (Count < items.Length) Count++;
    }

    // 0 = newest, Count-1 = oldest
    public RewindSnapshot FromNewest(int index)
    {
        if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
        int i = (head - 1 - index + items.Length * 2) % items.Length;
        return items[i];
    }

    public RewindSnapshot Oldest => FromNewest(Count - 1);

    // t = 0 newest .. 1 oldest, interpolated between neighbouring snapshots
    public RewindSnapshot Sample(float t)
    {
        if (Count == 0) throw new InvalidOperationException("empty buffer");
        float f = Math.Clamp(t, 0f, 1f) * (Count - 1);
        int a = (int)Math.Floor(f);
        int b = Math.Min(a + 1, Count - 1);
        float k = f - a;
        RewindSnapshot sa = FromNewest(a), sb = FromNewest(b);
        return new RewindSnapshot
        {
            position = Vector3.Lerp(sa.position, sb.position, k),
            rotation = Quaternion.Slerp(sa.rotation, sb.rotation, k),
            health = sa.health + (sb.health - sa.health) * k,
            stateHash = k < 0.5f ? sa.stateHash : sb.stateHash,
            normalizedTime = k < 0.5f ? sa.normalizedTime : sb.normalizedTime,
        };
    }

    public void Clear()
    {
        Count = 0;
        head = 0;
    }
}
