using System;

// Big neon title cards ("CHRONOBLADE", "CHAPTER 1 — EMBER HALLS"):
// logic publishes, TitleCardView shows. Same pattern as Toast.
public static class TitleCard
{
    public static event Action<string, string> Shown;
    public static void Show(string title, string subtitle = "") =>
        Shown?.Invoke(title, subtitle);
}
