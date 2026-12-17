using System;

// Dash charges: pure logic, no Unity objects, so it can be unit-tested.
// Charges refill one at a time; each one takes RechargeTime seconds.
public class DashCharges
{
    private float progress;   // seconds spent refilling the next charge

    public int Max { get; private set; }
    public int Current { get; private set; }
    public float RechargeTime { get; set; }

    // 0..1 progress of the charge being refilled (1 when full)
    public float Progress01 => Current >= Max || RechargeTime <= 0f
        ? 1f : progress / RechargeTime;

    public event Action Changed;

    public DashCharges(int max, float rechargeTime)
    {
        Max = Math.Max(1, max);
        Current = Max;
        RechargeTime = rechargeTime;
    }

    public bool TryConsume()
    {
        if (Current <= 0) return false;
        Current--;
        Changed?.Invoke();
        return true;
    }

    public void Tick(float deltaTime)
    {
        if (Current >= Max) { progress = 0f; return; }
        progress += deltaTime;
        bool gained = false;
        while (Current < Max && progress >= RechargeTime)
        {
            progress -= RechargeTime;
            Current++;
            gained = true;
        }
        if (Current >= Max) progress = 0f;
        if (gained) Changed?.Invoke();
    }

    // Upgrades (Chrono Rift "Third Charge") raise the maximum and grant the new charge
    public void SetMax(int max)
    {
        max = Math.Max(1, max);
        if (max > Max) Current += max - Max;
        Max = max;
        Current = Math.Min(Current, Max);
        Changed?.Invoke();
    }

    public void Refill()
    {
        Current = Max;
        progress = 0f;
        Changed?.Invoke();
    }
}
