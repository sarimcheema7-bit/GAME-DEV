using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static SetupUtil;

// Phase 4: the Chrono Rift arena. The scene starts as a copy of Ruins (so the
// player, cameras, HUD and systems keep their wiring); the story level is
// stripped and a 40x40 neon arena with spawn portals is built in its place.
// Re-running copies Ruins again, so the Rift follows later Ruins changes.
public static class RiftSetup
{
    public const string RuinsPath = "Assets/_Project/Scenes/Ruins.unity";
    public const string RiftPath = "Assets/_Project/Scenes/ChronoRift.unity";
    private const string RiftDataDir = DataDir + "/Rift";
    private const string NavMeshPath = "Assets/_Project/Scenes/ChronoRift/NavMesh-Level.asset";
    private const string KayKit = "Assets/ThirdParty/KayKit/Dungeon/";
    private const float Half = 20f;          // arena half size, m
    private const int PortalCount = 6;
    private const float PortalRadius = 14.5f;

    [MenuItem("ChronoBlade/Setup/Phase 4 - Chrono Rift")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        AssetDatabase.DeleteAsset(RiftPath);
        AssetDatabase.CopyAsset(RuinsPath, RiftPath);
        EditorSceneManager.OpenScene(RiftPath);

        // Load assets only now: opening a scene unloads unused assets, and
        // references taken before it end up serialized as missing
        var waves = CreateWaves();
        var cards = CreateUpgrades();
        AssetDatabase.SaveAssets();

        var bossBar = StripStory(out var boss);
        var level = SceneObject("Level").transform;
        BuildArena(level);
        var portals = BuildPortals();
        BakeNavMesh(level);
        PlacePlayerAndBoss(boss);
        var ui = BuildUi();
        AdjustHud();
        CreateDirector(waves, cards, portals, boss, bossBar, ui);

        SaveArenaPrefab(level);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        BuildMenuBackdrop();
        UpdateBuildScenes();
        EditorSceneManager.OpenScene(RuinsPath);
        Debug.Log("ChronoBlade Phase 4 setup done");
    }

    // ================================================================ data
    private static Dictionary<string, GameObject> EnemyPrefabs() => new()
    {
        ["Base"] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Skeleton.prefab"),
        ["Ember"] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton_Ember.prefab"),
        ["Frost"] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton_Frost.prefab"),
        ["Volt"] = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Skeleton_Volt.prefab"),
    };

    private static WaveDefinition[] CreateWaves()
    {
        var p = EnemyPrefabs();
        // (subtitle, speed, interval, boss, groups)
        var table = new (string, float, float, bool, (string, int)[])[]
        {
            ("the Rift stirs", 1f, 0.6f, false, new[] { ("Base", 4) }),
            ("ember-born", 1f, 0.5f, false, new[] { ("Base", 3), ("Ember", 3) }),
            ("frost and storm", 1f, 0.45f, false, new[] { ("Frost", 4), ("Volt", 3) }),
            ("all of them", 1.05f, 0.4f, false, new[] { ("Base", 2), ("Ember", 3), ("Frost", 2), ("Volt", 2) }),
            ("faster", 1.3f, 0.35f, false, new[] { ("Base", 2), ("Ember", 3), ("Frost", 2), ("Volt", 3) }),
            ("THE HOLLOW KING", 1f, 0.5f, true, new (string, int)[0]),
        };
        var result = new WaveDefinition[table.Length];
        for (int i = 0; i < table.Length; i++)
        {
            var (subtitle, speed, interval, boss, groups) = table[i];
            var w = LoadOrCreateAsset<WaveDefinition>($"{RiftDataDir}/Waves/Wave_{i + 1}.asset");
            w.subtitle = subtitle;
            w.speedMultiplier = speed;
            w.spawnInterval = interval;
            w.boss = boss;
            w.groups = new WaveDefinition.Group[groups.Length];
            for (int g = 0; g < groups.Length; g++)
                w.groups[g] = new WaveDefinition.Group { prefab = p[groups[g].Item1], count = groups[g].Item2 };
            EditorUtility.SetDirty(w);
            result[i] = w;
        }
        return result;
    }

