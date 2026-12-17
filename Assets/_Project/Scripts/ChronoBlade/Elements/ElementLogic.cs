using System.Collections.Generic;

// Pure elemental rules, kept free of Unity objects so they are unit-tested

public static class ElementMath
{
    // +1 weak, 0 neutral, -1 resist
    public static int Affinity(Element attack, Element weakness, Element resistance)
    {
        if (attack == Element.None) return 0;
        if (attack == weakness) return 1;
        if (attack == resistance) return -1;
        return 0;
    }

    public static float Multiplier(int affinity, float weak = 1.5f, float resist = 0.5f) =>
        affinity > 0 ? weak : affinity < 0 ? resist : 1f;
}

// Burn: a single damage-over-time effect that refreshes, never stacks
// Counted in ticks, so a full burn deals exactly dps x duration.
public class BurnStatus
{
    private float tickTimer;
    private int ticksLeft;

    public float Dps { get; private set; }
    public float TickInterval { get; }
    public bool Active => ticksLeft > 0;
    public float Remaining => Active ? (ticksLeft - 1) * TickInterval + tickTimer : 0f;

    public BurnStatus(float tickInterval = 0.5f) => TickInterval = tickInterval;

    public void Apply(float dps, float duration)
    {
        if (!Active) tickTimer = TickInterval;   // first tick after one interval
        Dps = dps;
        ticksLeft = (int)System.Math.Round(duration / TickInterval);
    }

    public void Clear() => ticksLeft = 0;

    // Returns the damage to deal this frame (0 between ticks)
    public float Tick(float deltaTime)
    {
        if (!Active) return 0f;
        tickTimer -= deltaTime;
        float damage = 0f;
        while (tickTimer <= 1e-5f && ticksLeft > 0)
        {
            damage += Dps * TickInterval;
            ticksLeft--;
            tickTimer += TickInterval;
        }
        return damage;
    }
}

// Ice: N hits inside a time window freeze the target
public class FreezeBuildup
{
    private readonly List<float> hitTimes = new();

    public int Count => hitTimes.Count;

    // Returns true when this hit triggers the freeze (and resets the buildup)
    public bool AddHit(float time, int hitsNeeded, float window)
    {
        hitTimes.RemoveAll(t => time - t > window);
        hitTimes.Add(time);
        if (hitTimes.Count < hitsNeeded) return false;
        hitTimes.Clear();
        return true;
    }

    public void Clear() => hitTimes.Clear();
}
