using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static SetupUtil;

// Prologue "Aetheria Outskirts": a Unity Terrain around the ruins. Kael wakes
// in a valley south of the ruins and walks in through a new doorway in the
// start room. Sculpted from noise (flat under the ruins, steep valley sides,
// rolling hills beyond), painted with three generated layers (grass, dusty
// path, rock on steep slopes), with Kenney CC0 trees and rocks as terrain
// trees and a generated grass detail.
public static class TerrainPrologue
{
    public const string Root = "--- Prologue ---";
    private const string Dir = "Assets/_Project/Art/ChronoBlade/Terrain";
    private const string Kenney = "Assets/ThirdParty/Kenney/";
    private const float Size = 200f, MaxHeight = 40f, BaseY = -0.08f;
    private const int HeightRes = 257, SplatRes = 256, DetailRes = 256;

    // the walkable valley south of the start room, and the ruins' flat footprint
    private const float PathHalf = 6f, PathNorth = -24.5f, PathSouth = -64f;
    private static readonly Rect Path = Rect.MinMaxRect(-PathHalf, PathSouth, PathHalf, -20f);
    private static readonly Rect RuinsRect = Rect.MinMaxRect(-30f, -26.5f, 30f, 34.5f);
    public static readonly Vector3 Start = new(0f, 0.05f, -56f);

    public static void Build()
    {
        EnsureFolder(Dir);
        var old = GameObject.Find(Root);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(Root).transform;

        var terrain = CreateTerrain(root);
        OpenSouthDoor(root);
        Boundaries(root);
        PathLamps(root);
        SnapProps(terrain);
        MoveStart();
        // the flat Ground plane stays as the NavMesh floor; the terrain draws instead
        SceneObject("Level/Ground").GetComponent<MeshRenderer>().enabled = false;
    }

    // ---------------------------------------------------------------- shape
    private static float DistToRect(float x, float z, Rect r)
    {
        float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax);
        float dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private static float Fbm(float x, float z)
    {
        float sum = 0f, amp = 0.5f, f = 1f;
        for (int i = 0; i < 4; i++, amp *= 0.5f, f *= 2.1f)
            sum += amp * Mathf.PerlinNoise(x * f + 31.7f, z * f + 11.3f);
        return sum / 0.9375f;
    }

    // Height in metres above the ruins floor
    private static float Height(float x, float z)
    {
        float d = Mathf.Min(DistToRect(x, z, RuinsRect), DistToRect(x, z, Path));
        float n = Fbm(x * 0.025f, z * 0.025f);
        return Mathf.SmoothStep(0f, 1f, d / 7f) * (6f + 3f * n)          // steep valley sides
             + Mathf.SmoothStep(0f, 1f, (d - 7f) / 50f) * 18f * n;        // rolling hills beyond
    }

    private static Terrain CreateTerrain(Transform root)
    {
        string dataPath = Dir + "/Prologue_TerrainData.asset";
        AssetDatabase.DeleteAsset(dataPath);
        var data = new TerrainData { heightmapResolution = HeightRes };
        data.size = new Vector3(Size, MaxHeight, Size);
        AssetDatabase.CreateAsset(data, dataPath);

        var heights = new float[HeightRes, HeightRes];
        for (int z = 0; z < HeightRes; z++)
            for (int x = 0; x < HeightRes; x++)
                heights[z, x] = Height(WorldX(x, HeightRes - 1), WorldZ(z, HeightRes - 1)) / MaxHeight;
        data.SetHeights(0, 0, heights);

        Paint(data);
        Trees(data);
        Grass(data);

        var go = Terrain.CreateTerrainGameObject(data);
        go.name = "AetheriaOutskirts";
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(-Size / 2f, BaseY, -Size / 2f);
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI
            | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        go.layer = 10;   // Environment
        var terrain = go.GetComponent<Terrain>();
        terrain.materialTemplate = FromShader("M_Terrain", "Universal Render Pipeline/Terrain/Lit");
        // the fog ends at 75 m: no trees past 90 m, grass to 45 m at 60% density
        terrain.treeDistance = 90f;
        terrain.detailObjectDistance = 45f;
        terrain.detailObjectDensity = 0.6f;
        terrain.basemapDistance = 120f;
        terrain.drawInstanced = true;
        EditorUtility.SetDirty(data);
        return terrain;
    }