    private static UpgradeDefinition[] CreateUpgrades()
    {
        var C = UpgradeRarity.Common;
        var R = UpgradeRarity.Rare;
        var E = UpgradeRarity.Epic;
        // (asset, name, description, rarity, colour, stackable, effect, value, value2)
        var table = new (string, string, string, UpgradeRarity, string, bool, UpgradeEffect, float, float)[]
        {
            ("SharpenedEdge", "Sharpened Edge", "+15% damage", C, "#E8FBFF", true, UpgradeEffect.Damage, 0.15f, 0f),
            ("Overclock", "Overclock", "Dash recharges 25% faster", C, "#00E5FF", true, UpgradeEffect.DashCooldown, 0.25f, 0f),
            ("ThirdCharge", "Third Charge", "+1 dash charge", R, "#4DF0FF", false, UpgradeEffect.DashCharge, 1f, 0f),
            ("Wildfire", "Wildfire", "A burning enemy's death sets the nearest foe ablaze", R, "#FF6A00", false, UpgradeEffect.Wildfire, 0f, 0f),
            ("DeepFreeze", "Deep Freeze", "Freeze needs 2 hits instead of 3", R, "#7FDBFF", false, UpgradeEffect.DeepFreeze, 1f, 0f),
            ("StormChain", "Storm Chain", "Lightning chains to 1 more enemy", C, "#FFE81A", true, UpgradeEffect.StormChain, 1f, 0f),
            ("VitalCore", "Vital Core", "+25 max health and heal 25", C, "#B6FF2B", true, UpgradeEffect.VitalCore, 25f, 0f),
            ("Siphon", "Siphon", "Heal 5% of the damage you deal", R, "#FF3B6B", true, UpgradeEffect.Lifesteal, 0.05f, 0f),
            ("ChronoBattery", "Chrono Battery", "Chrono Meter fills 30% faster", C, "#9B5CFF", true, UpgradeEffect.ChronoBattery, 0.3f, 0f),
            ("QuickRewind", "Quick Rewind", "Rewind cooldown -3 s", C, "#C08CFF", true, UpgradeEffect.QuickRewind, 3f, 0f),
            ("ExtendedFocus", "Extended Focus", "Bullet-time lasts 1 s longer", C, "#00B8FF", true, UpgradeEffect.ExtendedFocus, 1f, 0f),
            ("PotionPouch", "Potion Pouch", "+1 potion", C, "#3DFF9E", true, UpgradeEffect.PotionPouch, 1f, 0f),
            ("CriticalPulse", "Critical Pulse", "12% chance to deal double damage", R, "#FFD21A", true, UpgradeEffect.CriticalPulse, 0.12f, 0f),
            ("EchoStrike", "Echo Strike", "A perfect dodge releases an elemental shockwave", E, "#FF2BD6", false, UpgradeEffect.EchoStrike, 0f, 0f),
            ("GlassBlade", "Glass Blade", "+40% damage, -20% max health", E, "#FFFFFF", false, UpgradeEffect.GlassBlade, 0.4f, 0.2f),
        };
        var result = new UpgradeDefinition[table.Length];
        for (int i = 0; i < table.Length; i++)
        {
            var (asset, name, desc, rarity, color, stack, effect, v, v2) = table[i];
            var u = LoadOrCreateAsset<UpgradeDefinition>($"{RiftDataDir}/Upgrades/Upgrade_{asset}.asset");
            u.displayName = name;
            u.description = desc;
            u.rarity = rarity;
            u.color = Hex(color);
            u.stackable = stack;
            u.effect = effect;
            u.value = v;
            u.value2 = v2;
            EditorUtility.SetDirty(u);
            result[i] = u;
        }
        return result;
    }

    // ================================================================ scene
    // Removes the story level and returns the boss bar (and the boss)
    private static CanvasGroup StripStory(out BossController boss)
    {
        var gameplay = SceneObject("--- Gameplay ---").transform;
        var arena = gameplay.Find("BossArena").GetComponent<BossArena>();
        var bossBar = (CanvasGroup)new SerializedObject(arena).FindProperty("bossBar").objectReferenceValue;

        boss = gameplay.Find("Enemies/Guardian").GetComponent<BossController>();
        boss.transform.SetParent(gameplay, true);

        foreach (var n in new[] { "Shrines", "Items", "Altars", "Lever", "Sanctum", "Enemies", "BossArena" })
            DestroyChild(gameplay, n);
        var level = SceneObject("Level").transform;
        foreach (var n in new[] { "Floors", "Walls", "Decor", "Nature", "Gates", "NeonAccents", ProBuilderShapes.Root })
            DestroyChild(level, n);
        DestroyChild(SceneObject("--- Systems ---").transform, "GameStart");
        // the Ruins draw their ground with the prologue terrain; the arena uses the plane
        SceneObject("Level/Ground").GetComponent<MeshRenderer>().enabled = true;
        foreach (var root in new[] { "--- Story ---", "--- Cinematics ---", TerrainPrologue.Root })
        {
            var go = GameObject.Find(root);
            if (go != null) Object.DestroyImmediate(go);
        }
        return bossBar;
    }

