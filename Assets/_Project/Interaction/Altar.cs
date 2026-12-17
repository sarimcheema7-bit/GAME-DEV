using UnityEngine;

public class Altar : MonoBehaviour, IInteractable, ISaveable
{
    [SerializeField] private Objective objective;
    [SerializeField] private SaveableId saveId;
    [SerializeField] private ParticleSystem awakenVfx;
    [SerializeField] private Light glow;
    private bool awakened;

    public bool IsAwakened => awakened;
    public event System.Action Awakened;   // только «живое» пробуждение, не загрузка

    public string GetPrompt(GameObject actor) =>
        InteractLock.Blocks(this, out var why) ? why : "Awaken altar";
    public bool CanInteract(GameObject actor) => !awakened && !InteractLock.Hides(this);

    public void Interact(GameObject actor)
    {
        if (InteractLock.Blocks(this, out _)) return;
        SetAwakened(true, true);
    }

    // The story wakes the altar when its Shard is claimed
    public void AwakenFromStory()
    {
        if (!awakened) SetAwakened(true, true);
    }

    private void SetAwakened(bool value, bool withEffects)
    {
        awakened = value;
        glow.enabled = value;
        if (!value) return;
        if (withEffects) awakenVfx.Play();
        objective.Report(saveId.Id);
        if (withEffects) Awakened?.Invoke();
    }

    public string CaptureJson() => awakened ? "1" : "0";
    public void RestoreJson(string json) => SetAwakened(json == "1", false);
}
