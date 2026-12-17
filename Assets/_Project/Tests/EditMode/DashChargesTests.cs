using NUnit.Framework;

public class DashChargesTests
{
    [Test]
    public void StartsFull_AndConsumesUntilEmpty()
    {
        var charges = new DashCharges(max: 2, rechargeTime: 0.6f);

        Assert.IsTrue(charges.TryConsume());
        Assert.IsTrue(charges.TryConsume());
        Assert.IsFalse(charges.TryConsume());
        Assert.AreEqual(0, charges.Current);
    }

    [Test]
    public void Recharges_OneChargeAtATime()
    {
        var charges = new DashCharges(2, 0.6f);
        charges.TryConsume();
        charges.TryConsume();

        charges.Tick(0.5f);
        Assert.AreEqual(0, charges.Current);
        charges.Tick(0.2f);
        Assert.AreEqual(1, charges.Current);
        charges.Tick(0.6f);
        Assert.AreEqual(2, charges.Current);
    }

    [Test]
    public void LargeTick_NeverExceedsMax()
    {
        var charges = new DashCharges(2, 0.6f);
        charges.TryConsume();

        charges.Tick(10f);

        Assert.AreEqual(2, charges.Current);
        Assert.AreEqual(1f, charges.Progress01);
    }

    [Test]
    public void SetMax_Higher_GrantsTheNewCharge()
    {
        var charges = new DashCharges(2, 0.6f);
        charges.TryConsume();

        charges.SetMax(3);

        Assert.AreEqual(3, charges.Max);
        Assert.AreEqual(2, charges.Current);
    }
}
