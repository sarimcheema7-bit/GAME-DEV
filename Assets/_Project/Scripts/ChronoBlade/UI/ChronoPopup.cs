using System;
using UnityEngine;

// Short punchy centre-screen callouts ("PERFECT", "FROZEN") — same bus
// pattern as Toast; ChronoPopupView shows them
public static class ChronoPopup
{
    public static event Action<string, Color> Shown;
    public static void Show(string text, Color color) => Shown?.Invoke(text, color);
}
