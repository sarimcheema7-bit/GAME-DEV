using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Helpers shared by the ChronoBlade setup commands. Every setup step is
// idempotent: it finds what an earlier run created and updates it.
public static class SetupUtil
{
    public const string ArtDir = "Assets/_Project/Art/ChronoBlade";
    public const string MatDir = ArtDir + "/Materials";
    public const string DataDir = "Assets/_Project/Data/ChronoBlade";
    public const string PrefabDir = "Assets/_Project/Prefabs/ChronoBlade";

    public static readonly Color Cyan = Hex("#00E5FF");
    public static readonly Color Magenta = Hex("#FF2BD6");
    public static readonly Color Lime = Hex("#B6FF2B");
    public static readonly Color Orange = Hex("#FF6A00");

    public static Color Hex(string hex) =>
        ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static Material LoadOrCreateMaterial(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader) m.shader = shader;
        return m;
    }

    // URP Lit with HDR emission; emission also contributes to baked GI
    public static Material EmissiveLit(string name, Color color, float intensity,
                                       float baseDim = 0.25f)
    {
        var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat",
                                     Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color * baseDim);
        m.SetColor("_EmissionColor", color * intensity);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material FromShader(string name, string shaderName)
    {
        var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat", Shader.Find(shaderName));
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Copies an existing material once (keeps its blend setup), then returns it
    public static Material CopyOf(string sourcePath, string name)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        EnsureFolder(MatDir);
        AssetDatabase.CopyAsset(sourcePath, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    public static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    public static Transform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) return t;
        t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    public static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

    // A primitive with no collider, no shadows, used for neon decoration
    public static GameObject NeonPrimitive(PrimitiveType type, string name,
                                           Transform parent, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    public static Light PointLight(string name, Transform parent, Vector3 worldPos,
                                   Color color, float range, float intensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        l.lightmapBakeType = LightmapBakeType.Mixed;
        return l;
    }

    public static Bounds RendererBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // --- serialized fields (private [SerializeField]s) ---
    public static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"{target.GetType().Name}.{field} not found"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Set(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Set(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetArray<T>(Object target, string field, IList<T> values)
        where T : Object
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Edit a prefab asset headlessly
    public static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // UI Toolkit panel drawn above every uGUI canvas (pause, results, credits, Rift screens)
    public static UnityEngine.UIElements.PanelSettings OverlayPanelSettings()
    {
        const string path = "Assets/_Project/UI/Toolkit/PausePanelSettings.asset";
        var panel = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(path);
        if (panel == null)
        {
            AssetDatabase.CopyAsset("Assets/_Project/UI/Toolkit/NeonPanelSettings.asset", path);
            panel = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(path);
        }
        panel.sortingOrder = 100;
        EditorUtility.SetDirty(panel);
        return panel;
    }

    public static UnityEngine.UIElements.UIDocument UiDocument(Transform parent, string name, string uxml)
    {
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var doc = go.AddComponent<UnityEngine.UIElements.UIDocument>();
        doc.panelSettings = OverlayPanelSettings();
        doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>(
            $"Assets/_Project/UI/Toolkit/{uxml}.uxml");
        return doc;
    }

    public static GameObject SceneObject(string path)
    {
        var go = GameObject.Find(path);
        if (go == null) Debug.LogError($"Scene object not found: {path}");
        return go;
    }
}
