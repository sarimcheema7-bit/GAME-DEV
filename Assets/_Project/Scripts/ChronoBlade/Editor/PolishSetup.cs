using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;
using static SetupUtil;

// Phase 5: AudioMixer (Master / Music / SFX / UI + Normal, BulletTime and
// Paused snapshots), sound routing, a heartbeat clip, HUD juice (screen
// flash, low-health pulse, tutorial tips, boss phase marker), the UI Toolkit
// pause screen and menu music. Run before the Chrono Rift setup (it copies Ruins).
public static class PolishSetup
{
    public const string MixerPath = "Assets/_Project/Resources/ChronoMixer.mixer";
    private const string HeartbeatClipPath = "Assets/_Project/Audio/Clips/sfx_heartbeat.wav";
    private const string PausePanelSettingsPath = "Assets/_Project/UI/Toolkit/PausePanelSettings.asset";

    [MenuItem("ChronoBlade/Setup/Phase 5 - Polish")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene(StorySetupPaths.Ruins);

        // assets are loaded after OpenScene (it unloads unused assets)
        var mixer = CreateMixer();
        var groups = MixerGroups(mixer);
        var heartbeat = CreateHeartbeat(groups.sfx);
        RouteSounds(groups);

        var player = SceneObject("--- Gameplay ---/Player");
        var hud = (RectTransform)SceneObject("--- UI ---/HUD").transform;
        var boss = SceneObject("--- Gameplay ---/Enemies/Guardian").GetComponent<BossController>();
        RouteMusic(groups.music);
        BuildJuice(hud, player, boss, heartbeat);
        BuildTutorialTip(hud);
        BuildPauseScreen(player);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        AddMenuMusic(groups.music);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(StorySetupPaths.Ruins);
        Debug.Log("ChronoBlade Phase 5 setup done");
    }

    // ================================================================ mixer
    private static readonly Assembly EditorAsm = typeof(Editor).Assembly;
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    private static object Call(object target, string method, params object[] args)
    {
        var type = target as Type ?? target.GetType();
        var m = type.GetMethod(method, Any, null, Array.ConvertAll(args, a => a.GetType()), null)
                ?? type.GetMethod(method, Any);
        return m.Invoke(target is Type ? null : target, args);
    }

    private static object New(Type type, params object[] args) =>
        Activator.CreateInstance(type, Any & ~BindingFlags.Static, null, args, null);

    private static object Prop(object target, string name) => target.GetType().GetProperty(name, Any).GetValue(target);
    private static void Prop(object target, string name, object value) => target.GetType().GetProperty(name, Any).SetValue(target, value);

    // The mixer is built once with Unity's internal AudioMixerController API
    // (there is no public one); later runs keep it as it is
    private static AudioMixer CreateMixer()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (existing != null) return existing;
        EnsureFolder("Assets/_Project/Resources");

        var controllerType = EditorAsm.GetType("UnityEditor.Audio.AudioMixerController");
        var groupType = EditorAsm.GetType("UnityEditor.Audio.AudioMixerGroupController");
        var effectType = EditorAsm.GetType("UnityEditor.Audio.AudioMixerEffectController");
        var pathType = EditorAsm.GetType("UnityEditor.Audio.AudioGroupParameterPath");

        var controller = Call(controllerType, "CreateMixerControllerAtPath", MixerPath);
        var master = Prop(controller, "masterGroup");
        object NewGroup(string name)
        {
            var g = Call(controller, "CreateNewGroup", name, false);
            Call(controller, "AddChildToParent", g, master);
            return g;
        }
        var music = NewGroup("Music");
        var sfx = NewGroup("SFX");
        var ui = NewGroup("UI");

