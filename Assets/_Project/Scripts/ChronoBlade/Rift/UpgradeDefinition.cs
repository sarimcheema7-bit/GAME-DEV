using UnityEngine;

public enum UpgradeRarity { Common, Rare, Epic }

public enum UpgradeEffect
{
    Damage,          // +value damage (fraction)
    DashCooldown,    // dash recharge × (1 - value)
    DashCharge,      // +1 dash charge
    Wildfire,        // burning enemies spread the fire on death
    DeepFreeze,      // freeze needs one hit less
    StormChain,      // lightning chains +1
    VitalCore,       // +value max health and heal value
    Lifesteal,       // heal value × damage dealt
    ChronoBattery,   // meter gain +value
    QuickRewind,     // rewind cooldown −value s
    ExtendedFocus,   // bullet-time +value s
    PotionPouch,     // +1 potion
    CriticalPulse,   // value crit chance for ×2
    EchoStrike,      // perfect dodge releases an elemental shockwave
    GlassBlade,      // +value damage, −value2 max health (fractions)
}

// A Chrono Rift upgrade card
[CreateAssetMenu(menuName = "ChronoBlade/Rift Upgrade")]
public class UpgradeDefinition : ScriptableObject
{
    public string displayName = "Upgrade";
    [TextArea] public string description = "";
    public UpgradeRarity rarity;
    [Tooltip("Card icon colour")]
    public Color color = Color.cyan;
    [Tooltip("Can be picked more than once in a run")]
    public bool stackable = true;
    public UpgradeEffect effect;
    public float value;
    public float value2;
}
