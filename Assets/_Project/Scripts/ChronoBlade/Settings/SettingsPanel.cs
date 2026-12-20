using UnityEngine.UIElements;

// Binds the Settings.uxml fields (main menu and pause menu) to GameSettings
public static class SettingsPanel
{
    public static void Bind(VisualElement root)
    {
        Slider(root, "master", GameSettings.Master, v => GameSettings.Master = v);
        Slider(root, "music", GameSettings.Music, v => GameSettings.Music = v);
        Slider(root, "sfx", GameSettings.Sfx, v => GameSettings.Sfx = v);
        Slider(root, "sensitivity", GameSettings.Sensitivity, v => GameSettings.Sensitivity = v);
        Toggle(root, "bloom", GameSettings.Bloom, v => GameSettings.Bloom = v);
        Toggle(root, "fullscreen", GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
    }

    private static void Slider(VisualElement root, string name, float value, System.Action<float> set)
    {
        var s = root.Q<Slider>(name);
        if (s == null) return;
        s.SetValueWithoutNotify(value);
        s.RegisterValueChangedCallback(e => set(e.newValue));
    }

    private static void Toggle(VisualElement root, string name, bool value, System.Action<bool> set)
    {
        var t = root.Q<Toggle>(name);
        if (t == null) return;
        t.SetValueWithoutNotify(value);
        t.RegisterValueChangedCallback(e => set(e.newValue));
    }
}
