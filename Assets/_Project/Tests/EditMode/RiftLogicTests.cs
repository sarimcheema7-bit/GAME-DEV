using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class RiftLogicTests
{
    private static UpgradeDefinition Card(string name, UpgradeRarity rarity, bool stackable = true)
    {
        var c = ScriptableObject.CreateInstance<UpgradeDefinition>();
        c.displayName = name;
        c.rarity = rarity;
        c.stackable = stackable;
        return c;
    }

    [Test]
    public void Draw_GivesThreeDistinctCards()
    {
        var pool = new List<UpgradeDefinition>();
        for (int i = 0; i < 6; i++) pool.Add(Card("c" + i, UpgradeRarity.Common));
        var rng = new System.Random(7);
        var hand = UpgradeDeck.Draw(pool, new List<UpgradeDefinition>(), 3, () => (float)rng.NextDouble());
        Assert.AreEqual(3, hand.Count);
        Assert.AreEqual(3, new HashSet<UpgradeDefinition>(hand).Count);
    }

    [Test]
    public void Draw_SkipsTakenNonStackable()
    {
        var once = Card("once", UpgradeRarity.Epic, stackable: false);
        var again = Card("again", UpgradeRarity.Common);
        var pool = new List<UpgradeDefinition> { once, again };
        var hand = UpgradeDeck.Draw(pool, new List<UpgradeDefinition> { once, again }, 3, () => 0f);
        Assert.AreEqual(1, hand.Count);
        Assert.AreSame(again, hand[0]);
    }

    [Test]
    public void Draw_WeightsByRarity()
    {
        var common = Card("common", UpgradeRarity.Common);
        var epic = Card("epic", UpgradeRarity.Epic);
        var pool = new List<UpgradeDefinition> { epic, common };
        // weights: epic 12, common 60 → a roll under 12/72 picks the epic
        Assert.AreSame(epic, UpgradeDeck.Draw(pool, new List<UpgradeDefinition>(), 1, () => 0.1f)[0]);
        Assert.AreSame(common, UpgradeDeck.Draw(pool, new List<UpgradeDefinition>(), 1, () => 0.5f)[0]);
    }

    [Test]
    public void HealthScale_Plus8PercentPerWave()
    {
        Assert.AreEqual(1f, RiftRules.HealthScale(1), 1e-5f);
        Assert.AreEqual(1.4f, RiftRules.HealthScale(6), 1e-5f);
    }

    [Test]
    public void NewBest_MoreWavesThenFasterClear()
    {
        Assert.IsTrue(RiftRules.IsNewBest(3, 200f, false, 2, 0f));
        Assert.IsFalse(RiftRules.IsNewBest(2, 100f, false, 3, 0f));
        Assert.IsFalse(RiftRules.IsNewBest(3, 100f, false, 3, 0f));      // same wave, no clear
        Assert.IsTrue(RiftRules.IsNewBest(6, 500f, true, 6, 0f));        // first full clear
        Assert.IsTrue(RiftRules.IsNewBest(6, 400f, true, 6, 500f));      // faster
        Assert.IsFalse(RiftRules.IsNewBest(6, 600f, true, 6, 500f));     // slower
    }
}
