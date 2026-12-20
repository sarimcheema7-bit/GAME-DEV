using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static SetupUtil;

// Phase 5.5 lighting and performance pass, run LAST (after Coverage and the
// Rift, which copies Ruins): mixed lighting with baked lightmaps (shadowmask),
// light probes over the walkable floor, box-projected reflection probes in
// the main rooms, LOD Groups on big props, baked occlusion culling. Bakes
// Ruins, then the Chrono Rift, asynchronously.
public static class LightingSetup
{
    private const string SettingsPath = DataDir + "/LS_ChronoBlade.lighting";
    private static readonly Queue<string> pending = new();

    [MenuItem("ChronoBlade/Setup/Phase 5.5 - Bake Lighting + Occlusion")]
    public static void Run()
    {
        if (Lightmapping.isRunning) { Debug.LogWarning("A bake is already running"); return; }
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        pending.Clear();
        pending.Enqueue(RiftSetup.RuinsPath);
        pending.Enqueue(RiftSetup.RiftPath);
        Next();
    }

    private static void Next()
    {
        if (pending.Count == 0)
        {
            EditorSceneManager.OpenScene(RiftSetup.RuinsPath);
            Debug.Log("ChronoBlade lighting bake done");
            return;
        }
        string path = pending.Dequeue();
        var scene = EditorSceneManager.OpenScene(path);
        Prepare(path == RiftSetup.RuinsPath);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        StaticOcclusionCulling.smallestOccluder = 3f;
        StaticOcclusionCulling.smallestHole = 0.25f;
        StaticOcclusionCulling.Compute();

        Lightmapping.bakeCompleted += OnBaked;
        if (!Lightmapping.BakeAsync())
        {
            Lightmapping.bakeCompleted -= OnBaked;
            Debug.LogError("Lightmap bake failed to start for " + path);
        }
        else Debug.Log("Baking lighting: " + path);
    }

    private static void OnBaked()
    {
        Lightmapping.bakeCompleted -= OnBaked;
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Baked " + EditorSceneManager.GetActiveScene().name);
        EditorApplication.delayCall += Next;
    }

