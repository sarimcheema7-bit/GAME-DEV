using UnityEngine;

// A condition on an interactable (altar, lever, door). Hidden locks remove
// the prompt entirely; visible ones show why the object will not respond.
public abstract class InteractLock : MonoBehaviour
{
    public abstract bool IsOpen { get; }
    public abstract string LockedPrompt { get; }
    public virtual bool HidesPrompt => false;

    // Helpers for interactables: null-safe, works with no lock present
    public static bool Blocks(Component owner, out string prompt)
    {
        prompt = null;
        if (!owner.TryGetComponent(out InteractLock l) || l.IsOpen) return false;
        prompt = l.LockedPrompt;
        return true;
    }

    public static bool Hides(Component owner) =>
        owner.TryGetComponent(out InteractLock l) && !l.IsOpen && l.HidesPrompt;
}
