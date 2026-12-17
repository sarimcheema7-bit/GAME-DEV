using UnityEngine;
using UnityEngine.Events;

public class Lever : MonoBehaviour, IInteractable, ISaveable
{
    [SerializeField] private Animator animator;
    [SerializeField] private UnityEvent onPulled;
    private bool pulled;

    public bool IsPulled => pulled;
    public event System.Action Pulled;

    public string GetPrompt(GameObject actor) =>
        InteractLock.Blocks(this, out var why) ? why : "Pull";
    public bool CanInteract(GameObject actor) => !pulled && !InteractLock.Hides(this);

    public void Interact(GameObject actor)
    {
        if (InteractLock.Blocks(this, out _)) return;
        pulled = true;
        Pulled?.Invoke();
        animator.SetBool("Pulled", true);
        onPulled.Invoke();
    }

    public string CaptureJson() => pulled ? "1" : "0";

    public void RestoreJson(string json)
    {
        pulled = json == "1";
        animator.SetBool("Pulled", pulled);
        if (pulled) onPulled.Invoke();   // восстановить последствия
    }
}
