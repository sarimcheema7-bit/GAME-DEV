using UnityEngine;

// Open once the story has given Kael a Shard
public class ShardLock : InteractLock
{
    [SerializeField] private Element requiredShard = Element.Ice;
    [SerializeField] private string prompt = "Sealed by frost";
    [Tooltip("Hide the prompt entirely while locked")]
    [SerializeField] private bool hidePrompt;

    public override bool IsOpen =>
        StoryDirector.Instance == null || StoryDirector.Instance.HasShard(requiredShard);
    public override string LockedPrompt => prompt;
    public override bool HidesPrompt => hidePrompt;
}
