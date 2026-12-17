using UnityEngine;

public enum Element { None, Fire, Ice, Lightning }

// One elemental stance of the blade: look, sound and status parameters
[CreateAssetMenu(menuName = "ChronoBlade/Element")]
public class ElementDefinition : ScriptableObject
{
    public Element element;
    public string displayName = "Fire";
    [Tooltip("Name of this element's Shard in the story (Ember, Frost, Storm)")]
    public string shardName = "Ember";
    [Tooltip("Blade, trail, spark and damage-number colour")]
    public Color color = new(1f, 0.42f, 0f);
    [Tooltip("Emissive material for icons above enemies")]
    public Material neonMaterial;
    [Tooltip("Hit spark prefab (tinted with the colour)")]
    public GameObject hitVfx;
    public SoundData hitSound;

    [Header("Fire: burn")]
    [Tooltip("Burn damage per second")]
    public float burnDps = 4f;
    [Tooltip("Burn duration, s (refreshes on hit, never stacks)")]
    public float burnDuration = 3f;

    [Header("Ice: slow and freeze")]
    [Tooltip("Movement and animation slow, 0..1")]
    [Range(0f, 1f)] public float slowPercent = 0.4f;
    [Tooltip("Slow duration, s")]
    public float slowDuration = 2f;
    [Tooltip("Ice hits needed to freeze")]
    public int freezeHits = 3;
    [Tooltip("Window for those hits, s")]
    public float freezeWindow = 3f;
    [Tooltip("Freeze duration, s")]
    public float freezeDuration = 1.2f;

    [Header("Lightning: chain")]
    [Tooltip("Extra enemies the bolt jumps to")]
    public int chainCount = 2;
    [Tooltip("Chain search radius, m")]
    public float chainRadius = 6f;
    [Tooltip("Chain damage as a fraction of the hit")]
    [Range(0f, 1f)] public float chainDamage = 0.5f;
}
