using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;
using Object = UnityEngine.Object;
using static SetupUtil;

// Phase 3.5: story, cinematics and animation.
// Menu ChronoBlade/Setup/Phase 3.5 - Story + Cinematics. Safe to re-run:
// everything it builds lives under "--- Story ---", "--- Cinematics ---"
// and "CinematicUI", which are rebuilt each time.
public static class StorySetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Ruins.unity";
    private const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
    private const string TimelineDir = DataDir + "/Timelines";
    private static readonly Color EchoColor = Hex("#7FF6FF");
    private static readonly Color KingColor = Hex("#FF3B6B");

    private static Dictionary<string, DialogueSequence> seq;
    private static ChapterDefinition[] chapters;
    private static TMP_FontAsset font;
    private static Transform storyRoot;

    // scene refs reused across steps
    private static GameObject player;
    private static EchoCompanion echo;
    private static DawnTransition dawn;
    private static RectTransform cinematicUI;
    private static CanvasGroup hudGroup;
    private static RectTransform letterTop, letterBottom;
    private static CanvasGroup skipHint;
    private static CreditsRoll credits;

    [MenuItem("ChronoBlade/Setup/Phase 3.5 - Story + Cinematics")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);
        NeonSetup.CreateMaterials();
        ElementSetup.CreateAssets();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        player = SceneObject("--- Gameplay ---/Player");

        CreateDialogue();
        CreateChapters();
        SetupAnimators();
        SetupPlayerPrefab();

        RebuildRoot("--- Story ---");
        RelightSections();
        RebalanceEnemies();
        var shards = CreateShards();
        LockWorld();
        var triggers = CreateTriggers();
        CreateLogs();
        CreateEcho();
        var ui = CreateUi();
        credits = ui.credits;
        dawn = CreateDawn();
        var runner = CreateDialogueRunner(ui.dialogueView);
        var cut = CreateCutscenes();
        CreateStoryDirector(shards, triggers, cut);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        CreateMainMenuScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(ScenePath, true),
        };
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("ChronoBlade Phase 3.5 setup done");
    }

    // ================================================================ data
    private static void CreateDialogue()
    {
        seq = new Dictionary<string, DialogueSequence>();
        foreach (var (name, (pause, lines)) in StoryContent.Sequences)
        {
            var s = LoadOrCreateAsset<DialogueSequence>($"{StoryContent.Dir}/{name}.asset");
            s.pausesGame = pause;
            s.lines = lines;
            EditorUtility.SetDirty(s);
            seq[name] = s;
        }
    }

    private static void CreateChapters()
    {
        chapters = new ChapterDefinition[StoryContent.Chapters.Length];
        foreach (var c in StoryContent.Chapters)
        {
            var d = LoadOrCreateAsset<ChapterDefinition>($"{StoryContent.Dir}/Chapter_{(int)c.c}_{c.c}.asset");
            d.chapter = c.c;
            d.title = c.title;
            d.subtitle = c.sub;
            d.objective = c.obj;
            d.objectiveAfterShard = c.after;
            d.intro = c.intro != null ? seq[c.intro] : null;
            d.shardLines = c.shardLines != null ? seq[c.shardLines] : null;
            d.shard = c.shard;
            EditorUtility.SetDirty(d);
            chapters[(int)c.c] = d;
        }
    }

    // ================================================================ animation
    private static void SetupAnimators()
    {
        // Boss phase-change roar, slowed down to feel heavy
        var guardian = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animation/Guardian.controller");
        foreach (var s in guardian.layers[0].stateMachine.states)
            if (s.state.name == "Roar") s.state.speed = 0.6f;
        EditorUtility.SetDirty(guardian);
    }

    private static void SetupPlayerPrefab()
    {
        EditPrefab("Assets/_Project/Prefabs/Player.prefab", root =>
        {
            // Stances start locked: the story hands them out
            var pe = root.GetComponent<PlayerElements>();
            var so = new SerializedObject(pe);
            var unlocked = so.FindProperty("unlocked");
            for (int i = 0; i < unlocked.arraySize; i++)
                unlocked.GetArrayElementAtIndex(i).boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            var poses = GetOrAdd<ProceduralPoses>(root);
            Set(poses, "motor", root.GetComponent<PlayerMotor>());
            Set(poses, "hips", FindDeep(root.transform, "hips"));
            Set(poses, "head", FindDeep(root.transform, "head"));
        });
    }

    // ================================================================ world
    private static void RebuildRoot(string name)
    {
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);
        storyRoot = new GameObject(name).transform;
    }

    // Each chapter's area gets its own neon colour and two section lights
    private static void RelightSections()
    {
        var violet = EmissiveLit("Neon_Violet", Hex("#9B5CFF"), 3.5f);
        var yellow = EmissiveLit("Neon_Yellow", ElementSetup.Yellow, 3.5f);
        foreach (Transform strip in SceneObject("Level/NeonAccents/WallStrips").transform)
        {
            Vector3 p = strip.position;
            var r = strip.GetComponent<Renderer>();
            if (p.z > 12f && Mathf.Abs(p.x) < 12f) r.sharedMaterial = NeonSetup.NeonMagenta;   // Sanctum
            else if (p.x < -12f && p.z >= 8f) r.sharedMaterial = yellow;                    // Storm Spire
            else if (p.x < -12f) r.sharedMaterial = NeonSetup.NeonOrange;                   // Ember Halls
            else if (p.x > 12f) r.sharedMaterial = NeonSetup.NeonCyan;                      // Frost Vault
            else r.sharedMaterial = violet;                                                 // Entry + hub
        }

        var lights = Child(storyRoot, "SectionLights");
        PointLight("Ember_1", lights, new Vector3(-20f, 4f, -5f), Orange, 12f, 2.2f);
        PointLight("Ember_2", lights, new Vector3(-24f, 4f, 4f), Orange, 10f, 1.8f);
        PointLight("Frost_1", lights, new Vector3(20f, 4f, -5f), Cyan, 12f, 2.2f);
        PointLight("Frost_2", lights, new Vector3(24f, 4f, 4f), Cyan, 10f, 1.8f);
        PointLight("Storm_1", lights, new Vector3(-22f, 4f, 12f), ElementSetup.Yellow, 10f, 2f);
        PointLight("Storm_2", lights, new Vector3(-20f, 4f, 18f), ElementSetup.Yellow, 9f, 1.6f);
    }

    // Frost Vault holds Frost skeletons; the Storm Spire gets Volt ones
    private static void RebalanceEnemies()
    {
        var frost = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton_Frost.prefab");
        var volt = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton_Volt.prefab");
        Replace("Skeleton_East_B", frost);
        Replace("Skeleton_NW", volt);

        var template = SceneObject("--- Gameplay ---/Enemies/Skeleton_NW");
        var parent = template.transform.parent;
        foreach (var (name, pos, yaw) in new[]
                 {
                     ("Skeleton_Storm_A", new Vector3(-25f, 0.05f, 12f), 90f),
                     ("Skeleton_Storm_B", new Vector3(-18f, 0.05f, 13f), 270f),
                 })
        {
            if (parent.Find(name) != null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(volt, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var src = new SerializedObject(template.GetComponent<EnemyBrain>());
            var dst = new SerializedObject(go.GetComponent<EnemyBrain>());
            foreach (var f in new[] { "playerHealth", "tokens" })
                dst.FindProperty(f).objectReferenceValue = src.FindProperty(f).objectReferenceValue;
            dst.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void Replace(string name, GameObject variant)
    {
        var go = GameObject.Find("--- Gameplay ---/Enemies/" + name);
        if (go == null || PrefabUtility.GetCorrespondingObjectFromSource(go) == variant) return;
        PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, variant, new PrefabReplacingSettings
        {
            logInfo = false,
            objectMatchMode = ObjectMatchMode.ByHierarchy,
            prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
        }, InteractionMode.AutomatedAction);
        go.name = name;
    }

    private static Health Guard(string name) =>
        SceneObject("--- Gameplay ---/Enemies/" + name).GetComponent<Health>();

    // Floating Shard crystals above the three altars, each guarded
    private static ShardPickup[] CreateShards()
    {
        var key = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Key_Old.asset");
        var oldKey = GameObject.Find("--- Gameplay ---/Items/Pickup_Key");
        if (oldKey != null) Object.DestroyImmediate(oldKey);   // the Ember Shard frees the key now

        var parent = Child(storyRoot, "Shards");
        return new[]
        {
            Shard(parent, "Shard_Ember", "shard_fire", ElementSetup.Fire, "Altar_West", key,
                  new[] { Guard("Skeleton_West_A"), Guard("Skeleton_West_B") }),
            Shard(parent, "Shard_Frost", "shard_ice", ElementSetup.Ice, "Altar_East", null,
                  new[] { Guard("Skeleton_East_A"), Guard("Skeleton_East_B") }),
            Shard(parent, "Shard_Storm", "shard_lightning", ElementSetup.Lightning, "Altar_NorthWest", null,
                  new[] { Guard("Skeleton_NW"), Guard("Skeleton_Storm_A"), Guard("Skeleton_Storm_B") }),
        };
    }

    private static ShardPickup Shard(Transform parent, string name, string saveId, ElementDefinition e,
                                     string altarName, ItemData grant, Health[] guards)
    {
        var altar = SceneObject("--- Gameplay ---/Altars/" + altarName).GetComponent<Altar>();
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = altar.transform.position;
        root.layer = LayerMask.NameToLayer("Interactable");
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.6f, 0f);
        box.size = new Vector3(1.6f, 3.2f, 1.6f);

        var crystal = new GameObject("Crystal").transform;
        crystal.SetParent(root.transform, false);
        crystal.localPosition = new Vector3(0f, 2.3f, 0f);
        var gem = NeonPrimitive(PrimitiveType.Cube, "Gem", crystal, e.neonMaterial).transform;
        gem.localRotation = Quaternion.Euler(45f, 0f, 45f);
        gem.localScale = new Vector3(0.38f, 0.38f, 0.38f);
        crystal.localScale = new Vector3(1f, 1.7f, 1f);
        var l = PointLight("Glow", crystal, crystal.position, e.color, 4f, 2.5f);
        l.lightmapBakeType = LightmapBakeType.Realtime;
        Aura(crystal, e.color);

        var id = root.AddComponent<SaveableId>();
        SetId(id, saveId);
        var pickup = root.AddComponent<ShardPickup>();
        Set(pickup, "element", e);
        Set(pickup, "altar", altar);
        Set(pickup, "crystal", crystal);
        Set(pickup, "grantItem", grant);
        var lockC = root.AddComponent<EncounterLock>();
        SetArray(lockC, "guards", guards);
        return pickup;
    }

    // Soft rising sparks
    private static void Aura(Transform parent, Color color)
    {
        var go = new GameObject("Aura");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1.4f;
        main.startSpeed = 0.35f;
        main.startSize = 0.08f;
        main.startColor = color;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 14f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Additive.mat");
    }

    private static void SetId(SaveableId id, string value)
    {
        var so = new SerializedObject(id);
        so.FindProperty("id").stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Altars wake only through their Shard; the lever needs the Frost Shard
    private static void LockWorld()
    {
        foreach (var (altar, element) in new[]
                 {
                     ("Altar_West", Element.Fire), ("Altar_East", Element.Ice),
                     ("Altar_NorthWest", Element.Lightning),
                 })
        {
            var go = SceneObject("--- Gameplay ---/Altars/" + altar);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            var l = GetOrAdd<ShardLock>(go);
            SetEnumField(l, "requiredShard", element);
            Set(l, "prompt", "Claim the Shard");
            SetBool(l, "hidePrompt", true);
        }
        var lever = SceneObject("--- Gameplay ---/Lever");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(lever);
        var ll = GetOrAdd<ShardLock>(lever);
        SetEnumField(ll, "requiredShard", Element.Ice);
        Set(ll, "prompt", "Frozen solid. The Frost Shard could thaw it");
        SetBool(ll, "hidePrompt", false);
    }

    private static Transform[] CreateTriggers()
    {
        var parent = Child(storyRoot, "ChapterTriggers");
        return new[]
        {
            Trigger(parent, "Trigger_EmberHalls", StoryChapter.EmberHalls, new Vector3(-14f, 2f, 0f), new Vector3(2f, 4f, 16f)),
            Trigger(parent, "Trigger_FrostVault", StoryChapter.FrostVault, new Vector3(14f, 2f, 0f), new Vector3(2f, 4f, 16f)),
            Trigger(parent, "Trigger_StormSpire", StoryChapter.StormSpire, new Vector3(-22f, 2f, 10f), new Vector3(12f, 4f, 2f)),
        };
    }

    private static Transform Trigger(Transform parent, string name, StoryChapter c, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        var t = go.AddComponent<ChapterTrigger>();
        SetEnumField(t, "chapter", c);
        return go.transform;
    }

    // Five glowing data-log tablets, one prefab
    private static void CreateLogs()
    {
        var parent = Child(storyRoot, "DataLogs");
        string prefabPath = PrefabDir + "/DataLog.prefab";
        var mat = EmissiveLit("Neon_DataLog", Hex("#B6FF2B"), 2.5f, 0.4f);
        var sound = AssetDatabase.LoadAssetAtPath<SoundData>("Assets/_Project/Data/SFX_Pickup.asset");

        var proto = new GameObject("DataLog");
        proto.layer = LayerMask.NameToLayer("Interactable");
        var box = proto.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1f, 0f);
        box.size = new Vector3(1.2f, 2f, 1.2f);
        var tablet = new GameObject("Tablet").transform;
        tablet.SetParent(proto.transform, false);
        tablet.localPosition = new Vector3(0f, 1.2f, 0f);
        var slab = NeonPrimitive(PrimitiveType.Cube, "Slab", tablet, mat).transform;
        slab.localScale = new Vector3(0.45f, 0.62f, 0.06f);
        var glow = PointLight("Glow", tablet, tablet.position, Hex("#B6FF2B"), 3f, 1.2f);
        glow.lightmapBakeType = LightmapBakeType.Realtime;
        var spin = tablet.gameObject.AddComponent<Spinner>();
        var spinSo = new SerializedObject(spin);
        spinSo.FindProperty("speed").vector3Value = new Vector3(0f, 45f, 0f);
        spinSo.ApplyModifiedPropertiesWithoutUndo();
        proto.AddComponent<SaveableId>();
        var log = proto.AddComponent<LoreLog>();
        Set(log, "tablet", tablet);
        Set(log, "readSound", sound);
        var prefab = PrefabUtility.SaveAsPrefabAsset(proto, prefabPath);
        Object.DestroyImmediate(proto);

        foreach (var (id, title, text, pos) in StoryContent.Logs)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "DataLog_" + id;
            Vector3 p = pos;
            if (NavMesh.SamplePosition(pos, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
            go.transform.position = new Vector3(p.x, 0f, p.z);
            SetId(go.GetComponent<SaveableId>(), id);
            var l = go.GetComponent<LoreLog>();
            Set(l, "logId", id);
            Set(l, "title", title);
            Set(l, "text", text);
        }
    }

    // ECHO: a holographic orb with two neon rings, a glow and sparkles
    private static void CreateEcho()
    {
        string prefabPath = PrefabDir + "/ECHO.prefab";
        var coreMat = EmissiveLit("M_EchoCore", EchoColor, 3f, 0.6f);
        var lineMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Bolt.mat");
        var rim = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_NeonRim.mat");

        var root = new GameObject("ECHO");
        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        var core = NeonPrimitive(PrimitiveType.Sphere, "Core", visual, coreMat);
        core.transform.localScale = Vector3.one * 0.3f;
        core.GetComponent<Renderer>().sharedMaterials = new[] { coreMat, rim };
        var rings = new[] { Ring(visual, "RingA", 0.34f, lineMat, Vector3.zero),
                            Ring(visual, "RingB", 0.42f, lineMat, new Vector3(90f, 0f, 30f)) };
        var light = PointLight("Glow", visual, visual.position, EchoColor, 3f, 1.5f);
        light.lightmapBakeType = LightmapBakeType.Realtime;
        Aura(visual, EchoColor);

        var guideGo = new GameObject("Guide");
        guideGo.transform.SetParent(root.transform, false);
        var guide = guideGo.AddComponent<LineRenderer>();
        guide.positionCount = 2;
        guide.useWorldSpace = true;
        guide.sharedMaterial = lineMat;
        guide.widthCurve = AnimationCurve.Linear(0f, 0.05f, 1f, 0f);
        guide.shadowCastingMode = ShadowCastingMode.Off;

        var ec = root.AddComponent<EchoCompanion>();
        Set(ec, "visual", visual);
        Set(ec, "core", core.GetComponent<Renderer>());
        SetArray(ec, "rings", rings);
        Set(ec, "glow", light);
        Set(ec, "guide", guide);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabPath, InteractionMode.AutomatedAction);
        root.transform.SetParent(storyRoot, true);
        root.transform.position = player.transform.position + new Vector3(0.9f, 1.9f, -0.5f);
        Set(ec, "player", player.transform);
        echo = ec;

        var poses = player.GetComponent<ProceduralPoses>();
        Set(poses, "echo", root.transform);
    }

    private static Transform Ring(Transform parent, string name, float radius, Material mat, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(euler);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        const int n = 40;
        lr.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }
        lr.widthMultiplier = 0.018f;
        lr.sharedMaterial = mat;
        lr.startColor = lr.endColor = EchoColor;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        return go.transform;
    }

    // ================================================================ UI
    private struct Ui { public DialogueView dialogueView; public CreditsRoll credits; }

    private static Ui CreateUi()
    {
        var uiRoot = SceneObject("--- UI ---").transform;
        var hud = uiRoot.Find("HUD");
        hudGroup = GetOrAdd<CanvasGroup>(hud.gameObject);
        hudGroup.blocksRaycasts = true;

        var old = uiRoot.Find("CinematicUI");
        // keep the title card: move it back to the HUD before rebuilding
        if (old != null)
        {
            var tc = old.Find("TitleCard");
            if (tc != null) tc.SetParent(hud, false);
            Object.DestroyImmediate(old.gameObject);
        }

        var canvasGo = new GameObject("CinematicUI", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler));
        canvasGo.transform.SetParent(uiRoot, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var hudScaler = hud.GetComponent<CanvasScaler>();
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = hudScaler.uiScaleMode;
        scaler.referenceResolution = hudScaler.referenceResolution;
        scaler.matchWidthOrHeight = hudScaler.matchWidthOrHeight;
        cinematicUI = (RectTransform)canvasGo.transform;

        // Letterbox bars and the skip hint
        letterTop = Bar("LetterboxTop", new Vector2(0f, 1f));
        letterBottom = Bar("LetterboxBottom", new Vector2(0f, 0f));
        var skip = NeonSetup.Label(cinematicUI, "SkipHint", font, 22f, new Color(1f, 1f, 1f, 0.7f), Vector2.zero);
        skip.text = "ESC / START   SKIP";
        skip.alignment = TextAlignmentOptions.Right;
        skip.rectTransform.anchorMin = skip.rectTransform.anchorMax = new Vector2(1f, 0f);
        skip.rectTransform.pivot = new Vector2(1f, 0f);
        skip.rectTransform.sizeDelta = new Vector2(420f, 30f);
        skip.rectTransform.anchoredPosition = new Vector2(-40f, 36f);
        skipHint = skip.gameObject.AddComponent<CanvasGroup>();
        skipHint.alpha = 0f;

        // Title card lives above the letterbox
        var title = hud.Find("TitleCard");
        if (title != null)
        {
            title.SetParent(cinematicUI, false);
            var show = title.GetComponent<ShowTitleOnStart>();
            if (show != null) Object.DestroyImmediate(show);   // the story shows titles now
            // sit above the dialogue box, which opens with most chapter titles
            ((RectTransform)title.Find("Title")).anchoredPosition = new Vector2(0f, 170f);
            ((RectTransform)title.Find("Subtitle")).anchoredPosition = new Vector2(0f, 60f);
        }
        BossBarAtTop(hud);

        var ui = new Ui { dialogueView = DialogueBox(), credits = Credits() };
        ObjectivePanel(hud);
        PauseAdditions(hud);
        return ui;
    }

    // Top centre, between Kael's health and the objective: at the bottom its
    // name and weakness labels ran into the stance name
    private static void BossBarAtTop(Transform hud)
    {
        var bar = (RectTransform)hud.Find("BossBar");
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.sizeDelta = new Vector2(760f, 30f);
        bar.anchoredPosition = new Vector2(0f, -84f);
    }

    private static RectTransform Bar(string name, Vector2 anchorY)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).transform as RectTransform;
        rt.SetParent(cinematicUI, false);
        rt.anchorMin = new Vector2(0f, anchorY.y);
        rt.anchorMax = new Vector2(1f, anchorY.y);
        rt.pivot = new Vector2(0.5f, anchorY.y);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        var img = rt.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        return rt;
    }

    private static DialogueView DialogueBox()
    {
        var box = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image), typeof(CanvasGroup))
            .transform as RectTransform;
        box.SetParent(cinematicUI, false);
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
        box.pivot = new Vector2(0.5f, 0f);
        box.sizeDelta = new Vector2(1240f, 190f);
        box.anchoredPosition = new Vector2(0f, 200f);
        var bg = box.GetComponent<Image>();
        bg.color = new Color(0.02f, 0.01f, 0.07f, 0.92f);
        bg.raycastTarget = false;
        NeonSetup.Frame(bg, EchoColor, 2f);

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        accent.SetParent(box, false);
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.sizeDelta = new Vector2(8f, 0f);

        var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image)).transform as RectTransform;
        portrait.SetParent(box, false);
        portrait.anchorMin = portrait.anchorMax = new Vector2(0f, 0.5f);
        portrait.sizeDelta = new Vector2(58f, 58f);
        portrait.anchoredPosition = new Vector2(62f, 10f);
        portrait.localRotation = Quaternion.Euler(0f, 0f, 45f);

        var name = Text(box, "Speaker", 26f, new Vector2(120f, -22f), new Vector2(700f, 34f));
        name.fontStyle = FontStyles.Bold;
        name.characterSpacing = 10f;
        var body = Text(box, "Body", 29f, new Vector2(120f, -62f), new Vector2(1060f, 110f));
        body.textWrappingMode = TextWrappingModes.Normal;
        body.color = new Color(0.92f, 0.97f, 1f);
        var hint = Text(box, "Continue", 22f, Vector2.zero, new Vector2(160f, 30f));
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(1f, 0f);
        hint.rectTransform.pivot = new Vector2(1f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(-24f, 14f);
        hint.alignment = TextAlignmentOptions.Right;
        hint.text = "E / A  >";
        hint.color = EchoColor;

        var view = box.gameObject.AddComponent<DialogueView>();
        Set(view, "group", box.GetComponent<CanvasGroup>());
        Set(view, "speakerName", name);
        Set(view, "portrait", portrait.GetComponent<Image>());
        Set(view, "accent", accent.GetComponent<Image>());
        Set(view, "body", body);
        Set(view, "continueHint", hint);
        return view;
    }

    // Top-left aligned text inside a parent
    private static TextMeshProUGUI Text(RectTransform parent, string name, float size, Vector2 pos, Vector2 sizeDelta)
    {
        var t = NeonSetup.Label(parent, name, font, size, Color.white, Vector2.zero);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        t.alignment = TextAlignmentOptions.TopLeft;
        return t;
    }

    private static CreditsRoll Credits()
    {
        var panel = new GameObject("Credits", typeof(RectTransform), typeof(Image), typeof(CanvasGroup))
            .transform as RectTransform;
        panel.SetParent(cinematicUI, false);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.01f, 0f, 0.03f, 0.95f);

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).transform as RectTransform;
        viewport.SetParent(panel, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;

        var text = NeonSetup.Label(viewport, "Content", font, 38f, Color.white, Vector2.zero);
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(1400f, 100f);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.text = StoryContent.Credits;
        text.lineSpacing = 12f;
        var fitter = text.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var roll = panel.gameObject.AddComponent<CreditsRoll>();
        Set(roll, "group", panel.GetComponent<CanvasGroup>());
        Set(roll, "content", rt);
        return roll;
    }

    private static void ObjectivePanel(Transform hud)
    {
        var panel = hud.Find("Objective");
        // top-left, under health / dash charges / Chrono Meter
        var rt = (RectTransform)panel;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40f, -196f);
        var oldView = panel.GetComponent<ObjectiveView>();
        if (oldView != null) oldView.enabled = false;   // the story drives the objective now
        var text = panel.Find("Text").GetComponent<TMP_Text>();
        text.enableAutoSizing = true;   // long objectives shrink instead of overflowing
        text.fontSizeMin = 16f;
        text.fontSizeMax = 30f;
        text.textWrappingMode = TextWrappingModes.Normal;
        var view = GetOrAdd<StoryObjectiveView>(panel.gameObject);
        Set(view, "group", GetOrAdd<CanvasGroup>(panel.gameObject));
        Set(view, "label", panel.Find("Text").GetComponent<TMP_Text>());
    }

    private static void PauseAdditions(Transform hud)
    {
        var pausePanel = hud.Find("PausePanel");
        var pauseMenu = SceneObject("--- UI ---").GetComponent<PauseMenu>();
        var quit = pausePanel.Find("Quit");

        var oldButton = pausePanel.Find("Main Menu");
        if (oldButton != null) Object.DestroyImmediate(oldButton.gameObject);
        var mm = Object.Instantiate(quit.gameObject, pausePanel);
        mm.name = "Main Menu";
        var mmRt = (RectTransform)mm.transform;
        var quitRt = (RectTransform)quit;
        mmRt.anchoredPosition = quitRt.anchoredPosition - new Vector2(0f, quitRt.sizeDelta.y + 16f);
        mm.GetComponentInChildren<TMP_Text>().text = "MAIN MENU";
        var button = mm.GetComponent<Button>();
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, pauseMenu.MainMenu);

        var oldLogs = pausePanel.Find("LogsCounter");
        if (oldLogs != null) Object.DestroyImmediate(oldLogs.gameObject);
        var logs = NeonSetup.Label((RectTransform)pausePanel, "LogsCounter", font, 28f, Hex("#B6FF2B"),
            mmRt.anchoredPosition - new Vector2(0f, mmRt.sizeDelta.y + 20f));
        logs.rectTransform.anchorMin = logs.rectTransform.anchorMax = mmRt.anchorMin;
        logs.rectTransform.sizeDelta = new Vector2(600f, 40f);
        var counter = logs.gameObject.AddComponent<LogsCounterView>();
        Set(counter, "label", logs);
    }

    // ================================================================ systems
    private static DialogueRunner CreateDialogueRunner(DialogueView view)
    {
        var go = new GameObject("DialogueRunner");
        go.transform.SetParent(storyRoot, false);
        var runner = go.AddComponent<DialogueRunner>();
        Set(runner, "view", view);
        Set(runner, "playerInput", player.GetComponent<PlayerInputReader>());

        var styles = new[]
        {
            (Speaker.Kael, "KAEL", Cyan, ElementSetup.Sound("SFX_Blip_Kael", 0.18f, new Vector2(0.85f, 0.95f), "sfx_pickup")),
            (Speaker.Echo, "ECHO", EchoColor, ElementSetup.Sound("SFX_Blip_Echo", 0.16f, new Vector2(1.6f, 1.8f), "sfx_pickup")),
            (Speaker.HollowKing, "THE HOLLOW KING", KingColor, ElementSetup.Sound("SFX_Blip_King", 0.22f, new Vector2(0.45f, 0.55f), "sfx_pickup")),
            (Speaker.DataLog, "DATA-LOG", Hex("#B6FF2B"), ElementSetup.Sound("SFX_Blip_Log", 0.12f, new Vector2(2f, 2.2f), "sfx_pickup")),
            (Speaker.Unknown, "???", Hex("#9B5CFF"), ElementSetup.Sound("SFX_Blip_Unknown", 0.15f, new Vector2(0.7f, 0.75f), "sfx_pickup")),
        };
        var so = new SerializedObject(runner);
        var list = so.FindProperty("speakers");
        list.arraySize = styles.Length;
        for (int i = 0; i < styles.Length; i++)
        {
            var el = list.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("speaker").enumValueIndex = (int)styles[i].Item1;
            el.FindPropertyRelative("displayName").stringValue = styles[i].Item2;
            el.FindPropertyRelative("color").colorValue = styles[i].Item3;
            el.FindPropertyRelative("blip").objectReferenceValue = styles[i].Item4;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return runner;
    }

    private static DawnTransition CreateDawn()
    {
        var profile = LoadOrCreateAsset<VolumeProfile>($"{DataDir}/PostFX_Dawn.asset");
        if (!profile.TryGet(out ColorAdjustments ca))
        {
            ca = profile.Add<ColorAdjustments>(true);
            AssetDatabase.AddObjectToAsset(ca, profile);
        }
        ca.colorFilter.Override(new Color(1.12f, 0.96f, 0.84f));
        ca.saturation.Override(15f);
        ca.postExposure.Override(0.35f);
        EditorUtility.SetDirty(profile);

        var volGo = new GameObject("DawnVolume");
        volGo.transform.SetParent(storyRoot, false);
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 12f;
        vol.weight = 0f;
        vol.sharedProfile = profile;

        var sky = FromShader("SKY_Dawn", "ChronoBlade/GradientSky");
        sky.SetColor("_Top", new Color(0.35f, 0.55f, 0.95f));
        sky.SetColor("_Bottom", new Color(1f, 0.72f, 0.5f));
        sky.SetColor("_Horizon", new Color(1.2f, 0.55f, 0.3f));

        var go = new GameObject("Dawn");
        go.transform.SetParent(storyRoot, false);
        var d = go.AddComponent<DawnTransition>();
        Set(d, "sun", SceneObject("Directional Light").GetComponent<Light>());
        Set(d, "dawnVolume", vol);
        Set(d, "dawnSky", sky);
        return d;
    }

    // ================================================================ cutscenes
    private struct Cutscenes
    {
        public CutscenePlayer intro, shard, boss, ending;
        public Transform shardRig;
        public CutsceneActions shardActions, endingActions;
    }

    private static Transform cineRoot;
    private static CinemachineBrain brain;

    private static Cutscenes CreateCutscenes()
    {
        var old = GameObject.Find("--- Cinematics ---");
        if (old != null) Object.DestroyImmediate(old);
        cineRoot = new GameObject("--- Cinematics ---").transform;
        EnsureFolder(TimelineDir);
        brain = SceneObject("Main Camera").GetComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f);

        var c = new Cutscenes();
        c.intro = BuildIntro();
        c.shard = BuildShard(out c.shardRig, out c.shardActions);
        c.boss = BuildBoss();
        c.ending = BuildEnding(out c.endingActions);
        return c;
    }

    private class Builder
    {
        public TimelineAsset timeline;
        public PlayableDirector director;
        public SignalReceiver receiver;
        public CutsceneActions actions;
        public CutscenePlayer player;
        public CinemachineTrack cmTrack;
        public SignalTrack signals;
        public Transform root;
    }

    private static Builder NewCutscene(string name, double duration, Transform parent = null)
    {
        string path = $"{TimelineDir}/TL_{name}.playable";
        AssetDatabase.DeleteAsset(path);
        var tl = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(tl, path);
        tl.durationMode = TimelineAsset.DurationMode.FixedLength;
        tl.fixedDuration = duration;

        var go = new GameObject("Cutscene_" + name);
        go.transform.SetParent(parent != null ? parent : cineRoot, false);
        var b = new Builder
        {
            timeline = tl,
            root = go.transform,
            director = go.AddComponent<PlayableDirector>(),
            receiver = go.AddComponent<SignalReceiver>(),
            actions = go.AddComponent<CutsceneActions>(),
        };
        b.director.playableAsset = tl;
        b.director.playOnAwake = false;
        b.director.extrapolationMode = DirectorWrapMode.None;
        b.player = go.AddComponent<CutscenePlayer>();
        Set(b.player, "director", b.director);
        Set(b.player, "playerInput", player.GetComponent<PlayerInputReader>());
        Set(b.player, "motor", player.GetComponent<PlayerMotor>());
        Set(b.player, "hud", hudGroup);
        Set(b.player, "letterboxTop", letterTop);
        Set(b.player, "letterboxBottom", letterBottom);
        Set(b.player, "skipHint", skipHint);
        Set(b.player, "orbit", SceneObject("FreeLook Camera").GetComponent<CinemachineOrbitalFollow>());
        Set(b.actions, "echo", echo);
        Set(b.actions, "dawn", dawn);
        Set(b.actions, "burstVfx", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/VFX_StanceRing.prefab"));
        Set(b.actions, "burstSound", AssetDatabase.LoadAssetAtPath<SoundData>("Assets/_Project/Data/SFX_Altar.asset"));

        b.cmTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras");
        b.director.SetGenericBinding(b.cmTrack, brain);
        b.signals = tl.CreateTrack<SignalTrack>(null, "Signals");
        b.director.SetGenericBinding(b.signals, b.receiver);
        return b;
    }

    private static CinemachineCamera Cam(Builder b, string name, Vector3 pos, Vector3 lookAt, float fov,
                                         bool local = false)
    {
        var go = new GameObject("Cam_" + name);
        go.transform.SetParent(b.root, false);
        var cam = go.AddComponent<CinemachineCamera>();
        cam.Priority = -1;   // never live unless a Timeline shot asks for it
        var lens = cam.Lens;
        lens.FieldOfView = fov;
        cam.Lens = lens;
        if (local)
        {
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.LookRotation(lookAt - pos);
        }
        else go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos));
        return cam;
    }

    private static void Shot(Builder b, CinemachineCamera cam, double start, double duration)
    {
        var clip = b.cmTrack.CreateClip<CinemachineShot>();
        clip.start = start;
        clip.duration = duration;
        clip.displayName = cam.name;
        var shot = (CinemachineShot)clip.asset;
        shot.VirtualCamera.exposedName = GUID.Generate().ToString();
        b.director.SetReferenceValue(shot.VirtualCamera.exposedName, cam);
    }

    private static void Signal(Builder b, string name, double time, Action<UnityEvent> wire)
    {
        string path = $"{TimelineDir}/Signals/SIG_{name}.signal";
        EnsureFolder($"{TimelineDir}/Signals");
        var asset = AssetDatabase.LoadAssetAtPath<SignalAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<SignalAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        var emitter = b.signals.CreateMarker<SignalEmitter>(time);
        emitter.asset = asset;
        emitter.emitOnce = true;
        emitter.retroactive = false;
        var evt = new UnityEvent();
        wire(evt);
        b.receiver.AddReaction(asset, evt);
    }

    private static void Dialogue(Builder b, string name, double time, string seqName) =>
        Signal(b, name, time, e => UnityEventTools.AddObjectPersistentListener<DialogueSequence>(
            e, b.actions.PlayDialogue, seq[seqName]));

    private static void Title(Builder b, string name, double time, string text) =>
        Signal(b, name, time, e => UnityEventTools.AddStringPersistentListener(e, b.actions.ShowTitle, text));

    private static void Call(Builder b, string name, double time, UnityAction action) =>
        Signal(b, name, time, e => UnityEventTools.AddPersistentListener(e, action));

    private static Light BurstLight(Builder b, Vector3 localPos)
    {
        var l = PointLight("BurstLight", b.root, Vector3.zero, Color.white, 14f, 0f);
        l.transform.localPosition = localPos;
        l.lightmapBakeType = LightmapBakeType.Realtime;
        l.enabled = false;
        Set(b.actions, "burstLight", l);
        return l;
    }

    // 1. Flyover of the neon ruins -> Kael wakes -> ECHO appears -> title
    private static CutscenePlayer BuildIntro()
    {
        var b = NewCutscene("Intro", 25.0);
        Vector3 kael = SceneObject("--- Gameplay ---/StartPoint").transform.position;
        Shot(b, Cam(b, "Intro_Sanctum", new Vector3(0f, 16f, 40f), new Vector3(0f, 2f, 10f), 50f), 0, 6.5);
        Shot(b, Cam(b, "Intro_West", new Vector3(-30f, 11f, -2f), new Vector3(-2f, 1f, -8f), 50f), 5.0, 6.5);
        Shot(b, Cam(b, "Intro_Kael", kael + new Vector3(3.4f, 1.7f, 4.6f), kael + new Vector3(0f, 0.5f, 0f), 42f), 10.0, 7.5);
        Shot(b, Cam(b, "Intro_Shoulder", kael + new Vector3(-0.9f, 1.9f, -4.2f), kael + new Vector3(0.6f, 1.6f, 3f), 45f), 16.0, 9.0);

        // Kael lies in the rubble, then stands up (KayKit Lie_Idle / Lie_StandUp)
        var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/KayKit/Characters/Knight.fbx")
            .OfType<AnimationClip>().ToDictionary(c => c.name);
        var anim = b.timeline.CreateTrack<AnimationTrack>(null, "Kael");
        anim.trackOffset = TrackOffset.ApplySceneOffsets;
        b.director.SetGenericBinding(anim, player.GetComponent<Animator>());
        var lie = anim.CreateClip(clips["Lie_Idle"]);
        lie.start = 0;
        lie.duration = 12.5;
        var stand = anim.CreateClip(clips["Lie_StandUp"]);
        stand.start = 12.5;
        stand.duration = clips["Lie_StandUp"].length;
        stand.easeInDuration = 0.3;

        Dialogue(b, "Intro_Wake", 7.5, "DLG_Intro_Wake");
        Call(b, "Intro_EchoAppear", 13.0, b.actions.EchoAppear);
        Dialogue(b, "Intro_Echo", 13.6, "DLG_Intro_Echo");
        Title(b, "Intro_Title", 22.0, "CHRONOBLADE|NEON RUINS");
        return b.player;
    }

    // 2. Shard claimed: close-up, burst, title. One rig, moved to each Shard.
    private static CutscenePlayer BuildShard(out Transform rig, out CutsceneActions actions)
    {
        var rigGo = new GameObject("ShardRig");
        rigGo.transform.SetParent(cineRoot, false);
        rig = rigGo.transform;
        var b = NewCutscene("Shard", 5.5, rig);
        b.root.localPosition = Vector3.zero;
        Shot(b, Cam(b, "Shard_Close", new Vector3(0f, 0.1f, 2.6f), Vector3.zero, 35f, true), 0, 3.2);
        Shot(b, Cam(b, "Shard_Wide", new Vector3(2.8f, 0.2f, 4.8f), new Vector3(0f, -1f, 2.4f), 45f, true), 2.6, 2.9);
        BurstLight(b, Vector3.zero);
        Call(b, "Shard_Burst", 1.4, b.actions.Burst);
        Call(b, "Shard_Title", 2.0, b.actions.ShardTitle);
        actions = b.actions;
        return b.player;
    }

    // 3. The Hollow King revealed, with a name card
    private static CutscenePlayer BuildBoss()
    {
        var b = NewCutscene("BossIntro", 11.0);
        Shot(b, Cam(b, "Boss_Low", new Vector3(6f, 1.2f, 15f), new Vector3(0f, 2.5f, 26f), 45f), 0, 5.0);
        Shot(b, Cam(b, "Boss_Face", new Vector3(0f, 3.4f, 21.5f), new Vector3(0f, 3.2f, 26f), 35f), 4.3, 4.2);
        Shot(b, Cam(b, "Boss_Wide", new Vector3(-4f, 5f, 12f), new Vector3(0f, 2f, 22f), 50f), 7.8, 3.2);
        Dialogue(b, "Boss_Lines", 0.3, "DLG_Boss_Intro");
        Title(b, "Boss_Name", 5.0, "THE HOLLOW KING|tyrant of the frozen moment");
        return b.player;
    }

    // 4. The Core rebuilds, dawn breaks, ECHO says goodbye
    private static CutscenePlayer BuildEnding(out CutsceneActions actions)
    {
        var b = NewCutscene("Ending", 22.0);
        Shot(b, Cam(b, "End_Core", new Vector3(0f, 2f, 14f), new Vector3(0f, 3f, 25f), 45f), 0, 7.5);
        Shot(b, Cam(b, "End_Sky", new Vector3(8f, 2f, 18f), new Vector3(0f, 9f, 30f), 55f), 6.5, 7.0);
        Shot(b, Cam(b, "End_Farewell", new Vector3(-6f, 4f, 16f), new Vector3(0f, 1.5f, 22f), 45f), 12.5, 9.5);
        BurstLight(b, new Vector3(0f, 3f, 24f));
        Call(b, "End_Burst", 0.5, b.actions.Burst);
        Dialogue(b, "End_Lines", 1.0, "DLG_Ending");
        Call(b, "End_Dawn", 3.0, b.actions.BeginDawn);
        Call(b, "End_Farewell", 16.0, b.actions.EchoFarewell);
        Dialogue(b, "End_Epilogue", 20.0, "DLG_Epilogue");
        actions = b.actions;
        return b.player;
    }

    // ================================================================ director
    private static void CreateStoryDirector(ShardPickup[] shards, Transform[] triggers, Cutscenes c)
    {
        var go = new GameObject("StoryDirector");
        go.transform.SetParent(storyRoot, false);
        var id = go.AddComponent<SaveableId>();
        SetId(id, "story");   // SaveMigrations.FromV3 writes "story/StoryDirector"
        var d = go.AddComponent<StoryDirector>();

        SetArray(d, "chapters", chapters);
        var boss = SceneObject("--- Gameplay ---/Enemies/Guardian");
        SetArray(d, "chapterTargets", new[]
        {
            triggers[0], shards[0].transform, shards[1].transform, shards[2].transform, boss.transform, null,
        });
        SetArray(d, "afterShardTargets", new[]
        {
            null, SceneObject("Level/Gates/KeyGate").transform, SceneObject("--- Gameplay ---/Lever").transform,
            SceneObject("Level/Gates/SanctumGate").transform, null, null,
        });
        Set(d, "elements", player.GetComponent<PlayerElements>());
        Set(d, "dodge", player.GetComponent<PerfectDodge>());
        Set(d, "rewind", player.GetComponent<PlayerRewind>());
        Set(d, "playerHealth", player.GetComponent<Health>());
        Set(d, "echo", echo);
        Set(d, "saveSystem", Object.FindAnyObjectByType<SaveSystem>());
        SetArray(d, "shards", shards);
        Set(d, "arena", Object.FindAnyObjectByType<BossArena>());
        Set(d, "boss", boss.GetComponent<BossController>());
        Set(d, "introCutscene", c.intro);
        Set(d, "shardCutscene", c.shard);
        Set(d, "shardRig", c.shardRig);
        Set(d, "shardActions", c.shardActions);
        Set(d, "bossCutscene", c.boss);
        Set(d, "endingCutscene", c.ending);
        Set(d, "endingActions", c.endingActions);
        Set(d, "credits", credits);
        Set(d, "prologueTutorial", seq["DLG_Prologue_Tutorial"]);
        Set(d, "bossPhase2", seq["DLG_Boss_Phase2"]);
        Set(d, "hintLowHealth", seq["DLG_Hint_LowHealth"]);
        Set(d, "hintPerfectDodge", seq["DLG_Hint_Perfect"]);
        Set(d, "hintFirstLog", seq["DLG_Hint_Log"]);
        Set(d, "hintRespawn", seq["DLG_Hint_Respawn"]);
    }

    // ================================================================ main menu
    private static void CreateMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        camGo.transform.SetPositionAndRotation(new Vector3(0f, 3f, -6f), Quaternion.Euler(-4f, 0f, 0f));

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{DataDir}/PostFX_Neon.asset");

        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/SKY_NeonNight.mat");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("#1A0B3D");
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 60f;

        // Backdrop: concentric neon rings turning slowly behind the menu
        var bolt = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Bolt.mat");
        var backdrop = new GameObject("Backdrop").transform;
        backdrop.position = new Vector3(0f, 4f, 22f);
        Color[] colors = { Cyan, Magenta, Hex("#9B5CFF"), Cyan };
        for (int i = 0; i < 4; i++)
        {
            var ring = Ring(backdrop, $"Ring{i}", 5f + i * 2.2f, bolt, new Vector3(90f, 0f, 0f));
            var lr = ring.GetComponent<LineRenderer>();
            lr.widthMultiplier = 0.06f;
            lr.startColor = lr.endColor = colors[i];
            var spin = ring.gameObject.AddComponent<Spinner>();
            var so = new SerializedObject(spin);
            so.FindProperty("speed").vector3Value = new Vector3(0f, (i % 2 == 0 ? 1f : -1f) * (12f + 6f * i), 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var panel = LoadOrCreatePanelSettings();
        var uiGo = new GameObject("MainMenuUI");
        var doc = uiGo.AddComponent<UIDocument>();
        doc.panelSettings = panel;
        doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Toolkit/MainMenu.uxml");
        var controller = uiGo.AddComponent<MainMenuController>();
        Set(controller, "document", doc);

        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    public static PanelSettings LoadOrCreatePanelSettings()
    {
        string path = "Assets/_Project/UI/Toolkit/NeonPanelSettings.asset";
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, path);
        }
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Project/UI/Toolkit/NeonTheme.tss");
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.match = 0.5f;
        EditorUtility.SetDirty(panel);
        return panel;
    }

    // ================================================================ helpers
    private static void SetEnumField(Object target, string field, Enum value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).enumValueIndex = Convert.ToInt32(value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(Object target, string field, bool value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
