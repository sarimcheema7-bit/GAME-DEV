using System;
using UnityEngine;

// The objective tracker's text: the story sets it, the Chrono Rift shows its
// wave counter through it
public static class ObjectiveText
{
    public static string Current { get; private set; } = "";
    public static event Action<string> Changed;

    public static void Set(string text)
    {
        Current = text ?? "";
        Changed?.Invoke(Current);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Current = "";
        Changed = null;
    }
}
