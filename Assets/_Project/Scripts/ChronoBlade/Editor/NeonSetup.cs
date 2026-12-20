using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static SetupUtil;

// Phase 1: the neon cyber look and the dash. Run on the Ruins scene:
// menu ChronoBlade/Setup/Phase 1 - Neon Look + Dash. Safe to re-run.
public static class NeonSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Ruins.unity";

    public static Material NeonCyan, NeonMagenta, NeonLime, NeonOrange;
    private static Material blade, ghost, trail, rim, sky;

    [MenuItem("ChronoBlade/Setup/Phase 1 - Neon Look + Dash")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);

        CreateMaterials();
        CreateSoundAssets();
        SetupPostFx();
        SetupLighting();
        SetupKnightAnimator();
        SetupPlayerPrefab();
        SetupEnemyPrefab("Assets/_Project/Prefabs/Skeleton.prefab", false);
        SetupEnemyPrefab("Assets/_Project/Prefabs/Guardian.prefab", true);
        SetupSceneAccents();
        SetupTexts();
        SetupHud();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoBlade Phase 1 setup done");
    }

    // ---------------------------------------------------------------- materials
    public static void CreateMaterials()
    {
        EnsureFolder(MatDir);
        NeonCyan = EmissiveLit("Neon_Cyan", Cyan, 4f);
        NeonMagenta = EmissiveLit("Neon_Magenta", Magenta, 4f);
        NeonLime = EmissiveLit("Neon_Lime", Lime, 3f);
        NeonOrange = EmissiveLit("Neon_Orange", Orange, 4f);
        blade = EmissiveLit("M_EnergyBlade", Cyan, 4f, 1f);

        ghost = CopyOf("Assets/_Project/Art/VFX/M_VFX_Additive.mat", "M_Afterimage");
        ghost.SetTexture("_BaseMap", null);
        ghost.SetColor("_BaseColor", new Color(0f, 1.2f, 1.6f, 0.55f));
        EditorUtility.SetDirty(ghost);

        // Additive trail: white HDR base, the vertex colour gives the hue
        trail = CopyOf("Assets/_Project/Art/VFX/M_VFX_Additive.mat", "M_NeonTrail");
        trail.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/_Project/Art/VFX/trail.png"));
        trail.SetColor("_BaseColor", Color.white * 3f);
        EditorUtility.SetDirty(trail);

        rim = FromShader("M_NeonRim", "ChronoBlade/NeonRim");
        rim.SetColor("_RimColor", Cyan * 0.6f);
        rim.SetFloat("_RimPower", 4.5f);

        sky = FromShader("SKY_NeonNight", "ChronoBlade/GradientSky");
        sky.SetColor("_Top", Hex("#1A0B3D"));
        sky.SetColor("_Bottom", Hex("#0B0620"));

        // The altar crystals become cyan neon
        var crystal = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Project/Data/M_AltarCrystal.mat");
        crystal.SetColor("_EmissionColor", Cyan * 3f);
        crystal.EnableKeyword("_EMISSION");
        // URP drops _EMISSION on re-validation while the GI flag says "emissive is black"
        crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(crystal);
    }

    private static void CreateSoundAssets()
    {
        var dash = LoadOrCreateAsset<SoundData>($"{DataDir}/SFX_Dash.asset");
        dash.clips = new[] { "sfx_swing_1", "sfx_swing_2", "sfx_swing_3" }
            .Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"Assets/_Project/Audio/Clips/{n}.wav")).ToArray();
        dash.volume = 0.7f;
        dash.pitchRange = new Vector2(0.75f, 1.25f);
        dash.spatialBlend = 0.3f;
        EditorUtility.SetDirty(dash);
    }

    // ---------------------------------------------------------------- post FX
    private static T Effect<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T c)) return c;
        c = p.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    private static void SetupPostFx()
    {
        var p = LoadOrCreateAsset<VolumeProfile>($"{DataDir}/PostFX_Neon.asset");

        var bloom = Effect<Bloom>(p);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(1.2f);
        bloom.scatter.Override(0.7f);

        Effect<Tonemapping>(p).mode.Override(TonemappingMode.ACES);

        var color = Effect<ColorAdjustments>(p);
        color.postExposure.Override(0.2f);
        color.contrast.Override(15f);
        color.saturation.Override(10f);

        var split = Effect<SplitToning>(p);
        split.shadows.Override(Cyan);
        split.highlights.Override(Magenta);

        Effect<Vignette>(p).intensity.Override(0.25f);
        Effect<ChromaticAberration>(p).intensity.Override(0.08f);

        var grain = Effect<FilmGrain>(p);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.15f);

        EditorUtility.SetDirty(p);
        SceneObject("Global Volume").GetComponent<Volume>().sharedProfile = p;

        var cam = SceneObject("Main Camera");
        GetOrAdd<UniversalAdditionalCameraData>(cam).renderPostProcessing = true;
        foreach (var asset in new[] { "PC_RPAsset", "Mobile_RPAsset" })
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                $"Assets/Settings/{asset}.asset");
            if (rp == null) continue;
            rp.supportsHDR = true;
            EditorUtility.SetDirty(rp);
        }
    }

    // ---------------------------------------------------------------- lighting
    private static void SetupLighting()
    {
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.30f, 0.24f, 0.55f);
        RenderSettings.ambientEquatorColor = new Color(0.18f, 0.12f, 0.34f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.05f, 0.12f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("#1A0B3D");
        RenderSettings.fogStartDistance = 18f;
        RenderSettings.fogEndDistance = 75f;

        var sun = SceneObject("Directional Light").GetComponent<Light>();
        sun.color = new Color(0.55f, 0.62f, 1f);
        sun.intensity = 0.55f;
        RenderSettings.sun = sun;
    }

    // ---------------------------------------------------------------- player
    private static void SetupKnightAnimator()
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            "Assets/_Project/Animation/Knight.controller");
        foreach (var s in ac.layers[0].stateMachine.states)
            if (s.state.name == "Dodge") s.state.speed = 2f;   // roll clip, sped up into a dash
        EditorUtility.SetDirty(ac);
    }

    private static void SetupPlayerPrefab()
    {
        EditPrefab("Assets/_Project/Prefabs/Player.prefab", root =>
        {
            // Energy blade
            var sword = FindDeep(root.transform, "1H_Sword");
            var swordRenderer = sword.GetComponent<MeshRenderer>();
            swordRenderer.sharedMaterial = blade;
            var tr = sword.GetComponentInChildren<TrailRenderer>(true);
            tr.sharedMaterial = trail;
            tr.time = 0.15f;
            tr.widthMultiplier = 0.15f;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.emitting = false;
            var eb = GetOrAdd<EnergyBlade>(sword.gameObject);
            Set(eb, "blade", swordRenderer);
            Set(eb, "trail", tr);

            // Cyan fresnel rim on the knight's body parts
            var parts = new List<Renderer>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is TrailRenderer) continue;
                parts.Add(r);
                if (r.transform == sword) continue;
                var mats = r.sharedMaterials.ToList();
                if (!mats.Contains(rim)) { mats.Add(rim); r.sharedMaterials = mats.ToArray(); }
            }

            // Dash afterimages + whoosh
            var fb = GetOrAdd<DashFeedback>(root);
            Set(fb, "motor", root.GetComponent<PlayerMotor>());
            SetArray(fb, "sources", parts);
            Set(fb, "ghostMaterial", ghost);
            Set(fb, "whoosh", AssetDatabase.LoadAssetAtPath<SoundData>($"{DataDir}/SFX_Dash.asset"));
        });
    }

    // ---------------------------------------------------------------- enemies
    private static void SetupEnemyPrefab(string path, bool isBoss)
    {
        EditPrefab(path, root =>
        {
            var eyes = FindDeep(root.transform, "Skeleton_Warrior_Eyes");
            eyes.GetComponent<Renderer>().sharedMaterial = NeonMagenta;

            // Glowing joints: elbows and knees
            foreach (var bone in new[] { "lowerarm.l", "lowerarm.r", "lowerleg.l", "lowerleg.r" })
            {
                var b = FindDeep(root.transform, bone);
                if (b.Find("NeonJoint") != null) { b.Find("NeonJoint").localScale = Vector3.one * 0.12f; continue; }
                var j = NeonPrimitive(PrimitiveType.Sphere, "NeonJoint", b, NeonMagenta);
                j.transform.localScale = Vector3.one * 0.12f;
            }

            if (!isBoss) return;

            // Boss core in the chest, pulsing in the vulnerability window
            var chest = FindDeep(root.transform, "chest");
            var core = chest.Find("BossCore");
            if (core == null)
            {
                core = NeonPrimitive(PrimitiveType.Sphere, "BossCore", chest, NeonMagenta).transform;
                var l = PointLight("CoreLight", core, core.position, Magenta, 4f, 1f);
                l.lightmapBakeType = LightmapBakeType.Realtime;
            }
            // Pushed out of the chest so it reads as a gem set into the armour
            core.position = chest.position + root.transform.forward * 0.42f
                                           + Vector3.up * 0.1f;
            core.localScale = Vector3.one * 0.25f;
            var pulse = GetOrAdd<BossCorePulse>(root);
            Set(pulse, "boss", root.GetComponent<BossController>());
            Set(pulse, "health", root.GetComponent<Health>());
            Set(pulse, "core", core.GetComponent<Renderer>());
            Set(pulse, "coreLight", core.GetComponentInChildren<Light>());
        });
    }

    // ---------------------------------------------------------------- level
    private static void SetupSceneAccents()
    {
        var level = SceneObject("Level").transform;
        var old = level.Find("NeonAccents");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var accents = new GameObject("NeonAccents").transform;
        accents.SetParent(level, false);
        var strips = Child(accents, "WallStrips");
        var props = Child(accents, "PropAccents");
        var lights = Child(accents, "Lights");

        // Thin emissive strips along the foot of every wall piece
        foreach (Transform wall in level.Find("Walls"))
        {
            Bounds b = RendererBounds(wall.gameObject);
            if (b.size.y < 1.2f) continue;
            bool alongX = b.size.x >= b.size.z;
            float y = Mathf.Max(b.min.y, 0f) + 0.15f;
            var mat = b.center.z > 18f ? NeonMagenta : NeonCyan;   // boss arena in magenta
            var s = NeonPrimitive(PrimitiveType.Cube, "Strip_" + wall.name, strips, mat);
            s.transform.position = new Vector3(b.center.x, y, b.center.z);
            s.transform.localScale = alongX
                ? new Vector3(b.size.x * 0.98f, 0.06f, b.size.z + 0.06f)
                : new Vector3(b.size.x + 0.06f, 0.06f, b.size.z * 0.98f);
        }

        // Sanctuaries: lime pads + light
        foreach (var shrine in Object.FindObjectsByType<Shrine>())
        {
            Vector3 p = shrine.transform.position;
            Pad("ShrinePad", props, p, 2.2f, NeonLime);
            PointLight("ShrineLight", lights, p + Vector3.up * 2f, Lime, 6f, 2f);
        }
        // Altars: cyan pads
        foreach (var altar in Object.FindObjectsByType<Altar>())
            Pad("AltarPad", props, altar.transform.position, 1.8f, NeonCyan);
        // Levers: small orange pads
        foreach (var lever in Object.FindObjectsByType<Lever>())
            Pad("LeverPad", props, lever.transform.position, 1f, NeonOrange);
        // Doors and gates: orange frame + light
        foreach (var door in Object.FindObjectsByType<LockedDoor>())
        {
            Bounds b = RendererBounds(door.gameObject);
            bool alongX = b.size.x >= b.size.z;
            var top = NeonPrimitive(PrimitiveType.Cube, "DoorFrame_" + door.name, props, NeonOrange);
            top.transform.position = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z);
            top.transform.localScale = alongX ? new Vector3(b.size.x, 0.08f, b.size.z + 0.1f)
                                              : new Vector3(b.size.x + 0.1f, 0.08f, b.size.z);
            PointLight("DoorLight", lights, b.center + Vector3.up * 1.2f, Orange, 5f, 1.5f);
        }
        // Boss arena: magenta wash from above
        var arena = Object.FindAnyObjectByType<BossArena>();
        if (arena != null)
            PointLight("ArenaLight", lights, arena.transform.position + Vector3.up * 6f,
                       Magenta, 18f, 3f);

        foreach (var t in accents.GetComponentsInChildren<Transform>())
            if (t.GetComponent<MeshRenderer>() != null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI
                    | StaticEditorFlags.OccludeeStatic);
    }

    private static void Pad(string name, Transform parent, Vector3 pos, float size, Material m)
    {
        var pad = NeonPrimitive(PrimitiveType.Cylinder, name, parent, m);
        pad.transform.position = new Vector3(pos.x, 0.03f, pos.z);
        pad.transform.localScale = new Vector3(size, 0.012f, size);
    }

    // ---------------------------------------------------------------- texts
    private static void SetupTexts()
    {
        var objective = AssetDatabase.LoadAssetAtPath<Objective>(
            "Assets/_Project/Data/Objective_Altars.asset");
        objective.title = "Awaken the altars";
        EditorUtility.SetDirty(objective);

        var key = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Key_Old.asset");
        key.displayName = "Old Key";
        key.description = "Opens a sealed iron gate in the ruins.";
        EditorUtility.SetDirty(key);
        var potion = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Potion_Heal.asset");
        potion.displayName = "Health Potion";
        potion.description = "Restores health.";
        EditorUtility.SetDirty(potion);

        var arena = Object.FindAnyObjectByType<BossArena>();
        Set(arena, "bossName", "THE HOLLOW KING");
    }

    // ---------------------------------------------------------------- HUD
    private static readonly Color Panel = new(0.02f, 0.01f, 0.07f, 0.8f);

    private static void SetupHud()
    {
        var hud = SceneObject("--- UI ---/HUD").transform;
        var font = hud.GetComponentInChildren<TMP_Text>(true).font;

        foreach (var t in hud.GetComponentsInChildren<TMP_Text>(true))
        {
            string parent = t.transform.parent.name;
            switch (t.name == "Text" ? parent : t.name)
            {
                case "Продолжить": case "Resume": Button(t, "Resume", "RESUME"); break;
                case "Новая игра": case "New Game": Button(t, "New Game", "NEW GAME"); break;
                case "Выход": case "Quit": Button(t, "Quit", "QUIT"); break;
                case "Controls":
                    t.text = "WASD move   Shift run   Space jump   LMB attack   Ctrl dash   E interact   Q potion   Esc pause";
                    t.color = new Color(0.75f, 0.95f, 1f, 0.7f);
                    break;
                case "Title" when parent == "PausePanel":
                    t.text = "CHRONOBLADE\n<size=45%><color=#FF2BD6>NEON RUINS</color></size>";
                    t.color = Cyan;
                    break;
                case "Title": t.text = "OBJECTIVE"; t.color = Magenta; break;
                case "Label": t.text = "KAEL"; t.color = Cyan; break;
                case "Name": t.text = "THE HOLLOW KING"; t.color = Magenta; break;
                case "VulnerableLabel": t.text = "VULNERABLE!"; t.color = Hex("#F7FF4A"); break;
                case "Key": t.color = Cyan; break;
            }
        }

        foreach (var img in hud.GetComponentsInChildren<Image>(true))
        {
            if (img == null || img.name == "Edge") continue;   // old frames are rebuilt
            string n = img.name, parent = img.transform.parent.name;
            if (n == "Fill") img.color = parent == "BossBar" ? Magenta : Cyan;
            else if (n == "Trail") img.color = parent == "BossBar"
                ? new Color(1f, 0.8f, 0.95f, 0.9f) : new Color(0.85f, 1f, 1f, 0.9f);
            else if (img.GetComponent<Button>() != null)
            {
                img.color = new Color(0.08f, 0.02f, 0.16f, 0.95f);
                Frame(img, Magenta);
            }
            else if (n == "PausePanel") img.color = new Color(0.01f, 0f, 0.04f, 0.85f);
            else if (n is "InteractionPrompt" or "BossBar" or "PlayerHealth" or "Objective"
                     or "PotionSlot" or "KeySlot")
            {
                img.color = Panel;
                Frame(img, n == "BossBar" ? Magenta : Cyan);
            }
        }

        BuildDashPips(hud);
        BuildTitleCard(hud, font);
    }

    private static void Button(TMP_Text t, string objectName, string label)
    {
        t.transform.parent.name = objectName;
        t.text = label;
        t.color = Cyan;
    }

    // Thin glowing frame: four 2 px edge images around the panel
    // (a uGUI Outline would bleed through the translucent panel)
    public static void Frame(Graphic g, Color c, float thickness = 2f)
    {
        var outline = g.GetComponent<Outline>();
        if (outline != null) Object.DestroyImmediate(outline);
        var old = g.transform.Find("Frame");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var frame = new GameObject("Frame", typeof(RectTransform)).transform as RectTransform;
        frame.SetParent(g.transform, false);
        frame.SetAsFirstSibling();
        frame.anchorMin = Vector2.zero;
        frame.anchorMax = Vector2.one;
        frame.offsetMin = frame.offsetMax = Vector2.zero;
        var edgeColor = new Color(c.r, c.g, c.b, 0.9f);
        // (anchorMin, anchorMax, size): top, bottom, left, right
        Edge(frame, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, thickness), edgeColor);
        Edge(frame, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, thickness), edgeColor);
        Edge(frame, new Vector2(0, 0), new Vector2(0, 1), new Vector2(thickness, 0), edgeColor);
        Edge(frame, new Vector2(1, 0), new Vector2(1, 1), new Vector2(thickness, 0), edgeColor);
    }

    private static void Edge(RectTransform parent, Vector2 min, Vector2 max, Vector2 size, Color c)
    {
        var rt = new GameObject("Edge", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = new Vector2(min.x == max.x ? min.x : 0.5f, min.y == max.y ? min.y : 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        var img = rt.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
    }

    private static void BuildDashPips(Transform hud)
    {
        var health = (RectTransform)hud.Find("PlayerHealth");
        var old = hud.Find("DashCharges");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("DashCharges", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hud, false);
        rt.SetSiblingIndex(health.GetSiblingIndex() + 1);
        rt.anchorMin = health.anchorMin;
        rt.anchorMax = health.anchorMax;
        rt.pivot = health.pivot;
        rt.sizeDelta = new Vector2(160f, 12f);
        rt.anchoredPosition = health.anchoredPosition
            + new Vector2(0f, -(health.rect.height + 12f));
        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;

        var fillSprite = health.Find("Fill").GetComponent<Image>().sprite;
        var pip = new GameObject("Pip", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        pip.transform.SetParent(rt, false);
        var le = pip.GetComponent<LayoutElement>();
        le.preferredWidth = 70f;
        le.preferredHeight = 12f;
        var img = pip.GetComponent<Image>();
        img.sprite = fillSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.color = Cyan;
        img.raycastTarget = false;

        var view = go.AddComponent<DashChargesView>();
        Set(view, "motor", Object.FindAnyObjectByType<PlayerMotor>());
        Set(view, "pipTemplate", img);
    }

    private static void BuildTitleCard(Transform hud, TMP_FontAsset font)
    {
        var old = hud.Find("TitleCard");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("TitleCard", typeof(RectTransform), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hud, false);
        rt.SetSiblingIndex(hud.Find("PausePanel").GetSiblingIndex());   // under the pause menu
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var group = go.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var title = Label(rt, "Title", font, 120f, Cyan, new Vector2(0f, 60f));
        title.fontStyle = FontStyles.Bold;
        var sub = Label(rt, "Subtitle", font, 44f, Magenta, new Vector2(0f, -50f));

        var view = go.AddComponent<TitleCardView>();
        Set(view, "group", group);
        Set(view, "title", title);
        Set(view, "subtitle", sub);
        go.AddComponent<ShowTitleOnStart>();
    }

    public static TextMeshProUGUI Label(RectTransform parent, string name, TMP_FontAsset font,
                                        float size, Color color, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1600f, size * 1.4f);
        rt.anchoredPosition = pos;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }
}
