using NUnit.Framework;
using UnityEngine;

public class ChronoLogicTests
{
    private static RewindSnapshot At(float x) =>
        new() { position = new Vector3(x, 0f, 0f), rotation = Quaternion.identity, health = x };

    [Test]
    public void Meter_ClampsAndSpends()
    {
        var meter = new ChronoMeter(100f);
        meter.Add(35f);
        meter.Add(35f);
        meter.Add(35f);

        Assert.AreEqual(100f, meter.Value);
        Assert.IsTrue(meter.TrySpend(50f));
        Assert.AreEqual(50f, meter.Value);
        Assert.IsTrue(meter.TrySpend(50f));
        Assert.IsFalse(meter.TrySpend(50f));
    }

    [Test]
    public void Buffer_ThreeSecondsAt20Hz_Holds60()
    {
        Assert.AreEqual(60, RewindBuffer.ForSeconds(3f, 20f).Capacity);
    }

    [Test]
    public void Buffer_OverwritesOldest()
    {
        var buffer = new RewindBuffer(3);
        for (int i = 1; i <= 5; i++) buffer.Push(At(i));

        Assert.AreEqual(3, buffer.Count);
        Assert.AreEqual(5f, buffer.FromNewest(0).position.x);
        Assert.AreEqual(3f, buffer.Oldest.position.x);
    }

    [Test]
    public void Buffer_SampleInterpolatesNewestToOldest()
    {
        var buffer = new RewindBuffer(3);
        buffer.Push(At(0f));
        buffer.Push(At(10f));
        buffer.Push(At(20f));

        Assert.AreEqual(20f, buffer.Sample(0f).position.x, 1e-4f);
        Assert.AreEqual(15f, buffer.Sample(0.25f).position.x, 1e-4f);
        Assert.AreEqual(0f, buffer.Sample(1f).position.x, 1e-4f);
        Assert.AreEqual(10f, buffer.Sample(0.5f).health, 1e-4f);
    }

    [Test]
    public void Buffer_ClearEmpties()
    {
        var buffer = new RewindBuffer(4);
        buffer.Push(At(1f));
        buffer.Clear();

        Assert.AreEqual(0, buffer.Count);
    }
}
