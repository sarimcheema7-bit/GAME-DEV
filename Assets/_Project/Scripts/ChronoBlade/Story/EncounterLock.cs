using UnityEngine;

// Open once every guard is dead (destroyed guards count as dead)
public class EncounterLock : InteractLock
{
    [SerializeField] private Health[] guards;

    public override bool IsOpen => Remaining == 0;
    public override string LockedPrompt => $"Defeat the guardians ({Remaining} left)";

    public int Remaining
    {
        get
        {
            int n = 0;
            foreach (var g in guards) if (g != null && g.IsAlive) n++;
            return n;
        }
    }
}
