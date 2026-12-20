using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Graphing;
using UnityEditor.Rendering.Universal;
using UnityEditor.Rendering.Universal.ShaderGraph;
using UnityEditor.ShaderGraph;
using UnityEditor.ShaderGraph.Drawing;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

// Generates ChronoBlade's Shader Graphs (Phase 5.5) through Shader Graph's
// own GraphData API, so they open and edit like hand-made graphs:
//   SG_Hologram        ECHO — Fresnel rim + scrolling scanlines + flicker (URP Unlit, transparent)
//   SG_Dissolve        bone pieces on enemy death — noise dissolve with an emissive edge (URP Lit, alpha clip)
//   SG_ElementalBlade  Kael's blade — scrolling emissive noise tinted by the stance colour (URP Unlit)
//   SG_VhsRewind       full-screen "VHS rewind" pass — colour split, tearing, scanlines (URP Fullscreen)
// This editor-only assembly is named Unity.AI.Assistant.Bridge.Editor because
// Shader Graph and URP grant that name access to their internal graph API;
// the generated .shadergraph files don't depend on it.
static class ChronoShaderGraphs
{
    public const string Dir = "Assets/_Project/Art/ChronoBlade/Shaders/Graphs";

    [MenuItem("ChronoBlade/Setup/Generate Shader Graphs")]
    public static void GenerateAll()
    {
        if (!AssetDatabase.IsValidFolder(Dir))
        {
            AssetDatabase.CreateFolder("Assets/_Project/Art/ChronoBlade/Shaders", "Graphs");
        }
        Hologram();
        Dissolve();
        Blade();
        VhsRewind();
        AssetDatabase.Refresh();
        Debug.Log("ChronoBlade Shader Graphs generated in " + Dir);
    }

    // ================================================================ graphs
    private static void Hologram()
    {
        var target = Urp(typeof(UniversalUnlitSubTarget));
        target.surfaceType = SurfaceType.Transparent;
        target.alphaMode = AlphaMode.Additive;
        target.renderFace = RenderFace.Both;
        var g = NewGraph(target, BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal,
                         BlockFields.VertexDescription.Tangent, BlockFields.SurfaceDescription.BaseColor,
                         BlockFields.SurfaceDescription.Alpha);

        var color = Prop(g, ColorProp("Color", "_BaseColor", new Color(0.3f, 2.2f, 2.6f, 1f), hdr: true), new Vector2(-900, -260));
        var density = Prop(g, FloatProp("Scanline Density", "_ScanDensity", 18f), new Vector2(-900, -160));
        var speed = Prop(g, FloatProp("Scanline Speed", "_ScanSpeed", 1.5f), new Vector2(-900, -100));
        var flicker = Prop(g, FloatProp("Flicker", "_Flicker", 0.18f), new Vector2(-900, -40));
        var power = Prop(g, FloatProp("Fresnel Power", "_FresnelPower", 2.2f), new Vector2(-900, 40));

        var fresnel = Add(g, new FresnelNode(), new Vector2(-620, 40));
        Link(g, power, null, fresnel, "Power");
        var position = Add(g, new PositionNode(), new Vector2(-900, 140));   // world space by default
        var time = Add(g, new TimeNode(), new Vector2(-900, 260));
        var noise = Add(g, new NoiseNode(), new Vector2(-620, 220));

        var fn = Fn(g, "ChronoHologram", @"
float scan = frac(Position.y * Density - Time * Speed);
float scanline = smoothstep(0.0, 0.12, scan) * (1.0 - smoothstep(0.45, 0.6, scan));
float flick = 1.0 - Flicker * (0.5 + 0.5 * sin(Time * 37.0)) * step(0.55, frac(Time * 3.1));
float grain = 0.85 + 0.3 * Noise;
float rim = saturate(Fresnel);
OutColor = Color.rgb * (rim * 1.6 + 0.25 + scanline * 0.5) * flick * grain;
OutAlpha = saturate((rim * 0.9 + 0.18 + scanline * 0.35) * flick) * Color.a;",
            new[] { ("Fresnel", 1), ("Position", 3), ("Time", 1), ("Noise", 1), ("Color", 4), ("Density", 1), ("Speed", 1), ("Flicker", 1) },
            new[] { ("OutColor", 3), ("OutAlpha", 1) }, new Vector2(-300, 0));
        Link(g, fresnel, "Out", fn, "Fresnel");
        Link(g, position, "Out", fn, "Position");
        Link(g, time, "Time", fn, "Time");
        Link(g, noise, "Out", fn, "Noise");
        Link(g, color, null, fn, "Color");
        Link(g, density, null, fn, "Density");
        Link(g, speed, null, fn, "Speed");
        Link(g, flicker, null, fn, "Flicker");
        ToBlock(g, fn, "OutColor", BlockFields.SurfaceDescription.BaseColor);
        ToBlock(g, fn, "OutAlpha", BlockFields.SurfaceDescription.Alpha);
        Save(g, "SG_Hologram");
    }

