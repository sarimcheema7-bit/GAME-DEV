using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using Object = UnityEngine.Object;

// ProBuilder meshes for the set pieces: the shard altar daises and the
// Hollow King's throne platform in Ruins, the cover pillars and the central
// dais in the Chrono Rift. Each piece stays an editable ProBuilderMesh.
// Positions are the bottom centre of each shape; steps are 0.3 m (Kael's
// step offset is 0.4 m).
public static class ProBuilderShapes
{
    public const string Root = "ProBuilder";
    private const float Step = 0.3f;

    // Plain cool-grey stone (the KayKit material is a texture atlas, which
    // ProBuilder's box-projected UVs would smear)
    public static Material Stone
    {
        get
        {
            var m = SetupUtil.FromShader("PB_Stone", "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", SetupUtil.Hex("#4A4F63"));
            m.SetFloat("_Smoothness", 0.25f);
            return m;
        }
    }

    // Finish a generated shape: name, material, bottom-centre placement,
    // collider and static flags
    private static ProBuilderMesh Place(ProBuilderMesh pb, string name, Transform parent, Vector3 bottom,
                                        float yaw, Material mat, bool collider = true)
    {
        pb.gameObject.name = name;
        pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
        pb.ToMesh();
        pb.Refresh();
        UnityEditor.ProBuilder.EditorMeshUtility.Optimize(pb, true);   // + lightmap UVs for the bake
        var b = pb.GetComponent<MeshFilter>().sharedMesh.bounds;
        var rot = Quaternion.Euler(0f, yaw, 0f);
        pb.transform.SetParent(parent, false);
        pb.transform.SetPositionAndRotation(bottom - rot * new Vector3(b.center.x, b.min.y, b.center.z), rot);
        if (collider)
            pb.gameObject.AddComponent<MeshCollider>().sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
        GameObjectUtility.SetStaticEditorFlags(pb.gameObject, StaticEditorFlags.BatchingStatic
            | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return pb;
    }

    private static ProBuilderMesh Box(Vector3 size) => ShapeGenerator.GenerateCube(PivotLocation.Center, size);

    public static Transform Group(Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // ---------------------------------------------------------------- Ruins
    // A low octagonal ring around the altar (the altar model keeps its
    // footing) and four pylons with glowing tips in the element's colour
    public static void AltarDais(Transform parent, Vector3 at, string name, Material neon)
    {
        var g = Group(parent, name);
        Place(ShapeGenerator.GeneratePipe(PivotLocation.Center, 2.6f, 0.18f, 0.7f, 8, 0),
              "Ring", g, at, 22.5f, Stone);
        Place(ShapeGenerator.GeneratePipe(PivotLocation.Center, 2.3f, 0.02f, 0.08f, 8, 0),
              "Inlay", g, at + Vector3.up * 0.18f, 22.5f, neon, collider: false);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = at + Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(0f, 0.18f, 2.25f);
            Place(ShapeGenerator.GenerateCylinder(PivotLocation.Center, 6, 0.22f, 1.3f, 0, -1),
                  "Pylon", g, p, 0f, Stone);
            Place(ShapeGenerator.GenerateCone(PivotLocation.Center, 0.24f, 0.45f, 6),
                  "PylonTip", g, p + Vector3.up * 1.3f, 0f, neon, collider: false);
        }
    }

    // The throne: a two-step dais with stairs facing the room, a tall seat
    // back and two arched side screens, trimmed in neon. backCentre is the
    // foot of the back wall; the throne faces -Z.
    public static void ThronePlatform(Transform parent, Vector3 backCentre, Material neon)
    {
        var g = Group(parent, "ThronePlatform");
        Vector3 lower = backCentre + new Vector3(0f, 0f, -2.3f);    // 9 x 4.6, front edge at -4.6
        Vector3 upper = backCentre + new Vector3(0f, Step, -1.5f);  // 5.6 x 3, front edge at -3
        Place(Box(new Vector3(9f, Step, 4.6f)), "DaisLower", g, lower, 0f, Stone);
        Place(Box(new Vector3(5.6f, Step, 3f)), "DaisUpper", g, upper, 0f, Stone);

        Vector3 seat = backCentre + new Vector3(0f, 2f * Step, -0.9f);
        Place(Box(new Vector3(1.8f, 0.55f, 1.1f)), "Seat", g, seat, 0f, Stone);
        Place(Box(new Vector3(2.2f, 3.2f, 0.4f)), "SeatBack", g, seat + new Vector3(0f, 0f, 0.6f), 0f, Stone);
        Place(ShapeGenerator.GeneratePrism(PivotLocation.Center, new Vector3(2.2f, 0.9f, 0.4f)),
              "Crown", g, seat + new Vector3(0f, 3.2f, 0.6f), 0f, Stone);
        foreach (float side in new[] { -1f, 1f })
            Place(ShapeGenerator.GenerateArch(PivotLocation.Center, 180f, 1.2f, 0.3f, 0.35f, 10,
                                              true, true, true, true, true),
                  side < 0 ? "ArchLeft" : "ArchRight", g, upper + new Vector3(side * 2.1f, Step, 0.6f), 0f, Stone);

        // neon trim along the front edges of both steps and up the seat back
        Place(Box(new Vector3(9.02f, 0.05f, 0.05f)), "TrimLower", g,
              lower + new Vector3(0f, Step - 0.05f, -2.3f), 0f, neon, collider: false);
        Place(Box(new Vector3(5.62f, 0.05f, 0.05f)), "TrimUpper", g,
              upper + new Vector3(0f, Step - 0.05f, -1.5f), 0f, neon, collider: false);
        Place(Box(new Vector3(0.08f, 2.6f, 0.06f)), "TrimBack", g,
              seat + new Vector3(0f, 0.55f, 0.38f), 0f, neon, collider: false);
    }

    // ---------------------------------------------------------------- Prologue
    // Arch over the start room's south doorway (8 m opening), with a neon inner edge
    public static void GateArch(Transform parent, Vector3 at, Material neon)
    {
        var g = Group(parent, "GateArch");
        Place(ShapeGenerator.GenerateArch(PivotLocation.Center, 180f, 4.4f, 0.6f, 0.8f, 16,
                                          true, true, true, true, true), "Arch", g, at, 0f, Stone);
        Place(ShapeGenerator.GenerateArch(PivotLocation.Center, 180f, 3.82f, 0.05f, 0.82f, 16,
                                          true, false, false, false, false), "Neon", g, at, 0f, neon, collider: false);
    }

    // Hexagonal lamp post with a glowing tip, lighting the valley path
    public static void Lamp(Transform parent, Vector3 at, Material neon)
    {
        var g = new GameObject("Lamp").transform;
        g.SetParent(parent, false);
        g.position = at;
        Place(ShapeGenerator.GenerateCylinder(PivotLocation.Center, 6, 0.18f, 1.8f, 0, -1), "Post", g, at, 0f, Stone);
        Place(ShapeGenerator.GenerateCone(PivotLocation.Center, 0.22f, 0.5f, 6), "Tip", g,
              at + Vector3.up * 1.8f, 0f, neon, collider: false);
    }

    // ---------------------------------------------------------------- Rift
    // Octagonal cover pillar with a neon band and a flared cap
    public static void RiftPillar(Transform parent, Vector3 at, Material neon)
    {
        var g = new GameObject("PB_Pillar").transform;
        g.SetParent(parent, false);
        g.position = at;
        Place(ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 0.8f, 0.35f, 0, -1), "Base", g, at, 22.5f, Stone);
        Place(ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 0.6f, 3.2f, 2, -1), "Shaft", g,
              at + Vector3.up * 0.35f, 22.5f, Stone);
        Place(ShapeGenerator.GenerateCylinder(PivotLocation.Center, 8, 0.85f, 0.3f, 0, -1), "Cap", g,
              at + Vector3.up * 3.55f, 22.5f, Stone);
        Place(ShapeGenerator.GeneratePipe(PivotLocation.Center, 0.66f, 0.12f, 0.08f, 8, 0), "Band", g,
              at + Vector3.up * 1.6f, 22.5f, neon, collider: false);
    }

    // A walkable octagonal step around the core seal
    public static void RiftDais(Transform parent, Material neon)
    {
        var g = new GameObject("PB_CoreDais").transform;
        g.SetParent(parent, false);
        Place(ShapeGenerator.GeneratePipe(PivotLocation.Center, 3.6f, 0.15f, 2.2f, 8, 0), "Step", g, Vector3.zero, 22.5f, Stone);
        Place(ShapeGenerator.GeneratePipe(PivotLocation.Center, 3.62f, 0.04f, 0.08f, 8, 0), "Rim", g,
              Vector3.up * 0.15f, 22.5f, neon, collider: false);
    }
}
