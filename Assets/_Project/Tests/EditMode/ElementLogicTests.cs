using NUnit.Framework;

public class ElementLogicTests
{
    [Test]
    public void Affinity_WeakResistNeutral()
    {
        Assert.AreEqual(1, ElementMath.Affinity(Element.Ice, Element.Ice, Element.Fire));
        Assert.AreEqual(-1, ElementMath.Affinity(Element.Fire, Element.Ice, Element.Fire));
        Assert.AreEqual(0, ElementMath.Affinity(Element.Lightning, Element.Ice, Element.Fire));
        Assert.AreEqual(0, ElementMath.Affinity(Element.None, Element.None, Element.None));
    }

    [Test]
    public void Multiplier_MatchesDesign()
    {
        Assert.AreEqual(1.5f, ElementMath.Multiplier(1));
        Assert.AreEqual(0.5f, ElementMath.Multiplier(-1));
        Assert.AreEqual(1f, ElementMath.Multiplier(0));
    }

    [Test]
    public void Burn_DealsDpsTimesDuration()
    {
        var burn = new BurnStatus(0.5f);
        burn.Apply(dps: 4f, duration: 3f);

        float total = 0f;
        for (int i = 0; i < 400; i++) total += burn.Tick(0.01f);

        Assert.AreEqual(12f, total, 0.01f);
        Assert.IsFalse(burn.Active);
    }

    [Test]
    public void Burn_RefreshesInsteadOfStacking()
    {
        var burn = new BurnStatus(0.5f);
        burn.Apply(4f, 3f);
        burn.Tick(2f);
        burn.Apply(4f, 3f);

        Assert.AreEqual(3f, burn.Remaining, 0.001f);
        Assert.AreEqual(4f, burn.Dps);
    }

    [Test]
    public void Freeze_NeedsThreeHitsInsideWindow()
    {
        var ice = new FreezeBuildup();

        Assert.IsFalse(ice.AddHit(0f, 3, 3f));
        Assert.IsFalse(ice.AddHit(1f, 3, 3f));
        Assert.IsTrue(ice.AddHit(2f, 3, 3f));
        Assert.AreEqual(0, ice.Count);
    }

    [Test]
    public void Freeze_OldHitsExpire()
    {
        var ice = new FreezeBuildup();
        ice.AddHit(0f, 3, 3f);
        ice.AddHit(1f, 3, 3f);

        Assert.IsFalse(ice.AddHit(4.5f, 3, 3f));   // hits at 0 and 1 are too old
        Assert.AreEqual(1, ice.Count);
    }
}
