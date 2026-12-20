using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static SetupUtil;

// Phase 5.5 (CSC495 course coverage): physics layers and collision matrix,
// difficulty profiles, ScriptableObject event channels, the story point
// system with chapter ranks, the sensor + FSM AI wiring, bone collapse,
// player noise, destructible props and jump pads.
// Run after Phase 5 and before the Chrono Rift setup (which copies Ruins).
public static class CoverageSetup
{
    public const string EventsDir = DataDir + "/Events";
    private const string Ruins = "Assets/_Project/Scenes/Ruins.unity";

    [MenuItem("ChronoBlade/Setup/Phase 5.5 - Course Coverage")]
    public static void Run()
    {
        SetupLayers();
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene(Ruins);

        // assets after OpenScene (it unloads unused assets)
        CreateDifficulties();
        var ev = CreateEvents();
        SetParScores();
        var boneMat = EmissiveLit("M_Bone", Hex("#E8E2D0"), 0.15f, 1f);
        SetupEnemyPrefabs(ev, boneMat);
        SetupPlayerPrefab();

        WireStory(ev);
        BuildScore(ev);
        var crateMat = EmissiveLit("Neon_Crate", Magenta, 2.5f, 0.35f);
        PlaceProps(crateMat);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoBlade Phase 5.5 setup done");
    }

    // ================================================================ physics layers
    // Indices stay (masks are stored by index); 8 and 10 take the syllabus names
    private static readonly (int index, string name)[] Layers =
    {
        (6, "Player"), (7, "Enemy"), (8, "Weapon"), (9, "Interactable"),
        (10, "Environment"), (11, "Debris"), (12, "Trigger"),
    };

    private static void SetupLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        foreach (var (index, name) in Layers) layers.GetArrayElementAtIndex(index).stringValue = name;
        tags.ApplyModifiedPropertiesWithoutUndo();

