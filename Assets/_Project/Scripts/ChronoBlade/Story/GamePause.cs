using System.Collections.Generic;
using UnityEngine;

// Several systems pause the game (pause menu, story dialogue, upgrade
// cards). Each registers a reason; the game runs again only when none remain.
public static class GamePause
{
    private static readonly HashSet<object> reasons = new();

    public static bool IsPaused => reasons.Count > 0;

    // A full-screen choice (upgrade cards, run summary) is up: Esc must not
    // open the pause menu on top of it
    public static bool ModalOpen { get; set; }

    public static void Set(object reason, bool paused)
    {
        if (paused) reasons.Add(reason);
        else reasons.Remove(reason);
        Time.timeScale = reasons.Count > 0 ? 0f : 1f;
    }

    public static void Clear()
    {
        reasons.Clear();
        ModalOpen = false;
        Time.timeScale = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        reasons.Clear();
        ModalOpen = false;
    }
}

// How the Ruins scene was entered from the main menu
public enum LaunchMode { Continue, NewStory }

public static class GameLaunch
{
    // Continue by default, so pressing Play on the Ruins scene behaves as before
    public static LaunchMode Mode { get; set; } = LaunchMode.Continue;

    public const string MainMenuScene = "MainMenu";
    public const string StoryScene = "Ruins";
    public const string RiftUnlockedKey = "ChronoRiftUnlocked";
    public const string RiftDebugKey = "ChronoRiftDebugUnlock";

    public static bool RiftUnlocked =>
        PlayerPrefs.GetInt(RiftUnlockedKey, 0) == 1 || PlayerPrefs.GetInt(RiftDebugKey, 0) == 1;
}