        void Expose(object group, string name)
        {
            var guid = Call(group, "GetGUIDForVolume");
            Call(controller, "AddExposedParameter", New(pathType, group, guid));
            // entries are structs: rename a boxed copy and write it back
            var exposed = (Array)Prop(controller, "exposedParameters");
            for (int i = 0; i < exposed.Length; i++)
            {
                var p = exposed.GetValue(i);
                if (!p.GetType().GetField("guid").GetValue(p).Equals(guid)) continue;
                p.GetType().GetField("name").SetValue(p, name);
                exposed.SetValue(p, i);
            }
            Prop(controller, "exposedParameters", exposed);
        }
        Expose(master, "MasterVolume");
        Expose(music, "MusicVolume");
        Expose(sfx, "SfxVolume");
        Expose(ui, "UiVolume");

        // Low-pass on Music and SFX, wide open in the Normal snapshot
        object Lowpass(object group)
        {
            var e = New(effectType, "Lowpass Simple");
            Call(e, "PreallocateGUIDs");
            AssetDatabase.AddObjectToAsset((Object)e, (Object)controller);
            var effects = (Array)Prop(group, "effects");
            Call(group, "InsertEffect", e, effects.Length - 1);   // before the fader
            return e;
        }
        var musicLp = Lowpass(music);
        var sfxLp = Lowpass(sfx);

        var normal = Prop(controller, "startSnapshot");
        ((Object)normal).name = "Normal";
        void Shape(object snapshot, float musicCut, float sfxCut, float musicDb, float sfxDb, float sfxPitch)
        {
            Call(musicLp, "SetValueForParameter", controller, snapshot, "Cutoff freq", musicCut);
            Call(sfxLp, "SetValueForParameter", controller, snapshot, "Cutoff freq", sfxCut);
            Call(music, "SetValueForVolume", controller, snapshot, musicDb);
            Call(sfx, "SetValueForVolume", controller, snapshot, sfxDb);
            Call(sfx, "SetValueForPitch", controller, snapshot, sfxPitch);
        }
        Shape(normal, 22000f, 22000f, 0f, 0f, 1f);

        object Snapshot(string name)
        {
            Prop(controller, "TargetSnapshot", normal);
            Call(controller, "CloneNewSnapshotFromTarget", false);
            var s = Prop(controller, "TargetSnapshot");
            ((Object)s).name = name;
            return s;
        }
        // bullet-time: muffled and slowed world; paused: music far away, effects quiet
        Shape(Snapshot("BulletTime"), 1400f, 2200f, -2f, 0f, 0.85f);
        Shape(Snapshot("Paused"), 650f, 900f, -8f, -14f, 1f);
        Prop(controller, "TargetSnapshot", normal);