        int debris = 11, trigger = 12;
        for (int i = 0; i < 32; i++)
        {
            // Debris (breakable chunks, bone pieces): the world and itself only
            bool debrisHits = i == 0 || i == 10 || i == 11;
            Physics.IgnoreLayerCollision(debris, i, !debrisHits);
            // Trigger volumes: only bodies that walk into them
            bool triggerHits = i == 6 || i == 7;
            Physics.IgnoreLayerCollision(trigger, i, !triggerHits);
        }
        // weapons sweep with overlap queries; their colliders never push anything
        Physics.IgnoreLayerCollision(8, 8, true);
        Physics.IgnoreLayerCollision(8, 10, true);
        var dynamics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
        if (dynamics.Length > 0) EditorUtility.SetDirty(dynamics[0]);
        AssetDatabase.SaveAssets();
    }

    // ================================================================ data
    private static void CreateDifficulties()
    {
        // (name, description, health, damage, dodge window, potions, rift health per wave)
        var table = new (string, string, float, float, float, int, float)[]
        {
            ("Easy", "For the story. Enemies have 70% health and hit for 60%. The perfect dodge window is wide (0.3 s). Start with 3 potions.", 0.7f, 0.6f, 0.3f, 3, 0.05f),
            ("Normal", "The intended balance. Perfect dodges need good timing (0.2 s). Start with 2 potions.", 1f, 1f, 0.2f, 2, 0.08f),
            ("Hard", "Enemies have 140% health and hit for 140%. Perfect dodges are tight (0.12 s). Start with 1 potion; Rift waves scale faster.", 1.4f, 1.4f, 0.12f, 1, 0.12f),
        };
        foreach (var (name, desc, hp, dmg, window, potions, perWave) in table)
        {
            var d = LoadOrCreateAsset<DifficultyProfile>($"Assets/_Project/Resources/Difficulty/Difficulty_{name}.asset");
            d.displayName = name;
            d.description = desc;
            d.enemyHealth = hp;
            d.enemyDamage = dmg;
            d.perfectDodgeWindow = window;
            d.startPotions = potions;
            d.riftHealthPerWave = perWave;
            EditorUtility.SetDirty(d);
        }
    }

    public struct Events { public GameEvent killed, shard, log, chapter, wave; }

    private static GameEvent Channel(string name, string note)
    {
        var e = LoadOrCreateAsset<GameEvent>($"{EventsDir}/EVT_{name}.asset");
        e.note = note;
        EditorUtility.SetDirty(e);
        return e;
    }

    public static Events CreateEvents() => new()
    {
        killed = Channel("EnemyKilled", "Raised by RaiseOnDeath on every enemy. Payload: the enemy GameObject."),
        shard = Channel("ShardCollected", "Raised by StoryDirector when a Shard is claimed. Payload: its ElementDefinition."),
        log = Channel("LogCollected", "Raised by StoryDirector when a data-log is read. Payload: StoryDirector."),
        chapter = Channel("ChapterCompleted", "Raised by StoryDirector at each chapter end and after the Hollow King. Payload: the ChapterDefinition."),
        wave = Channel("WaveCleared", "Raised by RiftDirector after each cleared wave. Payload: the WaveDefinition."),
    };

    // Par = an S rank; roughly every enemy killed with some combos and perfect dodges
    private static void SetParScores()
    {
        foreach (var (asset, par) in new[] { ("Chapter_1_EmberHalls", 1500), ("Chapter_2_FrostVault", 1800),
                                             ("Chapter_3_StormSpire", 2200), ("Chapter_4_Finale", 3500) })
        {
            var c = AssetDatabase.LoadAssetAtPath<ChapterDefinition>($"{DataDir}/Story/{asset}.asset");
            c.parScore = par;
            EditorUtility.SetDirty(c);
        }
    }

    // ================================================================ prefabs
    private static void SetupEnemyPrefabs(Events ev, Material boneMat)
    {
        EditPrefab("Assets/_Project/Prefabs/Skeleton.prefab", root =>
        {
            // Sensor with the old Vision's eye and obstacle mask
            var vision = root.GetComponentInChildren<Vision>(true);
            var sensor = GetOrAdd<EnemySensor>(root);
            var so = new SerializedObject(sensor);
            so.FindProperty("eye").objectReferenceValue = vision != null ? vision.Eye : root.transform;
            so.FindProperty("obstacles").intValue = vision != null ? vision.Obstacles.value : 1 << 10;
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(root.GetComponent<EnemyBrain>(), "sensor", sensor);

            var raise = GetOrAdd<RaiseOnDeath>(root);
            Set(raise, "health", root.GetComponent<Health>());
            Set(raise, "channel", ev.killed);

            var bones = GetOrAdd<BoneCollapse>(root);
            Set(bones, "health", root.GetComponent<Health>());
            SetArray(bones, "body", root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray());
            Set(bones, "boneMaterial", boneMat);
        });

        EditPrefab("Assets/_Project/Prefabs/Guardian.prefab", root =>
        {
            var raise = GetOrAdd<RaiseOnDeath>(root);
            Set(raise, "health", root.GetComponent<Health>());
            Set(raise, "channel", ev.killed);
        });
    }

    private static void SetupPlayerPrefab()
    {
        EditPrefab("Assets/_Project/Prefabs/Player.prefab", root =>
        {
            var noise = GetOrAdd<PlayerNoise>(root);
            Set(noise, "controller", root.GetComponent<CharacterController>());
            Set(noise, "input", root.GetComponent<PlayerInputReader>());
            Set(noise, "motor", root.GetComponent<PlayerMotor>());
        });
    }

    // ================================================================ story + score
    private static void WireStory(Events ev)
    {
        var story = Object.FindAnyObjectByType<StoryDirector>(FindObjectsInactive.Include);
        Set(story, "shardCollected", ev.shard);
        Set(story, "logCollected", ev.log);
        Set(story, "chapterCompleted", ev.chapter);
    }

    private static void BuildScore(Events ev)
    {
        var player = SceneObject("--- Gameplay ---/Player");
        var systems = SceneObject("--- Systems ---").transform;
        var uiRoot = SceneObject("--- UI ---").transform;

        var resultsDoc = UiDocument(uiRoot, "ResultsUI", "Results");
        var results = resultsDoc.gameObject.AddComponent<ChapterResultsView>();
        Set(results, "document", resultsDoc);
        Set(results, "playerInput", player.GetComponent<PlayerInputReader>());

        var go = Child(systems, "ScoreKeeper").gameObject;
        var keeper = GetOrAdd<ScoreKeeper>(go);
        var id = GetOrAdd<SaveableId>(go);
        var idSo = new SerializedObject(id);
        if (string.IsNullOrEmpty(idSo.FindProperty("id").stringValue))
        {
            idSo.FindProperty("id").stringValue = "score-keeper";
            idSo.ApplyModifiedPropertiesWithoutUndo();
        }
        Set(keeper, "combat", player.GetComponent<PlayerCombat>());
        Set(keeper, "dodge", player.GetComponent<PerfectDodge>());
        Set(keeper, "enemyKilled", ev.killed);
        Set(keeper, "logCollected", ev.log);
        Set(keeper, "chapterCompleted", ev.chapter);
        Set(keeper, "results", results);

        // HUD score, top right (the objective moved to the left)
        var hud = (RectTransform)uiRoot.Find("HUD");
        var old = hud.Find("Score");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        var rt = new GameObject("Score", typeof(RectTransform)).transform as RectTransform;
        rt.SetParent(hud, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(520f, 80f);
        rt.anchoredPosition = new Vector2(-40f, -36f);
        var total = NeonSetup.Label(rt, "Total", font, 34f, Cyan, Vector2.zero);
        total.rectTransform.anchorMin = total.rectTransform.anchorMax = total.rectTransform.pivot = new Vector2(1f, 1f);
        total.rectTransform.anchoredPosition = Vector2.zero;
        total.rectTransform.sizeDelta = new Vector2(520f, 44f);
        total.alignment = TextAlignmentOptions.TopRight;
        total.fontStyle = FontStyles.Bold;
        total.characterSpacing = 6f;
        var delta = NeonSetup.Label(rt, "Delta", font, 26f, Hex("#FFD21A"), Vector2.zero);
        delta.rectTransform.anchorMin = delta.rectTransform.anchorMax = delta.rectTransform.pivot = new Vector2(1f, 1f);
        delta.rectTransform.anchoredPosition = new Vector2(0f, -44f);
        delta.rectTransform.sizeDelta = new Vector2(520f, 34f);
        delta.alignment = TextAlignmentOptions.TopRight;
        var view = rt.gameObject.AddComponent<ScoreView>();
        Set(view, "total", total);
        Set(view, "delta", delta);
    }

    // ================================================================ props
    private static void PlaceProps(Material crateMat)
    {
        var root = Child(SceneObject("--- Gameplay ---").transform, "Props");
        for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
        var crate = CratePrefab(crateMat);
        var padPrefab = JumpPadPrefab();

        var crateSpots = new[]
        {
            new Vector3(7.5f, 0f, -7.5f), new Vector3(-7.5f, 0f, 7.5f), new Vector3(7.5f, 0f, 7f),
            new Vector3(-24.5f, 0f, 4.5f), new Vector3(-16f, 0f, -4.5f), new Vector3(24.5f, 0f, -4.5f),
            new Vector3(16f, 0f, 4.5f), new Vector3(-24f, 0f, 16.5f),
        };
        int placed = 0;
        foreach (var p in crateSpots)
            if (Clear(p, 0.9f))
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(crate, root);
                c.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, placed * 37f, 0f));
                placed++;
            }

        // Frost Vault jump pads
        foreach (var (p, yaw) in new[] { (new Vector3(18f, 0f, -4f), 0f), (new Vector3(23f, 0f, 4f), 180f) })
            if (Clear(p, 0.8f))
            {
                var pad = (GameObject)PrefabUtility.InstantiatePrefab(padPrefab, root);
                pad.transform.SetPositionAndRotation(p + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            }
        Debug.Log($"Phase 5.5: {placed} crates placed");
    }

    // Free floor space: nothing but the floor and ground inside the box
    private static bool Clear(Vector3 p, float radius)
    {
        Physics.SyncTransforms();
        foreach (var c in Physics.OverlapBox(p + Vector3.up * 1.1f, new Vector3(radius, 1f, radius)))
            if (!c.isTrigger) return false;
        return true;
    }

    private static GameObject CratePrefab(Material neon)
    {
        string path = PrefabDir + "/NeonCrate.prefab";
        var root = new GameObject("NeonCrate");
        root.layer = 7;   // the blade hits the Enemy layer
        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/KayKit/Dungeon/box_large.fbx"), root.transform);
        model.name = "Model";
        var strip = NeonPrimitive(PrimitiveType.Cube, "NeonBand", model.transform, neon);
        strip.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        strip.transform.localScale = new Vector3(1.56f, 0.08f, 1.56f);
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.75f, 0f);
        box.size = new Vector3(1.5f, 1.5f, 1.5f);
        var obstacle = root.AddComponent<NavMeshObstacle>();
        obstacle.carving = true;
        obstacle.center = box.center;
        obstacle.size = box.size;
        var health = root.AddComponent<Health>();
        var hso = new SerializedObject(health);
        hso.FindProperty("max").floatValue = 30f;
        hso.ApplyModifiedPropertiesWithoutUndo();
        var prop = root.AddComponent<DestructibleProp>();
        Set(prop, "health", health);
        Set(prop, "visual", model);
        Set(prop, "chunkMaterial", neon);
        Set(prop, "breakSound", AssetDatabase.LoadAssetAtPath<SoundData>("Assets/_Project/Data/SFX_HitBone.asset"));
        Set(prop, "breakVfx", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/VFX_StanceRing.prefab"));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject JumpPadPrefab()
    {
        string path = PrefabDir + "/JumpPad.prefab";
        var root = new GameObject("JumpPad");
        root.layer = 12;   // Trigger
        var cyan = EmissiveLit("Neon_Cyan", Cyan, 4f);
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plate.name = "Plate";
        plate.transform.SetParent(root.transform, false);
        plate.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.GetComponent<Renderer>().sharedMaterial = cyan;
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.4f, 0f);
        trigger.size = new Vector3(1.6f, 0.8f, 1.6f);
        var pad = root.AddComponent<JumpPad>();
        Set(pad, "glow", plate.GetComponent<Renderer>());
        Set(pad, "launchSound", AssetDatabase.LoadAssetAtPath<SoundData>(DataDir + "/SFX_Dash.asset"));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