    private static void Dissolve()
    {
        var target = Urp(typeof(UniversalLitSubTarget));
        target.alphaClip = true;
        var g = NewGraph(target, BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal,
                         BlockFields.VertexDescription.Tangent, BlockFields.SurfaceDescription.BaseColor,
                         BlockFields.SurfaceDescription.NormalTS, BlockFields.SurfaceDescription.Metallic,
                         BlockFields.SurfaceDescription.Smoothness, BlockFields.SurfaceDescription.Emission,
                         BlockFields.SurfaceDescription.Occlusion, BlockFields.SurfaceDescription.Alpha,
                         BlockFields.SurfaceDescription.AlphaClipThreshold);

        var baseColor = Prop(g, ColorProp("Base Color", "_BaseColor", new Color(0.91f, 0.89f, 0.82f, 1f), hdr: false), new Vector2(-900, -200));
        var dissolve = Prop(g, FloatProp("Dissolve", "_Dissolve", 0f, slider: true), new Vector2(-900, -120));
        var edgeColor = Prop(g, ColorProp("Edge Color", "_EdgeColor", new Color(0f, 2.7f, 3f, 1f), hdr: true), new Vector2(-900, -60));
        var edgeWidth = Prop(g, FloatProp("Edge Width", "_EdgeWidth", 0.08f), new Vector2(-900, 0));
        var scale = Prop(g, FloatProp("Noise Scale", "_NoiseScale", 18f), new Vector2(-900, 60));

        var noise = Add(g, new NoiseNode(), new Vector2(-620, 60));
        Link(g, scale, null, noise, "Scale");

        var fn = Fn(g, "ChronoDissolve", @"
float d = Noise - Dissolve * 1.05;
float edge = 1.0 - smoothstep(0.0, EdgeWidth, d);
Albedo = BaseColor.rgb;
Emission = EdgeColor.rgb * edge * step(0.001, Dissolve);
Alpha = d + 0.5;",
            new[] { ("Noise", 1), ("Dissolve", 1), ("EdgeWidth", 1), ("EdgeColor", 4), ("BaseColor", 4) },
            new[] { ("Albedo", 3), ("Emission", 3), ("Alpha", 1) }, new Vector2(-300, 0));
        Link(g, noise, "Out", fn, "Noise");
        Link(g, dissolve, null, fn, "Dissolve");
        Link(g, edgeWidth, null, fn, "EdgeWidth");
        Link(g, edgeColor, null, fn, "EdgeColor");
        Link(g, baseColor, null, fn, "BaseColor");
        ToBlock(g, fn, "Albedo", BlockFields.SurfaceDescription.BaseColor);
        ToBlock(g, fn, "Emission", BlockFields.SurfaceDescription.Emission);
        ToBlock(g, fn, "Alpha", BlockFields.SurfaceDescription.Alpha);   // clip threshold stays 0.5
        Save(g, "SG_Dissolve");
    }

    private static void Blade()
    {
        var target = Urp(typeof(UniversalUnlitSubTarget));
        var g = NewGraph(target, BlockFields.VertexDescription.Position, BlockFields.VertexDescription.Normal,
                         BlockFields.VertexDescription.Tangent, BlockFields.SurfaceDescription.BaseColor);

        // _BaseColor / _EmissionColor: the names EnergyBlade sets per stance
        var baseColor = Prop(g, ColorProp("Base Color", "_BaseColor", new Color(0f, 0.9f, 1f, 1f), hdr: false), new Vector2(-1000, -200));
        var emission = Prop(g, ColorProp("Emission Color", "_EmissionColor", new Color(0f, 3.6f, 4f, 1f), hdr: true), new Vector2(-1000, -140));
        var speed = Prop(g, FloatProp("Scroll Speed", "_ScrollSpeed", 1.6f), new Vector2(-1000, -60));
        var scale = Prop(g, FloatProp("Noise Scale", "_NoiseScale", 9f), new Vector2(-1000, 0));

        var uv = Add(g, new UVNode(), new Vector2(-1000, 80));
        var time = Add(g, new TimeNode(), new Vector2(-1000, 180));
        var scroll = Fn(g, "ChronoBladeScroll", @"
UVA = UV.xy * float2(1.0, 3.0) + float2(0.0, -Time * Speed);
UVB = UV.xy * float2(2.0, 5.0) + float2(Time * Speed * 0.3, -Time * Speed * 1.7);",
            new[] { ("UV", 4), ("Time", 1), ("Speed", 1) }, new[] { ("UVA", 2), ("UVB", 2) }, new Vector2(-700, 100));
        Link(g, uv, "Out", scroll, "UV");
        Link(g, time, "Time", scroll, "Time");
        Link(g, speed, null, scroll, "Speed");

        var noiseA = Add(g, new NoiseNode(), new Vector2(-450, 40));
        var noiseB = Add(g, new NoiseNode(), new Vector2(-450, 200));
        Link(g, scroll, "UVA", noiseA, "UV");
        Link(g, scroll, "UVB", noiseB, "UV");
        Link(g, scale, null, noiseA, "Scale");
        Link(g, scale, null, noiseB, "Scale");

        var fn = Fn(g, "ChronoBlade", @"
float n = NoiseA * 0.65 + NoiseB * 0.35;
OutColor = Emission.rgb * (0.7 + 0.6 * n * n) + Base.rgb * 0.15;",
            new[] { ("NoiseA", 1), ("NoiseB", 1), ("Emission", 4), ("Base", 4) }, new[] { ("OutColor", 3) }, new Vector2(-180, 0));
        Link(g, noiseA, "Out", fn, "NoiseA");
        Link(g, noiseB, "Out", fn, "NoiseB");
        Link(g, emission, null, fn, "Emission");
        Link(g, baseColor, null, fn, "Base");
        ToBlock(g, fn, "OutColor", BlockFields.SurfaceDescription.BaseColor);
        Save(g, "SG_ElementalBlade");
    }

