using System;
using System.Collections.Generic;

// Draws upgrade cards: weighted by rarity, no duplicates in one hand, and a
// non-stackable card never comes back once taken. Pure logic (unit-tested);
// `roll` returns a number in [0, 1).
public static class UpgradeDeck
{
    public static float Weight(UpgradeRarity rarity) => rarity switch
    {
        UpgradeRarity.Common => 60f,
        UpgradeRarity.Rare => 28f,
        _ => 12f,
    };

    public static List<UpgradeDefinition> Draw(IReadOnlyList<UpgradeDefinition> pool,
        ICollection<UpgradeDefinition> taken, int count, Func<float> roll)
    {
        var candidates = new List<UpgradeDefinition>();
        foreach (var card in pool)
            if (card != null && (card.stackable || !taken.Contains(card)))
                candidates.Add(card);

        var hand = new List<UpgradeDefinition>();
        while (hand.Count < count && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var c in candidates) total += Weight(c.rarity);
            float pick = roll() * total;
            int index = candidates.Count - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                pick -= Weight(candidates[i].rarity);
                if (pick < 0f) { index = i; break; }
            }
            hand.Add(candidates[index]);
            candidates.RemoveAt(index);
        }
        return hand;
    }
}