    // ---------------------------------------------------------------- scene prep
    private static void Prepare(bool ruins)
    {
        Lightmapping.lightingSettings = Settings();
        ShadowmaskQuality();
        LightmapUvs();

        // the moon becomes Mixed: baked bounce + shadowmask for static shadows
        foreach (var l in Object.FindObjectsByType<Light>())
            if (l.type == LightType.Directional) l.lightmapBakeType = LightmapBakeType.Mixed;

        // cheap lightmap texels where detail doesn't matter
        var ground = GameObject.Find("Level/Ground");
        if (ground != null && !ground.GetComponent<MeshRenderer>().enabled)
            GameObjectUtility.SetStaticEditorFlags(ground, GameObjectUtility.GetStaticEditorFlags(ground) & ~StaticEditorFlags.ContributeGI);
        var nature = GameObject.Find("Level/Nature");
        if (nature != null)
            foreach (var r in nature.GetComponentsInChildren<MeshRenderer>()) LightmapScale(r, 0.3f);
        var terrain = Object.FindAnyObjectByType<Terrain>();
        if (terrain != null)
        {
            var so = new SerializedObject(terrain);
            so.FindProperty("m_ScaleInLightmap").floatValue = 0.12f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var old = GameObject.Find("--- Lighting ---");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("--- Lighting ---").transform;
        LightProbes(root, ruins);
        ReflectionProbes(root, ruins);
        Lods();
        OcclusionFlags();
    }

    // Plain Shadowmask on every quality level: static geometry keeps its baked
    // shadows and stops re-rendering into the realtime shadow map
    // (Distance Shadowmask cost ~1000 extra draw calls in the Ruins)
    private static void ShadowmaskQuality()
    {
        var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var levels = qs.FindProperty("m_QualitySettings");
        for (int i = 0; i < levels.arraySize; i++)
            levels.GetArrayElementAtIndex(i).FindPropertyRelative("shadowmaskMode").intValue = (int)ShadowmaskMode.Shadowmask;
        qs.ApplyModifiedPropertiesWithoutUndo();
    }

    private static LightingSettings Settings()
    {
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (s == null)
        {
            s = new LightingSettings { name = "LS_ChronoBlade" };
            AssetDatabase.CreateAsset(s, SettingsPath);
        }
        s.bakedGI = true;
        s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.Shadowmask;
        s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = 5f;
        s.lightmapPadding = 2;
        s.lightmapMaxSize = 1024;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.directSampleCount = 16;
        s.indirectSampleCount = 64;
        s.environmentSampleCount = 64;
        s.maxBounces = 2;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = true;
        s.aoMaxDistance = 1f;
        EditorUtility.SetDirty(s);
        return s;
    }

    private static void LightmapScale(Renderer r, float scale)
    {
        var so = new SerializedObject(r);
        so.FindProperty("m_ScaleInLightmap").floatValue = scale;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Generated lightmap UVs for every model the scene's static renderers use
    private static void LightmapUvs()
    {
        var paths = new HashSet<string>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) == 0) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            string p = AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (p.EndsWith(".fbx") || p.EndsWith(".FBX") || p.EndsWith(".obj")) paths.Add(p);
        }
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var p in paths)
            {
                var imp = AssetImporter.GetAtPath(p) as ModelImporter;
                if (imp == null || imp.generateSecondaryUV) continue;
                imp.generateSecondaryUV = true;
                imp.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
    }

    // ---------------------------------------------------------------- probes
    // A grid over every floor surface the player can reach (raycast down onto
    // geometry below 1 m), two layers high; plus the prologue valley
    private static void LightProbes(Transform root, bool ruins)
    {
        var go = new GameObject("LightProbes");
        go.transform.SetParent(root, false);
        var points = new List<Vector3>();
        var area = ruins ? Rect.MinMaxRect(-28f, -64f, 28f, 32f) : Rect.MinMaxRect(-20f, -20f, 20f, 20f);
        const float step = 4f;
        int mask = ~((1 << 6) | (1 << 7) | (1 << 8) | (1 << 11) | (1 << 12));   // no actors or triggers
        for (float x = area.xMin + 2f; x <= area.xMax; x += step)
            for (float z = area.yMin + 2f; z <= area.yMax; z += step)
            {
                if (ruins && z < -24f && Mathf.Abs(x) > 6f) continue;   // only the valley south of the ruins
                if (!Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out var hit, 20f, mask, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.point.y > 1f) continue;                           // wall tops, roofs
                points.Add(hit.point + Vector3.up * 0.6f);
                points.Add(hit.point + Vector3.up * 2.8f);
            }
        var group = go.AddComponent<LightProbeGroup>();
        group.probePositions = points.ToArray();   // world == local (root at origin)
    }

    // Baked, box-projected probes sized to each room by raycasting to its walls
    private static void ReflectionProbes(Transform root, bool ruins)
    {
        var centres = ruins
            ? new[] { ("Start", new Vector3(0f, 2f, -17f)), ("Hub", new Vector3(0f, 2f, 0f)),
                      ("EmberHall", new Vector3(-20f, 2f, -1f)), ("FrostVault", new Vector3(20f, 2f, 0f)),
                      ("StormWing", new Vector3(-22f, 2f, 15f)), ("BossArena", new Vector3(0f, 2.5f, 26f)),
                      ("Valley", new Vector3(0f, 3f, -44f)) }
            : new[] { ("Arena", new Vector3(0f, 3f, 0f)) };
        foreach (var (name, c) in centres)
        {
            var go = new GameObject("Reflection_" + name);
            go.transform.SetParent(root, false);
            go.transform.position = c;
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Baked;
            p.boxProjection = true;
            p.resolution = 128;
            p.importance = 1;
            p.size = name == "Valley" ? new Vector3(14f, 12f, 40f) : RoomSize(c);
        }
    }

    private static Vector3 RoomSize(Vector3 c)
    {
        int mask = 1 << 0 | 1 << 10;
        float Reach(Vector3 dir) =>
            Physics.Raycast(c, dir, out var hit, 30f, mask, QueryTriggerInteraction.Ignore) ? hit.distance : 12f;
        float w = 2f * Mathf.Max(Reach(Vector3.left), Reach(Vector3.right));
        float d = 2f * Mathf.Max(Reach(Vector3.back), Reach(Vector3.forward));
        return new Vector3(Mathf.Clamp(w, 6f, 44f), 8f, Mathf.Clamp(d, 6f, 44f));
    }

    // ---------------------------------------------------------------- LODs + occlusion
    // Trees, rocks and big props: a single detailed level that culls when it
    // shrinks below a few percent of the screen
    private static void Lods()
    {
        foreach (var name in new[] { "Level/Nature", "Level/Decor" })
        {
            var parent = GameObject.Find(name);
            if (parent == null) continue;
            foreach (Transform t in parent.transform)
            {
                var renderers = t.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var b = RendererBounds(t.gameObject);
                if (b.size.magnitude < 1.5f) continue;
                var lod = GetOrAdd<LODGroup>(t.gameObject);
                float cull = name.EndsWith("Nature") ? 0.03f : 0.02f;
                lod.SetLODs(new[] { new LOD(cull, renderers) });
                lod.RecalculateBounds();
            }
        }
    }

    // Walls and floors hide what's behind them; everything static can be hidden
    private static void OcclusionFlags()
    {
        foreach (var name in new[] { "Level/Walls", "Level/Floors" })
        {
            var parent = GameObject.Find(name);
            if (parent == null) continue;
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject)
                    | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }
        foreach (var name in new[] { "Level/Decor", "Level/Nature", "Level/NeonAccents", "Level/ProBuilder" })
        {
            var parent = GameObject.Find(name);
            if (parent == null) continue;
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject)
                    | StaticEditorFlags.OccludeeStatic);
        }
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            cam.useOcclusionCulling = true;
    }
}