        var mixer = (AudioMixer)controller;
        mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;   // snapshots move while paused
        EditorUtility.SetDirty(mixer);
        AssetDatabase.SaveAssets();
        return mixer;
    }

    private struct Groups { public AudioMixerGroup music, sfx, ui; }

    private static Groups MixerGroups(AudioMixer mixer) => new()
    {
        music = mixer.FindMatchingGroups("Music")[0],
        sfx = mixer.FindMatchingGroups("SFX")[0],
        ui = mixer.FindMatchingGroups("UI")[0],
    };

    // Every SoundData goes to SFX, dialogue blips to UI
    private static void RouteSounds(Groups g)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:SoundData"))
        {
            var s = AssetDatabase.LoadAssetAtPath<SoundData>(AssetDatabase.GUIDToAssetPath(guid));
            s.output = s.name.Contains("Blip") ? g.ui : g.sfx;
            EditorUtility.SetDirty(s);
        }
    }

    private static void RouteMusic(AudioMixerGroup music)
    {
        foreach (var src in SceneObject("--- Systems ---/CombatMusic").GetComponentsInChildren<AudioSource>(true))
            src.outputAudioMixerGroup = music;
    }

    // ================================================================ heartbeat
    // A synthesized double thump ("lub-dub"), written once as a 16-bit WAV
    private static SoundData CreateHeartbeat(AudioMixerGroup sfx)
    {
        if (!File.Exists(HeartbeatClipPath))
        {
            const int rate = 44100;
            int n = (int)(rate * 0.6f);
            var samples = new short[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float v = Thump(t, 0f, 52f) + 0.7f * Thump(t, 0.24f, 46f);
                samples[i] = (short)(Mathf.Clamp(v, -1f, 1f) * short.MaxValue * 0.9f);
            }
            WriteWav(HeartbeatClipPath, samples, rate);
            AssetDatabase.ImportAsset(HeartbeatClipPath);
        }
        var sound = LoadOrCreateAsset<SoundData>(DataDir + "/SFX_Heartbeat.asset");
        sound.clips = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(HeartbeatClipPath) };
        sound.volume = 0.8f;
        sound.pitchRange = new Vector2(1f, 1f);
        sound.spatialBlend = 0f;
        sound.cooldown = 0.2f;
        sound.output = sfx;
        EditorUtility.SetDirty(sound);
        return sound;
    }

    private static float Thump(float t, float start, float freq)
    {
        float x = t - start;
        if (x < 0f) return 0f;
        float env = x < 0.012f ? x / 0.012f : Mathf.Exp(-(x - 0.012f) * 22f);
        return Mathf.Sin(2f * Mathf.PI * freq * x * (1f - x * 0.6f)) * env;
    }

    private static void WriteWav(string path, short[] samples, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int bytes = samples.Length * 2;
        w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVE".ToCharArray());
        w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(bytes);
        foreach (var s in samples) w.Write(s);
    }

    // ================================================================ HUD juice
    private static Image FullScreenImage(RectTransform hud, string name, Color color, Sprite sprite = null)
    {
        var old = hud.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).transform as RectTransform;
        rt.SetParent(hud, false);
        rt.SetSiblingIndex(hud.Find("DamageVignette").GetSiblingIndex() + 1);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.GetComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static void BuildJuice(RectTransform hud, GameObject player, BossController boss, SoundData heartbeat)
    {
        var damage = hud.Find("DamageVignette").GetComponent<Image>();

        var low = FullScreenImage(hud, "LowHealthVignette", new Color(0.85f, 0f, 0.08f, 0f), damage.sprite);
        var pulse = GetOrAdd<LowHealthPulse>(low.gameObject);
        Set(pulse, "health", player.GetComponent<Health>());
        Set(pulse, "vignette", low);
        Set(pulse, "heartbeat", heartbeat);

        var flash = FullScreenImage(hud, "ScreenFlash", new Color(0.3f, 0.95f, 1f, 0f));
        Set(GetOrAdd<ScreenFlash>(flash.gameObject), "image", flash);

        var juice = GetOrAdd<JuiceHooks>(player);
        Set(juice, "health", player.GetComponent<Health>());
        Set(juice, "dodge", player.GetComponent<PerfectDodge>());
        Set(juice, "combat", player.GetComponent<PlayerCombat>());
        Set(juice, "boss", boss);

        // Boss bar: a notch at the phase-2 threshold
        var bar = (RectTransform)hud.Find("BossBar");
        var oldNotch = bar.Find("PhaseMarker");
        if (oldNotch != null) Object.DestroyImmediate(oldNotch.gameObject);
        var notch = new GameObject("PhaseMarker", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        notch.SetParent(bar, false);
        float threshold = new SerializedObject(boss).FindProperty("phase2Threshold").floatValue;
        notch.anchorMin = new Vector2(threshold, 0f);
        notch.anchorMax = new Vector2(threshold, 1f);
        notch.sizeDelta = new Vector2(4f, 12f);   // pokes out above and below the bar
        notch.GetComponent<Image>().raycastTarget = false;
        var marker = GetOrAdd<BossPhaseMarker>(notch.gameObject);
        Set(marker, "boss", boss);
        Set(marker, "notch", notch.GetComponent<Image>());
    }

    private static void BuildTutorialTip(RectTransform hud)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        var old = hud.Find("TutorialTip");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var rt = new GameObject("TutorialTip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).transform as RectTransform;
        rt.SetParent(hud, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(560f, 96f);
        rt.anchoredPosition = new Vector2(40f, 40f);
        var bg = rt.GetComponent<Image>();
        bg.color = new Color(0.02f, 0.01f, 0.07f, 0.88f);
        bg.raycastTarget = false;
        NeonSetup.Frame(bg, Cyan, 2f);

        var keys = NeonSetup.Label(rt, "Keys", font, 26f, Hex("#FFD21A"), Vector2.zero);
        keys.rectTransform.anchorMin = keys.rectTransform.anchorMax = keys.rectTransform.pivot = new Vector2(0f, 1f);
        keys.rectTransform.anchoredPosition = new Vector2(20f, -10f);
        keys.rectTransform.sizeDelta = new Vector2(520f, 32f);
        keys.alignment = TextAlignmentOptions.TopLeft;
        keys.fontStyle = FontStyles.Bold;
        keys.characterSpacing = 6f;
        var text = NeonSetup.Label(rt, "Text", font, 22f, new Color(0.88f, 0.97f, 1f), Vector2.zero);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0f, 1f);
        text.rectTransform.anchoredPosition = new Vector2(20f, -46f);
        text.rectTransform.sizeDelta = new Vector2(520f, 44f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;

        var view = rt.gameObject.AddComponent<TutorialTipView>();
        Set(view, "group", rt.GetComponent<CanvasGroup>());
        Set(view, "keys", keys);
        Set(view, "text", text);
    }

    // ================================================================ pause
    private static void BuildPauseScreen(GameObject player)
    {
        var uiRoot = SceneObject("--- UI ---").transform;
        var oldMenu = uiRoot.GetComponent<PauseMenu>();
        if (oldMenu != null) oldMenu.enabled = false;   // the uGUI pause panel is retired
        var oldPanel = uiRoot.Find("HUD/PausePanel");
        if (oldPanel != null) oldPanel.gameObject.SetActive(false);

        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PausePanelSettingsPath);
        if (panel == null)
        {
            AssetDatabase.CopyAsset("Assets/_Project/UI/Toolkit/NeonPanelSettings.asset", PausePanelSettingsPath);
            panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PausePanelSettingsPath);
        }
        panel.sortingOrder = 100;   // above every uGUI canvas
        EditorUtility.SetDirty(panel);

        var go = Child(uiRoot, "PauseUI").gameObject;
        var doc = GetOrAdd<UIDocument>(go);
        doc.panelSettings = panel;
        doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Toolkit/Pause.uxml");
        var screen = GetOrAdd<PauseScreen>(go);
        Set(screen, "document", doc);
        Set(screen, "playerInput", player.GetComponent<PlayerInputReader>());
    }

    // ================================================================ menu
    private static void AddMenuMusic(AudioMixerGroup music)
    {
        var explore = SceneObject("--- Systems ---/CombatMusic").GetComponent<CombatMusic>();
        string clipPath = AssetDatabase.GetAssetPath(
            ((AudioSource)new SerializedObject(explore).FindProperty("explore").objectReferenceValue).clip);
        EditorSceneManager.OpenScene(StorySetupPaths.MainMenu);
        // reload after OpenScene: it unloads assets nothing in the new scene uses
        music = MixerGroups(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)).music;
        var go = GameObject.Find("MenuMusic") ?? new GameObject("MenuMusic");
        var src = GetOrAdd<AudioSource>(go);
        src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        src.loop = true;
        src.playOnAwake = true;
        src.spatialBlend = 0f;
        src.volume = 0.8f;
        src.outputAudioMixerGroup = music;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }
}

public static class StorySetupPaths
{
    public const string Ruins = "Assets/_Project/Scenes/Ruins.unity";
    public const string MainMenu = "Assets/_Project/Scenes/MainMenu.unity";
}