    private static void VhsRewind()
    {
        var target = Urp(typeof(UniversalFullscreenSubTarget));
        var g = NewGraph(target, BlockFields.SurfaceDescription.BaseColor, BlockFields.SurfaceDescription.Alpha);

        // global (not per material): PlayerRewind's VHS driver sets it with Shader.SetGlobalFloat
        var intensityProp = FloatProp("VHS Intensity", "_VhsIntensity", 0f);
        intensityProp.generatePropertyBlock = false;
        intensityProp.overrideHLSLDeclaration = true;
        intensityProp.hlslDeclarationOverride = HLSLDeclaration.Global;
        var intensity = Prop(g, intensityProp, new Vector2(-1000, -100));

        var screen = Add(g, new ScreenPositionNode(), new Vector2(-1000, 0));
        var time = Add(g, new TimeNode(), new Vector2(-1000, 120));
        var uvs = Fn(g, "ChronoVhsUV", @"
float2 uv = ScreenUV.xy;
float band = step(0.82, frac(sin(floor(uv.y * 24.0 + Time * 9.0) * 43758.5) * 0.5 + 0.5));
float tear = band * (frac(sin(Time * 91.7) * 12345.6) - 0.5) * 0.06 * Intensity;
float wobble = sin(uv.y * 90.0 + Time * 30.0) * 0.0025 * Intensity;
float2 baseUV = float2(uv.x + tear + wobble, uv.y);
float split = 0.008 * Intensity;
UVR = float4(baseUV + float2(split, 0.0), 0.0, 1.0);
UVG = float4(baseUV, 0.0, 1.0);
UVB = float4(baseUV - float2(split, 0.0), 0.0, 1.0);
Scan = 0.5 + 0.5 * sin((uv.y + Time * 0.35) * 700.0);",
            new[] { ("ScreenUV", 4), ("Time", 1), ("Intensity", 1) },
            new[] { ("UVR", 4), ("UVG", 4), ("UVB", 4), ("Scan", 1) }, new Vector2(-700, 0));
        Link(g, screen, "Out", uvs, "ScreenUV");
        Link(g, time, "Time", uvs, "Time");
        Link(g, intensity, null, uvs, "Intensity");

        AbstractMaterialNode Sample(string uvName, float y)
        {
            var s = Add(g, new UniversalSampleBufferNode { bufferType = UniversalSampleBufferNode.BufferType.BlitSource }, new Vector2(-400, y));
            g.Connect(uvs.GetOutputSlots<MaterialSlot>().First(x => x.RawDisplayName() == uvName).slotReference, s.GetSlotReference(0));
            return s;
        }
        var r = Sample("UVR", -120);
        var gr = Sample("UVG", 20);
        var b = Sample("UVB", 160);

        var combine = Fn(g, "ChronoVhsCombine", @"
float3 col = float3(R.r, G.g, B.b);
float grain = frac(sin(dot(ScreenUV.xy * 1000.0 + Time, float2(12.9898, 78.233))) * 43758.5453);
col *= 1.0 - Intensity * 0.18 * Scan;
col += (grain - 0.5) * 0.06 * Intensity;
col = lerp(col, col * float3(0.85, 1.05, 1.2), Intensity * 0.5);
OutColor = col;",
            new[] { ("R", 4), ("G", 4), ("B", 4), ("Scan", 1), ("Intensity", 1), ("ScreenUV", 4), ("Time", 1) },
            new[] { ("OutColor", 3) }, new Vector2(-100, 0));
        g.Connect(r.GetSlotReference(2), combine.GetInputSlots<MaterialSlot>().First(x => x.RawDisplayName() == "R").slotReference);
        g.Connect(gr.GetSlotReference(2), combine.GetInputSlots<MaterialSlot>().First(x => x.RawDisplayName() == "G").slotReference);
        g.Connect(b.GetSlotReference(2), combine.GetInputSlots<MaterialSlot>().First(x => x.RawDisplayName() == "B").slotReference);
        Link(g, uvs, "Scan", combine, "Scan");
        Link(g, intensity, null, combine, "Intensity");
        Link(g, screen, "Out", combine, "ScreenUV");
        Link(g, time, "Time", combine, "Time");
        ToBlock(g, combine, "OutColor", BlockFields.SurfaceDescription.BaseColor);
        Save(g, "SG_VhsRewind");
    }

