using System;
using UnityEngine;

// One-time HUD prompts for new mechanics ("[CTRL] / B  DASH ...").
// Each id shows once ever (PlayerPrefs), so replays stay clean.
public static class TutorialTip
{
    public static event Action<string, string> Shown;   // keys, text

    public static void Show(string id, string keys, string text)
    {
        string key = "Tip." + id;
        if (PlayerPrefs.GetInt(key, 0) == 1) return;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        Shown?.Invoke(keys, text);
    }

    // New Story clears them, so a fresh playthrough teaches again
    public static void ResetAll()
    {
        foreach (var id in new[] { "dash", "stance", "perfect", "rewind" }) PlayerPrefs.DeleteKey("Tip." + id);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Shown = null;
}
