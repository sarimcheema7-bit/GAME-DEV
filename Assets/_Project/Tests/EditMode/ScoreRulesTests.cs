using NUnit.Framework;

public class ScoreRulesTests
{
    [Test]
    public void ComboHits_ScaleWithComboPosition()
    {
        Assert.AreEqual(10, ScoreRules.ComboHit(0));
        Assert.AreEqual(30, ScoreRules.ComboHit(2));
    }

    [Test]
    public void Rank_ThresholdsAgainstPar()
    {
        Assert.AreEqual("S", ScoreRules.Rank(1000, 1000));
        Assert.AreEqual("A", ScoreRules.Rank(750, 1000));
        Assert.AreEqual("B", ScoreRules.Rank(500, 1000));
        Assert.AreEqual("C", ScoreRules.Rank(499, 1000));
        Assert.AreEqual("S", ScoreRules.Rank(0, 0));   // no par: nothing to miss
    }
}
