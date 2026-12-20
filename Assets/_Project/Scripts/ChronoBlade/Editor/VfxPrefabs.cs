using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static SetupUtil;

// Particle-system prefabs for Phase 5.5 (all spawned through VfxPool or
// toggled as children, never Instantiate/Destroy at runtime). White start
// colours where VfxPool tints them per element.
public static class VfxPrefabs
{
    public const string VfxDir = PrefabDir + "/VFX";

    private static Material Additive => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Additive.mat");
    private static Material Ring => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Ring.mat");

    public static GameObject FireBurn, IceShards, LightningSparks, RewindTrail, PortalSpawn, RoarShockwave;

    public static void Build()
    {
        EnsureFolder(VfxDir);
        FireBurn = Save("VFX_FireBurn", FireBurnFx);
        IceShards = Save("VFX_IceShards", IceShardsFx);
        LightningSparks = Save("VFX_LightningSparks", LightningSparksFx);
        RewindTrail = Save("VFX_RewindTrail", RewindStreamFx);
        PortalSpawn = Save("VFX_PortalSpawn", PortalSpawnFx);
        RoarShockwave = Save("VFX_RoarShockwave", RoarShockwaveFx);
    }

    private static GameObject Save(string name, System.Action<GameObject> build)
    {
        var go = new GameObject(name);
        build(go);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{VfxDir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------------------------------------------------------------- builders
    private static ParticleSystem Particles(GameObject go, Material mat, float lifetime, float speed,
                                         float size, int max, bool loop)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = loop ? 1f : 0.6f;
        main.loop = loop;
        main.playOnAwake = !loop;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = Color.white;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        FadeOut(ps);
        return ps;
    }

    private static void Burst(ParticleSystem ps, int count)
    {
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    private static void FadeOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    private static void Shrink(ParticleSystem ps)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
    }

    // Looping embers rising off a burning skeleton (StatusEffects.burnFx)
    private static void FireBurnFx(GameObject go)
    {
        var ps = Particles(go, Additive, 0.8f, 0.6f, 0.18f, 60, true);
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(Orange, Hex("#FFD23F"));
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.gravityModifier = -0.4f;
        var emission = ps.emission;
        emission.rateOverTime = 28f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        Shrink(ps);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 1.5f;
    }

    // Ice element hit: stretched crystal shards flung outward, falling with gravity
    private static void IceShardsFx(GameObject go)
    {
        var ps = Particles(go, Additive, 0.6f, 6f, 0.12f, 24, false);
        var main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.gravityModifier = 1.2f;
        Burst(ps, 18);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.06f;
        r.lengthScale = 2f;
        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.bounce = 0.3f;
        collision.lifetimeLoss = 0.3f;
        collision.quality = ParticleSystemCollisionQuality.Low;
    }

    // Lightning element hit: fast, short, jittering sparks
    private static void LightningSparksFx(GameObject go)
    {
        var ps = Particles(go, Additive, 0.25f, 9f, 0.07f, 40, false);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 12f);
        Burst(ps, 30);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.04f;
        r.lengthScale = 1f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 3f;
        noise.frequency = 6f;
        noise.quality = ParticleSystemNoiseQuality.Low;
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 2f;
        limit.dampen = 0.25f;
    }

    // Cyan afterimage stream behind Kael while he rewinds (RewindTrailFx)
    private static void RewindStreamFx(GameObject go)
    {
        var ps = Particles(go, Additive, 0.5f, 0f, 0.5f, 120, true);
        var main = ps.main;
        main.startColor = Cyan;
        main.useUnscaledTime = true;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 6f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.5f, 1.6f, 0.3f);
        go.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Shrink(ps);
    }

    // Rift portal spawn: ring flash on the ground plus a column of motes
    private static void PortalSpawnFx(GameObject go)
    {
        var ring = Particles(go, Ring, 0.5f, 0f, 1f, 2, false);
        Burst(ring, 1);
        ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        var size = ring.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(3.5f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
        var shape = ring.shape;
        shape.enabled = false;

        var column = new GameObject("Column");
        column.transform.SetParent(go.transform, false);
        var motes = Particles(column, Additive, 0.9f, 0f, 0.15f, 50, false);
        var main = motes.main;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        Burst(motes, 40);
        var cshape = motes.shape;
        cshape.shapeType = ParticleSystemShapeType.Circle;
        cshape.radius = 0.9f;
        cshape.rotation = new Vector3(-90f, 0f, 0f);
        var vel = motes.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);   // all axes in the same (two-constant) mode
        vel.y = new ParticleSystem.MinMaxCurve(2f, 4f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.radial = new ParticleSystem.MinMaxCurve(-0.6f);
    }

    // Boss phase-2 roar: two expanding ground rings and a dust kick
    private static void RoarShockwaveFx(GameObject go)
    {
        var ring = Particles(go, Ring, 0.7f, 0f, 1f, 4, false);
        var emission = ring.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(0.18f, 1) });
        ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        var size = ring.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(14f, AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f));
        var shape = ring.shape;
        shape.enabled = false;

        var dust = new GameObject("Dust");
        dust.transform.SetParent(go.transform, false);
        var dustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/VFX/M_VFX_Dust.mat");
        var d = Particles(dust, dustMat != null ? dustMat : Additive, 0.9f, 8f, 0.9f, 60, false);
        var main = d.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        Burst(d, 48);
        var dshape = d.shape;
        dshape.shapeType = ParticleSystemShapeType.Circle;
        dshape.radius = 0.8f;
        dshape.radiusThickness = 0f;
        dshape.rotation = new Vector3(-90f, 0f, 0f);
        var limit = d.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 1f;
        limit.dampen = 0.2f;
    }
}
