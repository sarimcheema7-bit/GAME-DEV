using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Phase 6: on-screen touch controls for the Android build. Builds
// Resources/TouchControls.prefab (spawned at runtime by TouchControls on
// mobile), so Ruins and the generated Chrono Rift scene need no changes.
// Layout: 1920x1080 reference, scaled by height; landscape only.
public static class TouchSetup
{
    private const string SpriteDir = SetupUtil.ArtDir + "/Touch";
    private const string PrefabPath = "Assets/_Project/Resources/TouchControls.prefab";

    private static readonly Color Fill = new(0.02f, 0.06f, 0.12f, 0.45f);
    private static TMP_FontAsset font;
    private static Sprite disc, ring;

    [MenuItem("ChronoBlade/Setup/Phase 6 - Touch Controls")]
    public static void Run()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/Inter SDF.asset");
        disc = CircleSprite("TouchDisc", 0f);
        ring = CircleSprite("TouchRing", 0.82f);

        var root = new GameObject("TouchControls", typeof(RectTransform), typeof(Canvas),
                                  typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;   // over the HUD, under the UI Toolkit menus
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;   // buttons keep their size on wide phones
        var rt = (RectTransform)root.transform;

        var gameplay = Group(rt, "Gameplay");

        // Look area first: everything after it is drawn (and hit) on top
        var look = Area(gameplay, "LookArea", new Vector2(0.38f, 0f), new Vector2(1f, 1f));
        look.gameObject.AddComponent<TouchLookArea>();

        var move = Area(gameplay, "MoveArea", new Vector2(0f, 0f), new Vector2(0.38f, 0.8f));
        move.pivot = Vector2.zero;   // the joystick works in bottom-left local space
        var ringRt = Circle(move, "Ring", ring, SetupUtil.Cyan * new Color(1f, 1f, 1f, 0.8f), 260f,
                            Vector2.zero, new Vector2(360f, 340f));   // above the item slots
        ringRt.gameObject.AddComponent<CanvasGroup>();
        var knob = Circle(ringRt, "Knob", disc, SetupUtil.Cyan * new Color(1f, 1f, 1f, 0.55f), 120f,
                          new Vector2(0.5f, 0.5f), Vector2.zero);
        var stick = move.gameObject.AddComponent<TouchJoystick>();
        SetupUtil.Set(stick, "ring", ringRt);
        SetupUtil.Set(stick, "knob", knob);

        var bottomLeft = Vector2.zero;
        var bottomRight = new Vector2(1f, 0f);
        Button(gameplay, "Run", "RUN", "<Gamepad>/leftStickPress", bottomLeft, new Vector2(520f, 110f), 120f, SetupUtil.Cyan);

        Button(gameplay, "Attack", "ATTACK", "<Gamepad>/buttonWest", bottomRight, new Vector2(-250f, 230f), 190f, SetupUtil.Magenta);
        Button(gameplay, "Dash", "DASH", "<Gamepad>/buttonEast", bottomRight, new Vector2(-445f, 120f), 130f, SetupUtil.Cyan);
        Button(gameplay, "Jump", "JUMP", "<Gamepad>/buttonSouth", bottomRight, new Vector2(-95f, 400f), 125f, SetupUtil.Lime);
        Button(gameplay, "Rewind", "REWIND", "<Gamepad>/rightShoulder", bottomRight, new Vector2(-265f, 475f), 115f, SetupUtil.Magenta);
        Button(gameplay, "StanceFire", "FIRE", "<Gamepad>/dpad/left", bottomRight, new Vector2(-90f, 570f), 100f, SetupUtil.Orange);
        Button(gameplay, "StanceIce", "ICE", "<Gamepad>/dpad/up", bottomRight, new Vector2(-90f, 695f), 100f, SetupUtil.Cyan);
        Button(gameplay, "StanceLightning", "VOLT", "<Gamepad>/dpad/right", bottomRight, new Vector2(-90f, 820f), 100f, SetupUtil.Hex("#FFE23D"));

        // Interact also advances dialogue (and drinks a potion, like Y on a gamepad)
        var interact = Button(rt, "Interact", "USE", "<Gamepad>/buttonNorth", bottomRight, new Vector2(-445f, 320f), 115f, SetupUtil.Lime);
        var pause = Button(rt, "Pause", "II", "<Gamepad>/start", Vector2.one, new Vector2(-430f, -80f), 100f, Color.white);   // left of the score

        var controls = root.AddComponent<TouchControls>();
        SetupUtil.Set(controls, "gameplay", gameplay.gameObject);
        SetupUtil.Set(controls, "interact", interact.gameObject);
        SetupUtil.Set(controls, "pause", pause.gameObject);
        SetupUtil.Set(controls, "pauseLabel", pause.GetComponentInChildren<TextMeshProUGUI>());

        SetupUtil.EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[TouchSetup] " + PrefabPath + " built");
    }

    private static RectTransform Group(RectTransform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Invisible touch zone (raycast target only)
    private static RectTransform Area(RectTransform parent, string name, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        return rt;
    }

    private static RectTransform Circle(RectTransform parent, string name, Sprite sprite, Color color,
                                        float size, Vector2 anchor, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static RectTransform Button(RectTransform parent, string name, string label, string path,
                                        Vector2 anchor, Vector2 pos, float size, Color accent)
    {
        var rt = Circle(parent, name, disc, Fill, size, anchor, pos);
        var face = rt.GetComponent<Image>();
        face.raycastTarget = true;   // the whole square takes the touch: forgiving for thumbs
        Circle(rt, "Ring", ring, accent, size, new Vector2(0.5f, 0.5f), Vector2.zero);

        var text = NeonSetup.Label(rt, "Label", font, Mathf.Clamp(size * 0.17f, 18f, 30f), accent, Vector2.zero);
        text.rectTransform.sizeDelta = new Vector2(size, size * 0.4f);
        text.fontStyle = FontStyles.Bold;
        text.text = label;

        var button = rt.gameObject.AddComponent<TouchButton>();
        SetupUtil.Set(button, "buttonPath", path);
        SetupUtil.Set(button, "face", face);
        return rt;
    }

    // Anti-aliased white disc (inner = 0) or ring (inner = hole radius, 0..1) sprite
    private static Sprite CircleSprite(string name, float inner)
    {
        string path = $"{SpriteDir}/{name}.png";
        if (!File.Exists(path))
        {
            SetupUtil.EnsureFolder(SpriteDir);
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f, edge = 1.5f / r;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r;
                float a = Mathf.Clamp01((1f - d) / edge);
                if (inner > 0f) a *= Mathf.Clamp01((d - inner) / edge);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