    private static void DestroyChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    private static GameObject Piece(string fbx, Transform parent, Vector3 pos, float yaw, bool collider = true)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKit + fbx + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic
            | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        if (collider)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        return go;
    }

    private static void BuildArena(Transform level)
    {
        var floors = Child(level, "Floors");
        var walls = Child(level, "Walls");
        var decor = Child(level, "Decor");
        var neon = Child(level, "NeonAccents");

        // Floor: 10 x 10 large tiles, some with rocks
        for (int x = 0; x < 10; x++)
            for (int z = 0; z < 10; z++)
            {
                var pos = new Vector3(-Half + 2f + x * 4f, 0f, -Half + 2f + z * 4f);
                bool edge = x == 0 || z == 0 || x == 9 || z == 9;
                string tile = edge && (x * 7 + z * 3) % 4 == 0 ? "floor_tile_large_rocks" : "floor_tile_large";
                Piece(tile, floors, pos, 90f * ((x + z) % 4));
            }

        // Walls: 10 per side, facing inwards, the odd one cracked or windowed
        for (int side = 0; side < 4; side++)
        {
            float yaw = side * 90f;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 10; i++)
            {
                Vector3 local = new(-Half + 2f + i * 4f, 0f, Half + 0.5f);
                string kind = (i + side) % 5 == 2 ? "wall_cracked" : (i + side) % 5 == 4 ? "wall_window_closed" : "wall";
                Piece(kind, walls, rot * local, yaw + 180f);
            }
            // a torch on every other wall, warm light under the neon
            for (int i = 1; i < 10; i += 3)
            {
                Vector3 local = new(-Half + 2f + i * 4f, 2.2f, Half - 0.05f);
                Piece("torch_mounted", decor, rot * local, yaw + 180f, collider: false);
                PointLight("TorchLight", decor, rot * (local + new Vector3(0f, 0.4f, -0.6f)), Orange, 7f, 1.6f);
            }
        }

        // Corner pillars (the cover pillars around the centre are ProBuilder, below)
        foreach (var c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) })
            Piece("pillar", decor, new Vector3(c.x * (Half - 0.8f), 0f, c.y * (Half - 0.8f)), 0f);

        // Neon: a strip along the foot of every wall, and a square inlay
        var magenta = EmissiveLit("Neon_Magenta", Magenta, 4f);
        var cyan = EmissiveLit("Neon_Cyan", Cyan, 4f);
        for (int side = 0; side < 4; side++)
        {
            var rot = Quaternion.Euler(0f, side * 90f, 0f);
            var strip = NeonPrimitive(PrimitiveType.Cube, "Strip_wall", neon, side % 2 == 0 ? magenta : cyan);
            strip.transform.SetPositionAndRotation(rot * new Vector3(0f, 0.12f, Half - 0.05f), rot);
            strip.transform.localScale = new Vector3(Half * 2f - 1.5f, 0.06f, 0.12f);

            var inlay = NeonPrimitive(PrimitiveType.Cube, "Strip_inlay", neon, cyan);
            inlay.transform.SetPositionAndRotation(rot * new Vector3(0f, 0.1f, 11f), rot);
            inlay.transform.localScale = new Vector3(22.1f, 0.02f, 0.1f);
        }
        // ProBuilder: octagonal cover pillars around the centre and a step around the core seal
        for (int i = 0; i < 4; i++)
        {
            var c = Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(0f, 0f, 10.6f);
            ProBuilderShapes.RiftPillar(decor, c, i % 2 == 0 ? cyan : magenta);
        }
        ProBuilderShapes.RiftDais(decor, magenta);

        var core = NeonPrimitive(PrimitiveType.Cylinder, "CoreSeal", neon, magenta);
        core.transform.position = new Vector3(0f, 0.05f, 0f);
        core.transform.localScale = new Vector3(2.4f, 0.01f, 2.4f);

        // Mood lights: magenta and cyan pools over the floor
        PointLight("ArenaLight_Centre", neon, new Vector3(0f, 6f, 0f), Magenta, 18f, 3f);
        for (int i = 0; i < 4; i++)
        {
            var rot = Quaternion.Euler(0f, 45f + i * 90f, 0f);
            PointLight("ArenaLight", neon, rot * new Vector3(0f, 5f, 13f), i % 2 == 0 ? Cyan : Magenta, 16f, 2.4f);
        }
    }

    private static RiftPortal[] BuildPortals()
    {
        var root = Child(SceneObject("--- Gameplay ---").transform, "Portals");
        for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
        var magenta = EmissiveLit("Neon_Magenta", Magenta, 4f);
        var cyan = EmissiveLit("Neon_Cyan", Cyan, 4f);
        var vfx = AssetDatabase.LoadAssetAtPath<GameObject>(VfxPrefabs.VfxDir + "/VFX_PortalSpawn.prefab");
        var sound = AssetDatabase.LoadAssetAtPath<SoundData>(DataDir + "/SFX_Stance.asset");

        var portals = new RiftPortal[PortalCount];
        for (int i = 0; i < PortalCount; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / PortalCount;
            var go = new GameObject($"Portal_{i + 1}");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(Mathf.Sin(a) * PortalRadius, 0.06f, Mathf.Cos(a) * PortalRadius);

            var ring = new GameObject("Ring").transform;
            ring.SetParent(go.transform, false);
            Circle(ring, "Outer", 1.3f, 0.14f, magenta);
            Circle(ring, "Inner", 0.85f, 0.07f, cyan);
            var glow = PointLight("Glow", go.transform, go.transform.position + Vector3.up * 1.2f, Magenta, 6f, 2f);
            glow.lightmapBakeType = LightmapBakeType.Realtime;

            var portal = go.AddComponent<RiftPortal>();
            Set(portal, "ring", ring);
            Set(portal, "glow", glow);
            Set(portal, "spawnVfx", vfx);
            Set(portal, "spawnSound", sound);
            portals[i] = portal;
        }
        return portals;
    }

    // A flat neon circle (LineRenderer lying in the XZ plane)
    private static void Circle(Transform parent, string name, float radius, float width, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.widthMultiplier = width;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        const int segments = 48;
        lr.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
        }
    }

    // The copied scene still points at the Ruins NavMesh: bake the arena into its own asset
    private static void BakeNavMesh(Transform level)
    {
        var surface = level.GetComponent<NavMeshSurface>();
        surface.RemoveData();   // unhooks the Ruins asset, doesn't delete it
        surface.navMeshData = null;
        surface.BuildNavMesh();
        EnsureFolder("Assets/_Project/Scenes/ChronoRift");
        AssetDatabase.DeleteAsset(NavMeshPath);
        AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        EditorUtility.SetDirty(surface);
    }

    private static void PlacePlayerAndBoss(BossController boss)
    {
        var gameplay = SceneObject("--- Gameplay ---").transform;
        var start = gameplay.Find("StartPoint");
        var player = gameplay.Find("Player");
        var pos = new Vector3(0f, 0.1f, -6f);
        start.SetPositionAndRotation(pos, Quaternion.identity);
        player.SetPositionAndRotation(pos, Quaternion.identity);

        boss.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 8f), Quaternion.Euler(0f, 180f, 0f));
        boss.gameObject.SetActive(false);   // wave 6
    }

    // ================================================================ UI
    private struct Ui { public UpgradeCardsView cards; public RiftSummaryView summary; }

    // Cards and run summary are UI Toolkit documents above the HUD
    private static Ui BuildUi()
    {
        var uiRoot = SceneObject("--- UI ---").transform;
        var old = uiRoot.Find("RiftUI");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var panel = OverlayPanelSettings();

        T Document<T>(string name, string uxml) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(uiRoot, false);
            var doc = go.AddComponent<UnityEngine.UIElements.UIDocument>();
            doc.panelSettings = panel;
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(
                $"Assets/_Project/UI/Toolkit/{uxml}.uxml");
            var view = go.AddComponent<T>();
            Set(view, "document", doc);
            return view;
        }

        var rift = new GameObject("RiftUI").transform;
        rift.SetParent(uiRoot, false);
        var cards = Document<UpgradeCardsView>("UpgradeCards", "RiftCards");
        var summary = Document<RiftSummaryView>("RunSummary", "RiftSummary");
        cards.transform.SetParent(rift, false);
        summary.transform.SetParent(rift, false);
        return new Ui { cards = cards, summary = summary };
    }

    // Objective panel shows the wave counter; the pause menu's "New Game" restarts the run
    private static void AdjustHud()
    {
        var hud = SceneObject("--- UI ---/HUD").transform;
        var title = hud.Find("Objective/Title").GetComponent<TMP_Text>();
        title.text = "CHRONO RIFT";
        var newGame = hud.Find("PausePanel/New Game/Text");
        if (newGame != null) newGame.GetComponent<TMP_Text>().text = "RESTART RUN";
        var pauseTitle = hud.Find("PausePanel/Title");
        if (pauseTitle != null)
            pauseTitle.GetComponent<TMP_Text>().text = "CHRONO RIFT\n<size=45%><color=#FF2BD6>ROGUELITE ARENA</color></size>";
    }

    // ================================================================ wiring
    private static void CreateDirector(WaveDefinition[] waves, UpgradeDefinition[] cards, RiftPortal[] portals,
                                       BossController boss, CanvasGroup bossBar, Ui ui)
    {
        var player = SceneObject("--- Gameplay ---/Player");
        var consumables = player.GetComponent<PlayerConsumables>();
        var potion = new SerializedObject(consumables).FindProperty("potion").objectReferenceValue;

        var upgrades = GetOrAdd<RiftUpgrades>(player);
        Set(upgrades, "health", player.GetComponent<Health>());
        Set(upgrades, "motor", player.GetComponent<PlayerMotor>());
        Set(upgrades, "combat", player.GetComponent<PlayerCombat>());
        Set(upgrades, "elements", player.GetComponent<PlayerElements>());
        Set(upgrades, "chrono", player.GetComponent<PlayerChrono>());
        Set(upgrades, "rewind", player.GetComponent<PlayerRewind>());
        Set(upgrades, "dodge", player.GetComponent<PerfectDodge>());
        Set(upgrades, "inventory", player.GetComponent<PlayerInventory>());
        Set(upgrades, "potion", potion);
        Set(upgrades, "shockwaveVfx", AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/VFX_StanceRing.prefab"));
        Set(upgrades, "shockwaveSound", AssetDatabase.LoadAssetAtPath<SoundData>(DataDir + "/SFX_Finisher.asset"));

        var systems = SceneObject("--- Systems ---").transform;
        var go = Child(systems, "RiftDirector").gameObject;
        var director = GetOrAdd<RiftDirector>(go);
        var enemies = Child(SceneObject("--- Gameplay ---").transform, "Enemies");
        SetArray(director, "waves", waves);
        SetArray(director, "upgradePool", cards);
        SetArray(director, "portals", portals);
        Set(director, "enemiesRoot", enemies);
        Set(director, "playerHealth", player.GetComponent<Health>());
        Set(director, "playerInput", player.GetComponent<PlayerInputReader>());
        Set(director, "respawn", player.GetComponent<PlayerRespawn>());
        Set(director, "elements", player.GetComponent<PlayerElements>());
        Set(director, "rewind", player.GetComponent<PlayerRewind>());
        Set(director, "dodge", player.GetComponent<PerfectDodge>());
        Set(director, "upgrades", upgrades);
        Set(director, "inventory", player.GetComponent<PlayerInventory>());
        Set(director, "potion", potion);
        Set(director, "tokens", systems.Find("AttackTokens").GetComponent<AttackTokens>());
        Set(director, "boss", boss);
        Set(director, "bossBar", bossBar);
        Set(director, "cards", ui.cards);
        Set(director, "summary", ui.summary);
        Set(director, "waveCleared", AssetDatabase.LoadAssetAtPath<GameEvent>(CoverageSetup.EventsDir + "/EVT_WaveCleared.asset"));
    }

    // ================================================================ main menu
    private const string ArenaPrefabPath = PrefabDir + "/RiftArena.prefab";

    // The arena's look (no colliders needed) as a prefab for the menu backdrop
    private static void SaveArenaPrefab(Transform level)
    {
        var root = new GameObject("RiftArena");
        foreach (var n in new[] { "Floors", "Walls", "Decor", "NeonAccents" })
            Object.Instantiate(level.Find(n).gameObject, root.transform).name = n;
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
        Object.DestroyImmediate(root);
    }

    // Main menu: the camera slowly circles the arena (replaces the ring backdrop)
    private static void BuildMenuBackdrop()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
        foreach (var n in new[] { "Backdrop", "RiftArena", "MenuMoon" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }
        var arena = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabPath));
        arena.name = "RiftArena";

        var moon = new GameObject("MenuMoon").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = Hex("#6A5CFF");
        moon.intensity = 0.35f;
        moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var cam = Camera.main;
        GetOrAdd<MenuOrbitCamera>(cam.gameObject);
        cam.farClipPlane = 200f;
        RenderSettings.fogStartDistance = 25f;
        RenderSettings.fogEndDistance = 90f;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }

    // Main menu first, then the story, then the Rift (when it exists)
    public static void UpdateBuildScenes()
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new("Assets/_Project/Scenes/MainMenu.unity", true),
            new(RuinsPath, true),
        };
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(RiftPath) != null) scenes.Add(new EditorBuildSettingsScene(RiftPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