    private static float WorldX(int i, int max) => -Size / 2f + Size * i / max;
    private static float WorldZ(int i, int max) => -Size / 2f + Size * i / max;

    // ---------------------------------------------------------------- layers
    private static void Paint(TerrainData data)
    {
        data.terrainLayers = new[]
        {
            Layer("TL_Grass", Hex("#16302A"), Hex("#2C5236"), 7f),
            Layer("TL_Path", Hex("#3B302F"), Hex("#635248"), 5f),
            Layer("TL_Rock", Hex("#30323E"), Hex("#5A5E6E"), 9f),
        };
        data.alphamapResolution = SplatRes;
        var maps = new float[SplatRes, SplatRes, 3];
        for (int z = 0; z < SplatRes; z++)
            for (int x = 0; x < SplatRes; x++)
            {
                float wx = WorldX(x, SplatRes - 1), wz = WorldZ(z, SplatRes - 1);
                float steep = data.GetSteepness((float)x / (SplatRes - 1), (float)z / (SplatRes - 1));
                float rock = Mathf.SmoothStep(0f, 1f, (steep - 26f) / 14f);
                // a wobbly dirt track down the middle of the valley
                float wobble = (Mathf.PerlinNoise(wx * 0.15f, wz * 0.15f) - 0.5f) * 2.5f;
                float path = wz < PathNorth + 1f && wz > PathSouth + 2f
                    ? 1f - Mathf.SmoothStep(0f, 1f, (Mathf.Abs(wx + wobble) - 2.2f) / 1.5f) : 0f;
                path *= 1f - rock;
                float grass = Mathf.Max(0f, 1f - rock - path);
                maps[z, x, 0] = grass;
                maps[z, x, 1] = path;
                maps[z, x, 2] = rock;
            }
        data.SetAlphamaps(0, 0, maps);
    }

