using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Player settings (PlayerPrefs): volumes through the AudioMixer, camera
// sensitivity, bloom, fullscreen. Applied on every scene load and on change.
// The mixer also gets the Normal / BulletTime / Paused snapshots here.
public static class GameSettings
{
    private const string Prefix = "Settings.";
    public const string MixerResource = "ChronoMixer";

    public static float Master { get => Get("Master", 1f); set => Set("Master", value); }
    public static float Music { get => Get("Music", 0.8f); set => Set("Music", value); }
    public static float Sfx { get => Get("Sfx", 1f); set => Set("Sfx", value); }
    public static float Sensitivity { get => Get("Sensitivity", 1f); set => Set("Sensitivity", value); }
    public static bool Bloom { get => Get("Bloom", 1f) > 0.5f; set => Set("Bloom", value ? 1f : 0f); }
    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set { Screen.fullScreen = value; PlayerPrefs.SetInt(Prefix + "Fullscreen", value ? 1 : 0); }
    }

    public static event Action Changed;

    private static AudioMixer mixer;
    public static AudioMixer Mixer => mixer != null ? mixer : mixer = Resources.Load<AudioMixer>(MixerResource);

    private static float Get(string key, float fallback) => PlayerPrefs.GetFloat(Prefix + key, fallback);

    private static void Set(string key, float value)
    {
        PlayerPrefs.SetFloat(Prefix + key, value);
        PlayerPrefs.Save();
        Apply();
        Changed?.Invoke();
    }

    // 0..1 slider → decibels (0 → silent)
    public static float ToDecibels(float v) => v <= 0.0001f ? -80f : Mathf.Log10(v) * 20f;

    public static void Apply()
    {
        var m = Mixer;
        if (m != null)
        {
            m.SetFloat("MasterVolume", ToDecibels(Master));
            m.SetFloat("MusicVolume", ToDecibels(Music));
            m.SetFloat("SfxVolume", ToDecibels(Sfx));
        }
        ApplyBloom();
        ApplySensitivity();
    }

    // Runtime copies of the profiles (volume.profile), never the assets
    private static void ApplyBloom()
    {
        foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>())
            if (v.sharedProfile != null && v.profile.TryGet(out Bloom bloom)) bloom.active = Bloom;
    }

    private static readonly System.Collections.Generic.Dictionary<CinemachineInputAxisController, float[]> baseGains = new();

    private static void ApplySensitivity()
    {
        foreach (var c in UnityEngine.Object.FindObjectsByType<CinemachineInputAxisController>())
        {
            if (!baseGains.TryGetValue(c, out var gains))
            {
                gains = new float[c.Controllers.Count];
                for (int i = 0; i < gains.Length; i++) gains[i] = c.Controllers[i].Input.Gain;
                baseGains[c] = gains;
            }
            for (int i = 0; i < gains.Length && i < c.Controllers.Count; i++)
                if (c.Controllers[i].Name.StartsWith("Look"))   // not the zoom
                    c.Controllers[i].Input.Gain = gains[i] * Sensitivity;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (PlayerPrefs.HasKey(Prefix + "Fullscreen"))
            Screen.fullScreen = PlayerPrefs.GetInt(Prefix + "Fullscreen") == 1;
        SceneManager.sceneLoaded += (_, _) => { baseGains.Clear(); Apply(); };
        var runner = new GameObject("GameAudio").AddComponent<GameAudio>();
        UnityEngine.Object.DontDestroyOnLoad(runner.gameObject);
        Apply();
    }
}

// Picks the mixer snapshot: Paused while the game is paused, BulletTime in
// bullet-time, Normal otherwise. Also applies the volumes once the mixer is
// live (it ignores SetFloat on the very first frame).
public class GameAudio : MonoBehaviour
{
    private AudioMixerSnapshot normal, bullet, paused, current;
    private int frames;

    void Start()
    {
        var m = GameSettings.Mixer;
        if (m == null) return;
        normal = m.FindSnapshot("Normal");
        bullet = m.FindSnapshot("BulletTime");
        paused = m.FindSnapshot("Paused");
    }

    void Update()
    {
        if (frames++ == 2) GameSettings.Apply();
        if (normal == null) return;
        var target = GamePause.IsPaused ? paused
                   : ChronoDirector.Instance != null && ChronoDirector.Instance.BulletTimeActive ? bullet
                   : normal;
        if (target == null || target == current) return;
        current = target;
        target.TransitionTo(target == paused ? 0.15f : 0.3f);
    }
}
