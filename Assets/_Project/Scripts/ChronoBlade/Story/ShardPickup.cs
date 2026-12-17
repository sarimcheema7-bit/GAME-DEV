using UnityEngine;

// An Elemental Shard: a floating crystal above its chapter's altar,
// guarded by an encounter (EncounterLock). Claiming it hands the element to
// the story (cutscene, unlock, save) and wakes the altar.
public class ShardPickup : MonoBehaviour, IInteractable, ISaveable
{
    [SerializeField] private ElementDefinition element;
    [SerializeField] private Altar altar;
    [SerializeField] private Transform crystal;
    [Tooltip("Item granted with the Shard (the Ember Shard frees the old key)")]
    [SerializeField] private ItemData grantItem;
    [Tooltip("Crystal spin, deg/s")]
    [SerializeField] private float spin = 70f;
    [Tooltip("Crystal bob height, m")]
    [SerializeField] private float bob = 0.15f;

    private Vector3 crystalStart;
    private bool taken;

    public ElementDefinition Element => element;
    public Transform Crystal => crystal;
    public Altar Altar => altar;
    public bool Taken => taken;

    void Awake() => crystalStart = crystal.localPosition;

    public string GetPrompt(GameObject actor) =>
        InteractLock.Blocks(this, out var why) ? why : $"Claim the {element.shardName} Shard";

    public bool CanInteract(GameObject actor) => !taken;

    public void Interact(GameObject actor)
    {
        if (taken || InteractLock.Blocks(this, out _)) return;
        taken = true;
        if (grantItem != null)
            actor.GetComponent<PlayerInventory>().Inventory.TryAdd(grantItem);
        if (altar != null) altar.AwakenFromStory();
        StoryDirector.Instance.CollectShard(this);   // plays the cutscene, then hides us
    }

    public void Hide() => gameObject.SetActive(false);

    void Update()
    {
        crystal.localPosition = crystalStart + Vector3.up * (Mathf.Sin(Time.time * 2f) * bob);
        crystal.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
    }

    public string CaptureJson() => taken ? "1" : "0";

    public void RestoreJson(string json)
    {
        taken = json == "1";
        gameObject.SetActive(!taken);
    }
}