    // ================================================================ helpers
    private static UniversalTarget Urp(Type subTarget)
    {
        var t = (UniversalTarget)Activator.CreateInstance(typeof(UniversalTarget));
        t.TrySetActiveSubTarget(subTarget);
        return t;
    }

    private static GraphData NewGraph(Target target, params BlockFieldDescriptor[] blocks)
    {
        var g = new GraphData();
        g.AddContexts();
        g.InitializeOutputs(new[] { target }, blocks);
        g.AddCategory(CategoryData.DefaultCategory());
        g.path = "ChronoBlade";
        return g;
    }

    private static void Save(GraphData g, string name)
    {
        string path = $"{Dir}/{name}.shadergraph";
        FileUtilities.WriteShaderGraphToDisk(path, g);
        AssetDatabase.ImportAsset(path);
    }

    private static T Add<T>(GraphData g, T node, Vector2 pos) where T : AbstractMaterialNode
    {
        var d = node.drawState;
        d.position = new Rect(pos, Vector2.zero);
        node.drawState = d;
        g.AddNode(node);
        return node;
    }

    private static PropertyNode Prop(GraphData g, AbstractShaderProperty p, Vector2 pos)
    {
        g.AddGraphInput(p);
        var n = new PropertyNode { property = p };
        return Add(g, n, pos);
    }

    private static ColorShaderProperty ColorProp(string name, string reference, Color value, bool hdr)
    {
        var p = new ColorShaderProperty { displayName = name, value = value, colorMode = hdr ? ColorMode.HDR : ColorMode.Default };
        p.overrideReferenceName = reference;
        return p;
    }

    private static Vector1ShaderProperty FloatProp(string name, string reference, float value, bool slider = false)
    {
        var p = new Vector1ShaderProperty { displayName = name, value = value };
        if (slider)
        {
            p.floatType = FloatType.Slider;
            p.rangeValues = new Vector2(0f, 1f);
        }
        p.overrideReferenceName = reference;
        return p;
    }

    // Custom Function node (inline HLSL); the function name gets the _float suffix
    private static CustomFunctionNode Fn(GraphData g, string name, string body,
        (string name, int dims)[] inputs, (string name, int dims)[] outputs, Vector2 pos)
    {
        var n = new CustomFunctionNode
        {
            sourceType = HlslSourceType.String,
            functionName = name,
            functionBody = body.Trim(),
        };
        int id = 0;
        foreach (var (inName, dims) in inputs) n.AddSlot(Slot(id++, inName, SlotType.Input, dims));
        foreach (var (outName, dims) in outputs) n.AddSlot(Slot(id++, outName, SlotType.Output, dims));
        return Add(g, n, pos);
    }

    private static MaterialSlot Slot(int id, string name, SlotType type, int dims) => dims switch
    {
        1 => new Vector1MaterialSlot(id, name, name, type, 0f),
        2 => new Vector2MaterialSlot(id, name, name, type, Vector2.zero),
        3 => new Vector3MaterialSlot(id, name, name, type, Vector3.zero),
        _ => new Vector4MaterialSlot(id, name, name, type, Vector4.zero),
    };

    // outName null: the node's first output (property nodes)
    private static void Link(GraphData g, AbstractMaterialNode from, string outName, AbstractMaterialNode to, string inName)
    {
        var outs = from.GetOutputSlots<MaterialSlot>().ToList();
        var o = outName == null ? outs[0] : outs.First(s => s.RawDisplayName() == outName);
        var i = to.GetInputSlots<MaterialSlot>().First(s => s.RawDisplayName() == inName);
        g.Connect(o.slotReference, i.slotReference);
    }

    private static void ToBlock(GraphData g, AbstractMaterialNode from, string outName, BlockFieldDescriptor block)
    {
        var b = g.GetNodes<BlockNode>().First(n => n.descriptor == block);
        var o = from.GetOutputSlots<MaterialSlot>().First(s => s.RawDisplayName() == outName);
        g.Connect(o.slotReference, b.GetSlotReference(0));
    }
}
