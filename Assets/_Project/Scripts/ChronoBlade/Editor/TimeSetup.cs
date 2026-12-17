using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static SetupUtil;

// Phase 3: Time-Bend. Menu ChronoBlade/Setup/Phase 3 - Time-Bend.
// Safe to re-run; expects Phases 1 and 2.
public static class TimeSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Ruins.unity";

    [MenuItem("ChronoBlade/Setup/Phase 3 - Time-Bend")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);
        NeonSetup.CreateMaterials();

        var sounds = CreateSounds();
        SetupPlayerPrefab(sounds);
        SetupScene(sounds);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoBlade Phase 3 setup done");
    }

    private struct Sounds { public SoundData perfect, rewind, denied, finisher; }

    private static Sounds CreateSounds() => new()
    {
        perfect = ElementSetup.Sound("SFX_Perfect", 0.9f, new Vector2(1.15f, 1.25f), "sfx_vulnerable"),
        rewind = ElementSetup.Sound("SFX_Rewind", 0.9f, new Vector2(0.95f, 1.05f), "sfx_rewind"),
        denied = ElementSetup.Sound("SFX_Denied", 0.4f, new Vector2(0.5f, 0.55f), "sfx_armor"),
        finisher = ElementSetup.Sound("SFX_Finisher", 1f, new Vector2(0.55f, 0.65f), "sfx_hit_heavy"),
    };

    // ---------------------------------------------------------------- player
    private static void SetupPlayerPrefab(Sounds s)
    {
        EditPrefab("Assets/_Project/Prefabs/Player.prefab", root =>
        {
            var motor = root.GetComponent<PlayerMotor>();
            var health = root.GetComponent<Health>();
            var combat = root.GetComponent<PlayerCombat>();

            var dodge = GetOrAdd<PerfectDodge>(root);
            Set(dodge, "motor", motor);
            Set(dodge, "health", health);
            Set(dodge, "perfectSound", s.perfect);

            var chrono = GetOrAdd<PlayerChrono>(root);
            Set(chrono, "combat", combat);
            Set(chrono, "dodge", dodge);

            var rewind = GetOrAdd<PlayerRewind>(root);
            Set(rewind, "input", root.GetComponent<PlayerInputReader>());
            Set(rewind, "motor", motor);
            Set(rewind, "combat", combat);
            Set(rewind, "chrono", chrono);
            Set(rewind, "health", health);
            Set(rewind, "animator", root.GetComponent<Animator>());
            Set(rewind, "ghosts", root.GetComponent<DashFeedback>());
            Set(rewind, "rewindSound", s.rewind);
            Set(rewind, "deniedSound", s.denied);

            var fin = GetOrAdd<FinisherTriggers>(root);
            Set(fin, "combat", combat);
        });
    }

    // ---------------------------------------------------------------- scene
    private static void SetupScene(Sounds s)
    {
        // Post-FX volumes, blended in by the director
        var chronoProfile = LoadOrCreateAsset<VolumeProfile>($"{DataDir}/PostFX_Chrono.asset");
        var ca = Effect<ColorAdjustments>(chronoProfile);
        ca.saturation.Override(-60f);
        ca.colorFilter.Override(new Color(0.72f, 0.88f, 1.25f));
        Effect<LensDistortion>(chronoProfile).intensity.Override(-0.2f);
        var cv = Effect<Vignette>(chronoProfile);
        cv.intensity.Override(0.4f);
        cv.color.Override(new Color(0f, 0.2f, 0.35f));
        EditorUtility.SetDirty(chronoProfile);

        var rewindProfile = LoadOrCreateAsset<VolumeProfile>($"{DataDir}/PostFX_Rewind.asset");
        Effect<ChromaticAberration>(rewindProfile).intensity.Override(1f);
        Effect<LensDistortion>(rewindProfile).intensity.Override(0.3f);
        var rc = Effect<ColorAdjustments>(rewindProfile);
        rc.saturation.Override(-35f);
        rc.hueShift.Override(-12f);
        var grain = Effect<FilmGrain>(rewindProfile);
        grain.type.Override(FilmGrainLookup.Medium4);
        grain.intensity.Override(0.8f);
        EditorUtility.SetDirty(rewindProfile);

        var chronoVolume = MakeVolume("ChronoVolume", chronoProfile, 10f);
        var rewindVolume = MakeVolume("RewindVolume", rewindProfile, 11f);

        // Music low-pass filters
        var musicGo = SceneObject("--- Systems ---/CombatMusic");
        foreach (var src in musicGo.GetComponentsInChildren<AudioSource>(true))
            GetOrAdd<AudioLowPassFilter>(src.gameObject).cutoffFrequency = 22000f;

        // Director
        var systems = SceneObject("--- Systems ---").transform;
        var dirGo = Child(systems, "ChronoDirector").gameObject;
        var director = GetOrAdd<ChronoDirector>(dirGo);
        var impulse = GetOrAdd<CinemachineImpulseSource>(dirGo);
        Set(director, "chronoVolume", chronoVolume);
        Set(director, "rewindVolume", rewindVolume);
        Set(director, "playerCamera", SceneObject("FreeLook Camera").GetComponent<CinemachineCamera>());
        Set(director, "impulse", impulse);
        Set(director, "finisherVfx", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/VFX/VFX_HeavyHit.prefab"));
        Set(director, "finisherRingVfx", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/VFX_StanceRing.prefab"));
        Set(director, "finisherSound", s.finisher);
        Set(director, "music", musicGo.GetComponent<CombatMusic>());

        BuildHud();
    }

    private static Volume MakeVolume(string name, VolumeProfile profile, float priority)
    {
        var go = GameObject.Find(name) ?? new GameObject(name);
        var v = GetOrAdd<Volume>(go);
        v.isGlobal = true;
        v.priority = priority;
        v.weight = 0f;
        v.sharedProfile = profile;
        return v;
    }

    private static T Effect<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T c)) return c;
        c = p.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    // ---------------------------------------------------------------- HUD
    private static void BuildHud()
    {
        var hud = SceneObject("--- UI ---/HUD").transform;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        var player = Object.FindAnyObjectByType<PlayerChrono>();
        var rewind = Object.FindAnyObjectByType<PlayerRewind>();

        // Chrono Meter under the dash pips
        var old = hud.Find("ChronoMeter");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var pips = (RectTransform)hud.Find("DashCharges");
        var health = (RectTransform)hud.Find("PlayerHealth");
        var bar = new GameObject("ChronoMeter", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        bar.SetParent(hud, false);
        bar.SetSiblingIndex(pips.GetSiblingIndex() + 1);
        bar.anchorMin = bar.anchorMax = health.anchorMin;
        bar.pivot = health.pivot;
        bar.sizeDelta = new Vector2(300f, 14f);
        bar.anchoredPosition = pips.anchoredPosition + new Vector2(0f, -24f);
        var back = bar.GetComponent<Image>();
        back.color = new Color(0.02f, 0.01f, 0.07f, 0.8f);
        NeonSetup.Frame(back, SetupUtil.Magenta, 1.5f);

        var sprite = health.Find("Fill").GetComponent<Image>().sprite;
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        fill.SetParent(bar, false);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = sprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        // marker at the rewind cost (50 %)
        var mark = new GameObject("CostMark", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        mark.SetParent(bar, false);
        mark.anchorMin = new Vector2(0.5f, 0f);
        mark.anchorMax = new Vector2(0.5f, 1f);
        mark.sizeDelta = new Vector2(2f, 4f);
        mark.GetComponent<Image>().color = Color.white;

        var tag = NeonSetup.Label(bar, "RewindTag", font, 18f, SetupUtil.Magenta, Vector2.zero);
        tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        tag.rectTransform.pivot = new Vector2(0f, 0.5f);
        tag.rectTransform.anchoredPosition = new Vector2(12f, 0f);
        tag.rectTransform.sizeDelta = new Vector2(220f, 24f);
        tag.alignment = TextAlignmentOptions.Left;

        var meterView = bar.gameObject.AddComponent<ChronoMeterView>();
        Set(meterView, "chrono", player);
        Set(meterView, "rewind", rewind);
        Set(meterView, "fill", fillImg);
        Set(meterView, "rewindTag", tag);

        // Centre popup ("PERFECT") with a quick screen flash
        old = hud.Find("ChronoPopup");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var popup = FullScreen(hud, "ChronoPopup");
        var flash = new GameObject("Flash", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        flash.SetParent(popup, false);
        Stretch(flash);
        var flashImg = flash.GetComponent<Image>();
        flashImg.color = new Color(0f, 0.9f, 1f, 0f);
        flashImg.raycastTarget = false;
        var text = NeonSetup.Label(popup, "Text", font, 72f, SetupUtil.Cyan, new Vector2(0f, 140f));
        text.fontStyle = FontStyles.Bold | FontStyles.Italic;
        text.characterSpacing = 18f;
        var popupView = popup.gameObject.AddComponent<ChronoPopupView>();
        Set(popupView, "label", text);
        Set(popupView, "flash", flashImg);

        // VHS rewind overlay
        old = hud.Find("RewindOverlay");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var overlay = FullScreen(hud, "RewindOverlay");
        var group = overlay.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var lines = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).transform as RectTransform;
        lines.SetParent(overlay, false);
        Stretch(lines);
        var raw = lines.GetComponent<RawImage>();
        raw.texture = ScanlineTexture();
        raw.uvRect = new Rect(0f, 0f, 1f, 180f);
        raw.color = new Color(0.6f, 1f, 1f, 0.22f);
        raw.raycastTarget = false;
        var vhs = NeonSetup.Label(overlay, "Label", font, 56f, Color.white, Vector2.zero);
        vhs.rectTransform.anchorMin = vhs.rectTransform.anchorMax = new Vector2(0f, 1f);
        vhs.rectTransform.pivot = new Vector2(0f, 1f);
        vhs.rectTransform.anchoredPosition = new Vector2(60f, -150f);
        vhs.rectTransform.sizeDelta = new Vector2(600f, 80f);
        vhs.alignment = TextAlignmentOptions.Left;
        vhs.text = "<< REWIND";
        var ov = overlay.gameObject.AddComponent<RewindOverlay>();
        Set(ov, "rewind", rewind);
        Set(ov, "group", group);
        Set(ov, "scanlines", raw);

        // Keep the pause menu on top
        hud.Find("PausePanel").SetAsLastSibling();
    }

    private static RectTransform FullScreen(Transform hud, string name)
    {
        var rt = new GameObject(name, typeof(RectTransform)).transform as RectTransform;
        rt.SetParent(hud, false);
        Stretch(rt);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // 1x4 texture: one dark line out of four, tiled vertically
    private static Texture2D ScanlineTexture()
    {
        string path = ArtDir + "/scanlines.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.clear, Color.clear, Color.clear, Color.white });
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