    private static TerrainLayer Layer(string name, Color dark, Color light, float tile)
    {
        var tex = NoiseTexture(name, dark, light);
        string path = $"{Dir}/{name}.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = tex;
        layer.tileSize = new Vector2(tile, tile);
        layer.smoothness = 0.1f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    // Tileable value-noise texture between two colours, with fine speckle
    private static Texture2D NoiseTexture(string name, Color dark, Color light)
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n, v = (float)y / n;
                float t = 0.75f * TileFbm(u, v, 4) + 0.25f * TileNoise(u, v, 64);
                px[y * n + x] = Color.Lerp(dark, light, t);
            }
        tex.SetPixels(px);
        return SavePng(tex, $"{Dir}/T_{name}.png", TextureWrapMode.Repeat, false);
    }

    // A clump of grass blades on transparent background (detail texture)
    private static Texture2D BladeTexture()
    {
        const int w = 64, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        var rng = new System.Random(7);
        for (int b = 0; b < 9; b++)
        {
            float baseX = 6 + rng.Next(w - 12), lean = (float)(rng.NextDouble() - 0.5) * 14f;
            float top = h * (0.55f + 0.45f * (float)rng.NextDouble()), width = 2.5f + (float)rng.NextDouble() * 2f;
            for (int y = 0; y < top; y++)
            {
                float t = y / top;
                float cx = baseX + lean * t * t, half = width * (1f - t);
                for (int x = Mathf.Max(0, (int)(cx - half)); x <= Mathf.Min(w - 1, (int)(cx + half)); x++)
                    px[y * w + x] = Color.Lerp(new Color(0.55f, 0.75f, 0.6f, 1f), Color.white, t);
            }
        }
        tex.SetPixels(px);
        return SavePng(tex, $"{Dir}/T_GrassBlade.png", TextureWrapMode.Clamp, true);
    }

    private static Texture2D SavePng(Texture2D tex, string path, TextureWrapMode wrap, bool alpha)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = wrap;
        imp.alphaIsTransparency = alpha;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    private static float TileNoise(float u, float v, int period)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
        x0 %= period;
        y0 %= period;
        return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0), Hash(x1, y0), fx),
                          Mathf.Lerp(Hash(x0, y1), Hash(x1, y1), fx), fy);
    }

    private static float TileFbm(float u, float v, int period)
    {
        float sum = 0f, amp = 0.5f;
        for (int i = 0; i < 4; i++, amp *= 0.5f, period *= 2)
            sum += amp * TileNoise(u, v, period);
        return sum / 0.9375f;
    }

    // ---------------------------------------------------------------- trees + grass
    private static readonly string[] TreeModels = { "tree_default", "tree_oak", "tree_pineRoundA", "rock_tallA", "rock_largeA" };

    private static void Trees(TerrainData data)
    {
        var protos = new TreePrototype[TreeModels.Length];
        for (int i = 0; i < protos.Length; i++)
            protos[i] = new TreePrototype { prefab = TreePrefab(TreeModels[i]) };
        data.treePrototypes = protos;

        var rng = new System.Random(495);
        var trees = new System.Collections.Generic.List<TreeInstance>();
        for (int tries = 0; tries < 2400 && trees.Count < 520; tries++)
        {
            float x = (float)rng.NextDouble() * Size - Size / 2f, z = (float)rng.NextDouble() * Size - Size / 2f;
            float d = Mathf.Min(DistToRect(x, z, RuinsRect), DistToRect(x, z, Path));
            if (d < 3.5f) continue;
            bool rock = rng.NextDouble() < 0.18;
            int proto = rock ? 3 + rng.Next(2) : rng.Next(3);
            float scale = rock ? 2.5f + (float)rng.NextDouble() * 3f : 6.5f + (float)rng.NextDouble() * 3.5f;
            trees.Add(new TreeInstance
            {
                prototypeIndex = proto,
                position = new Vector3((x + Size / 2f) / Size, Height(x, z) / MaxHeight, (z + Size / 2f) / Size),
                widthScale = scale,
                heightScale = scale,
                rotation = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                color = Color.white,
                lightmapColor = Color.white,
            });
        }
        data.SetTreeInstances(trees.ToArray(), true);
    }

    // Terrain trees need a LODGroup (or the Soft Occlusion shader): wrap each
    // Kenney model in a one-level LODGroup prefab
    private static GameObject TreePrefab(string model)
    {
        string dir = PrefabDir + "/Terrain";
        EnsureFolder(dir);
        var root = new GameObject("TT_" + model);
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kenney + model + ".fbx"), root.transform);
        root.AddComponent<LODGroup>().SetLODs(new[] { new LOD(0.01f, mesh.GetComponentsInChildren<Renderer>()) });
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/TT_{model}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void Grass(TerrainData data)
    {
        data.SetDetailResolution(DetailRes, 16);
        data.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                prototypeTexture = BladeTexture(),
                renderMode = DetailRenderMode.Grass,
                healthyColor = Hex("#3E8A5A"),
                dryColor = Hex("#2C5E6B"),
                minWidth = 0.6f, maxWidth = 1.1f,
                minHeight = 0.4f, maxHeight = 0.9f,
                noiseSpread = 0.4f,
            },
        };
        var layer = new int[DetailRes, DetailRes];
        for (int z = 0; z < DetailRes; z++)
            for (int x = 0; x < DetailRes; x++)
            {
                float wx = WorldX(x, DetailRes - 1), wz = WorldZ(z, DetailRes - 1);
                if (RuinsRect.Contains(new Vector2(wx, wz))) continue;
                float steep = data.GetSteepness((float)x / (DetailRes - 1), (float)z / (DetailRes - 1));
                bool onTrack = wz < PathNorth && Mathf.Abs(wx) < 2.8f;
                if (steep > 30f || onTrack) continue;
                layer[z, x] = Mathf.PerlinNoise(wx * 0.08f, wz * 0.08f) > 0.35f ? 5 : 1;
            }
        data.SetDetailLayer(0, 0, 0, layer);
    }

    // ---------------------------------------------------------------- level edits
    // The two middle wall tiles of the start room's south wall become an
    // 8 m doorway under a ProBuilder arch
    private static void OpenSouthDoor(Transform root)
    {
        var walls = SceneObject("Level/Walls").transform;
        for (int i = walls.childCount - 1; i >= 0; i--)
        {
            var w = walls.GetChild(i);
            Vector3 p = w.position;
            if (Mathf.Abs(p.z + 24f) < 0.2f && Mathf.Abs(Mathf.Abs(p.x) - 2f) < 0.2f)
                Object.DestroyImmediate(w.gameObject);
        }
        ProBuilderShapes.GateArch(root, new Vector3(0f, 0f, -24f), EmissiveLit("Neon_Cyan", Cyan, 4f));
    }

    // Invisible walls keep Kael in the valley (the slopes are too steep anyway)
    private static void Boundaries(Transform root)
    {
        var g = new GameObject("Boundaries").transform;
        g.SetParent(root, false);
        float len = PathNorth - PathSouth;
        Box(g, "West", new Vector3(-PathHalf - 0.5f, 3f, PathSouth + len / 2f), new Vector3(1f, 8f, len));
        Box(g, "East", new Vector3(PathHalf + 0.5f, 3f, PathSouth + len / 2f), new Vector3(1f, 8f, len));
        Box(g, "South", new Vector3(0f, 3f, PathSouth - 0.5f), new Vector3(PathHalf * 2f + 2f, 8f, 1f));
    }

    private static void Box(Transform parent, string name, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.layer = 10;   // Environment
        go.AddComponent<BoxCollider>().size = size;
    }

    private static void PathLamps(Transform root)
    {
        var g = new GameObject("PathLamps").transform;
        g.SetParent(root, false);
        var neon = EmissiveLit("Neon_Cyan", Cyan, 4f);
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var at = new Vector3(side * (PathHalf - 1.2f), 0f, -30f - i * 8f);
            ProBuilderShapes.Lamp(g, at, neon);
            PointLight("LampLight", g, at + Vector3.up * 2.3f, Cyan, 9f, 1.8f);
        }
    }

    // Trees, bushes and rocks outside the walls sit on the new slopes; any in
    // the valley path are cleared
    private static void SnapProps(Terrain terrain)
    {
        var nature = SceneObject("Level/Nature").transform;
        for (int i = nature.childCount - 1; i >= 0; i--)
        {
            var t = nature.GetChild(i);
            Vector3 p = t.position;
            if (p.z < PathNorth && Mathf.Abs(p.x) < PathHalf + 1.5f && p.z > PathSouth - 2f)
            {
                Object.DestroyImmediate(t.gameObject);
                continue;
            }
            if (DistToRect(p.x, p.z, RuinsRect) > 0f)
                t.position = new Vector3(p.x, terrain.SampleHeight(p) + BaseY - 0.15f, p.z);
        }
        foreach (Transform t in SceneObject("Level/Decor").transform)
        {
            Vector3 p = t.position;
            if (p.y < 0.5f && DistToRect(p.x, p.z, RuinsRect) > 0f)
                t.position = new Vector3(p.x, terrain.SampleHeight(p) + BaseY - 0.1f, p.z);
        }
    }

    private static void MoveStart()
    {
        var gameplay = SceneObject("--- Gameplay ---").transform;
        gameplay.Find("StartPoint").SetPositionAndRotation(Start, Quaternion.identity);
        gameplay.Find("Player").SetPositionAndRotation(Start, Quaternion.identity);
    }
}
