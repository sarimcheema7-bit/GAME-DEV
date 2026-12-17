using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SetupUtil;

// Phase 2: the elemental blade. Menu ChronoBlade/Setup/Phase 2 - Elemental Blade.
// Safe to re-run; expects Phase 1 to have been run.
public static class ElementSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Ruins.unity";
    private const string ElementDir = DataDir + "/Elements";
    public static readonly Color Yellow = Hex("#F7FF4A");

    public static ElementDefinition Fire, Ice, Lightning;
    private static Material neonYellow, bolt;
    private static GameObject ringVfx;

    [MenuItem("ChronoBlade/Setup/Phase 2 - Elemental Blade")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);
        NeonSetup.CreateMaterials();

        CreateAssets();
        SetupKnightAnimator();
        SetupEnemyBase("Assets/_Project/Prefabs/Skeleton.prefab", false);
        SetupEnemyBase("Assets/_Project/Prefabs/Guardian.prefab", true);
        var ember = Variant("Skeleton_Ember", Element.Ice, Element.Fire, Orange, NeonSetup.NeonOrange, new Color(1f, 0.62f, 0.5f));
        var frost = Variant("Skeleton_Frost", Element.Fire, Element.Ice, Cyan, NeonSetup.NeonCyan, new Color(0.7f, 0.9f, 1f));
        var volt = Variant("Skeleton_Volt", Element.Ice, Element.Lightning, Yellow, neonYellow, new Color(1f, 1f, 0.62f));
        SetupPlayerPrefab();
        SetupScene(ember, frost, volt);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoBlade Phase 2 setup done");
    }

    // ---------------------------------------------------------------- assets
    public static void CreateAssets()
    {
        neonYellow = EmissiveLit("Neon_Yellow", Yellow, 3.5f);
        bolt = CopyOf("Assets/_Project/Art/VFX/M_VFX_Additive.mat", "M_Bolt");
        bolt.SetTexture("_BaseMap", null);
        bolt.SetColor("_BaseColor", Color.white * 4f);
        EditorUtility.SetDirty(bolt);

        var hit = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/VFX/VFX_Hit.prefab");
        ringVfx = StanceRingPrefab();

        Fire = MakeElement("Element_Fire", global::Element.Fire, "Fire", "Ember", Orange, NeonSetup.NeonOrange, hit,
            Sound("SFX_Fire", 0.8f, new Vector2(0.7f, 0.85f), "sfx_hit_heavy"));
        Ice = MakeElement("Element_Ice", global::Element.Ice, "Ice", "Frost", Cyan, NeonSetup.NeonCyan, hit,
            Sound("SFX_Ice", 0.7f, new Vector2(1.35f, 1.6f), "sfx_armor"));
        Lightning = MakeElement("Element_Lightning", global::Element.Lightning, "Lightning", "Storm", Yellow, neonYellow, hit,
            Sound("SFX_Lightning", 0.6f, new Vector2(1.6f, 1.9f), "sfx_vulnerable"));
        Sound("SFX_Stance", 0.5f, new Vector2(1.4f, 1.6f), "sfx_altar");
    }

    private static ElementDefinition MakeElement(string file, Element e, string name, string shardName, Color color,
                                             Material neon, GameObject hitVfx, SoundData sfx)
    {
        var d = LoadOrCreateAsset<ElementDefinition>($"{ElementDir}/{file}.asset");
        d.element = e;
        d.displayName = name;
        d.shardName = shardName;
        d.color = color;
        d.neonMaterial = neon;
        d.hitVfx = hitVfx;
        d.hitSound = sfx;
        EditorUtility.SetDirty(d);
        return d;
    }

    public static SoundData Sound(string name, float volume, Vector2 pitch, params string[] clips)
    {
        var s = LoadOrCreateAsset<SoundData>($"{DataDir}/{name}.asset");
        s.clips = clips.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>(
            $"Assets/_Project/Audio/Clips/{n}.wav")).ToArray();
        s.volume = volume;
        s.pitchRange = pitch;
        s.spatialBlend = 0.5f;
        EditorUtility.SetDirty(s);
        return s;
    }

    // A flat ring on the ground that expands and fades
    private static GameObject StanceRingPrefab()
    {
        string path = PrefabDir + "/VFX_StanceRing.prefab";
        EnsureFolder(PrefabDir);
        var go = new GameObject("VFX_StanceRing");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 0.45f;
        main.startSpeed = 0f;
        main.startSize = 1f;
        main.maxParticles = 2;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = Color.white;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var shape = ps.shape;
        shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(4.5f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Ring.mat");
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------------------------------------------------------------- animator
    // Stance switch: a short upper-body flourish (Spellcast_Raise) on the
    // existing UpperBody avatar-mask layer, so Kael can keep moving
    private static void SetupKnightAnimator()
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animation/Knight.controller");
        if (!ac.parameters.Any(p => p.name == "Stance"))
            ac.AddParameter("Stance", AnimatorControllerParameterType.Trigger);

        var layer = ac.layers.First(l => l.name == "UpperBody");
        var sm = layer.stateMachine;
        var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "StanceFlourish");
        if (state != null) return;

        var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/KayKit/Characters/Knight.fbx")
            .OfType<AnimationClip>().First(c => c.name == "Spellcast_Raise");
        state = sm.AddState("StanceFlourish", new Vector3(300f, 200f, 0f));
        state.motion = clip;
        state.speed = 2.2f;
        var to = sm.AddAnyStateTransition(state);
        to.AddCondition(AnimatorConditionMode.If, 0f, "Stance");
        to.duration = 0.05f;
        to.canTransitionToSelf = false;
        var back = state.AddTransition(sm.defaultState);
        back.hasExitTime = true;
        back.exitTime = 0.8f;
        back.duration = 0.15f;
        EditorUtility.SetDirty(ac);
    }

    // ---------------------------------------------------------------- enemies
    private static readonly string[] NotBody =
        { "Skeleton_Warrior_Eyes", "NeonJoint", "BossCore", "WeaknessIcon", "VulnerableRing" };

    private static void SetupEnemyBase(string path, bool isBoss)
    {
        EditPrefab(path, root =>
        {
            var animator = root.GetComponent<Animator>();
            var agent = root.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var health = root.GetComponent<Health>();

            var clock = GetOrAdd<EnemyClock>(root);
            Set(clock, "animator", animator);
            Set(clock, "agent", agent);

            var status = GetOrAdd<StatusEffects>(root);
            Set(status, "health", health);
            Set(status, "clock", clock);
            var body = root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is not TrailRenderer && !NotBody.Contains(r.name)).ToList();
            SetArray(status, "renderers", body);
            var so = new SerializedObject(status);
            so.FindProperty("canFreeze").boolValue = !isBoss;
            so.ApplyModifiedPropertiesWithoutUndo();

            var icon = root.transform.Find("WeaknessIcon");
            if (icon == null)
            {
                icon = NeonPrimitive(PrimitiveType.Cube, "WeaknessIcon", root.transform, NeonSetup.NeonCyan).transform;
                icon.localPosition = new Vector3(0f, 2.45f, 0f);
                icon.localRotation = Quaternion.Euler(45f, 0f, 45f);
                icon.localScale = Vector3.one * 0.16f;
            }
            var affinity = GetOrAdd<ElementalAffinity>(root);
            Set(affinity, "health", health);
            SetArray(affinity, "definitions", new[] { Fire, Ice, Lightning });
            Set(affinity, "icon", icon.GetComponent<Renderer>());
            SetEnum(affinity, "weakness", isBoss ? global::Element.Lightning : global::Element.None);
            SetEnum(affinity, "resistance", global::Element.None);

            if (!isBoss) return;
            var phases = GetOrAdd<BossElementPhases>(root);
            Set(phases, "boss", root.GetComponent<BossController>());
            Set(phases, "affinity", affinity);
            Set(phases, "core", root.GetComponent<BossCorePulse>());
        });
    }

    private static void SetEnum(Object target, string field, Element value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).enumValueIndex = (int)value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Tinted skeleton variant with its own neon eyes, joints and affinity
    private static GameObject Variant(string name, Element weak, Element resist,
                                      Color neonColor, Material neon, Color bodyTint)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            var baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Skeleton.prefab");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(baseAsset);
            PrefabUtility.SaveAsPrefabAsset(inst, path);   // instance of a prefab -> saved as a variant
            Object.DestroyImmediate(inst);
        }

        var bodyMat = CopyOf("Assets/_Project/Art/Materials/M_Skeleton.mat", $"M_{name}");
        bodyMat.SetColor("_BaseColor", bodyTint);
        EditorUtility.SetDirty(bodyMat);

        EditPrefab(path, root =>
        {
            root.name = name;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is TrailRenderer) { ((TrailRenderer)r).startColor = neonColor; continue; }
                if (r.name == "Skeleton_Warrior_Eyes" || r.name == "NeonJoint") r.sharedMaterial = neon;
                else if (r.name != "WeaknessIcon") r.sharedMaterial = bodyMat;
            }
            var affinity = root.GetComponent<ElementalAffinity>();
            SetEnum(affinity, "weakness", weak);
            SetEnum(affinity, "resistance", resist);
        });
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // ---------------------------------------------------------------- player
    private static void SetupPlayerPrefab()
    {
        EditPrefab("Assets/_Project/Prefabs/Player.prefab", root =>
        {
            var pe = GetOrAdd<PlayerElements>(root);
            Set(pe, "input", root.GetComponent<PlayerInputReader>());
            Set(pe, "combat", root.GetComponent<PlayerCombat>());
            Set(pe, "feedback", root.GetComponent<CombatFeedback>());
            Set(pe, "blade", root.GetComponentInChildren<EnergyBlade>(true));
            SetArray(pe, "stances", new[] { Fire, Ice, Lightning });
            Set(pe, "stanceRingVfx", ringVfx);
            Set(pe, "switchSound", AssetDatabase.LoadAssetAtPath<SoundData>($"{DataDir}/SFX_Stance.asset"));
            Set(pe, "boltMaterial", bolt);
            Set(pe, "animator", root.GetComponent<Animator>());
        });
    }

    // ---------------------------------------------------------------- scene
    private static void SetupScene(GameObject ember, GameObject frost, GameObject volt)
    {
        var mix = new Dictionary<string, GameObject>
        {
            { "Skeleton_West_A", ember }, { "Skeleton_West_B", ember },
            { "Skeleton_East_A", frost }, { "Skeleton_NW", frost },
            { "Skeleton_East_B", volt },
        };
        var settings = new PrefabReplacingSettings
        {
            logInfo = false,
            objectMatchMode = ObjectMatchMode.ByHierarchy,
            prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
        };
        foreach (var (objName, variant) in mix)
        {
            var go = GameObject.Find("--- Gameplay ---/Enemies/" + objName);
            if (go == null) continue;
            if (PrefabUtility.GetCorrespondingObjectFromSource(go) == variant) continue;
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, variant, settings,
                                                             InteractionMode.AutomatedAction);
            go.name = objName;   // the replace takes the variant's name
        }

        var hud = SceneObject("--- UI ---/HUD").transform;
        var boss = SceneObject("--- Gameplay ---/Enemies/Guardian");
        Set(boss.GetComponent<BossElementPhases>(), "label",
            hud.Find("BossBar/Name").GetComponent<TMP_Text>());

        // Damage numbers
        var systems = SceneObject("--- Systems ---").transform;
        var dn = Child(systems, "DamageNumbers");
        var numbers = GetOrAdd<DamageNumbers>(dn.gameObject);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        string overlayPath = MatDir + "/M_DamageNumber_Overlay.mat";
        var overlay = AssetDatabase.LoadAssetAtPath<Material>(overlayPath);
        if (overlay == null)
        {
            overlay = new Material(font.material) { shader = Shader.Find("TextMeshPro/Distance Field Overlay") };
            AssetDatabase.CreateAsset(overlay, overlayPath);
        }
        Set(numbers, "font", font);
        Set(numbers, "fontMaterial", overlay);
        SetArray(numbers, "elements", new[] { Fire, Ice, Lightning });

        BuildStanceView(hud, font);
    }

    private static void BuildStanceView(Transform hud, TMP_FontAsset font)
    {
        var old = hud.Find("Stances");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var root = new GameObject("Stances", typeof(RectTransform)).transform as RectTransform;
        root.SetParent(hud, false);
        root.SetSiblingIndex(hud.Find("TitleCard").GetSiblingIndex());
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = new Vector2(300f, 130f);
        root.anchoredPosition = new Vector2(0f, 48f);   // above the controls hint

        var icons = new List<Image>();
        var labels = new List<TMP_Text>();
        for (int i = 0; i < 3; i++)
        {
            var slot = new GameObject($"Stance{i + 1}", typeof(RectTransform)).transform as RectTransform;
            slot.SetParent(root, false);
            slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0f);
            slot.sizeDelta = new Vector2(80f, 80f);
            slot.anchoredPosition = new Vector2((i - 1) * 90f, 50f);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).transform as RectTransform;
            icon.SetParent(slot, false);
            icon.sizeDelta = new Vector2(38f, 38f);
            icon.localRotation = Quaternion.Euler(0f, 0f, 45f);   // diamond
            var img = icon.GetComponent<Image>();
            img.raycastTarget = false;
            icons.Add(img);

            var label = NeonSetup.Label(slot, "Key", font, 22f, Color.white, new Vector2(0f, -38f));
            label.rectTransform.sizeDelta = new Vector2(80f, 28f);
            labels.Add(label);
        }
        var name = NeonSetup.Label(root, "ActiveName", font, 24f, Color.white, new Vector2(0f, 0f));
        name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        name.rectTransform.sizeDelta = new Vector2(300f, 32f);
        name.characterSpacing = 12f;

        var view = root.gameObject.AddComponent<StanceView>();
        Set(view, "elements", Object.FindAnyObjectByType<PlayerElements>());
        SetArray(view, "icons", icons);
        SetArray(view, "labels", labels);
        Set(view, "activeName", name);
    }
}
