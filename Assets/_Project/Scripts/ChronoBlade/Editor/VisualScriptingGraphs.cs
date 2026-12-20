using System;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using static SetupUtil;

// The two Visual Scripting features, generated as Script Graph assets and
// attached to their prefabs with a Script Machine:
//  - VS_LoreLogRead: "Read" custom event -> show the log -> the story counts
//    it (points + save) -> hide the tablet
//  - VS_JumpPad: On Trigger Enter -> Kael? launch : rigidbody? AddForce,
//    tuned through Object variables on the pad
// Open them in Window > Visual Scripting > Visual Scripting Graph.
public static class VisualScriptingGraphs
{
    public const string Dir = "Assets/_Project/VisualScripting";

    private static ScriptGraphAsset jumpPadGraph;

    // Graph assets first: CoverageSetup builds them before PlaceProps, whose
    // jump pad prefab calls AttachJumpPad while it is being built
    public static void BuildAssets()
    {
        EnsureFolder(Dir);
        var read = Graph("VS_LoreLogRead", LoreLogRead);
        jumpPadGraph = Graph("VS_JumpPad", JumpPad);
        EditPrefab(PrefabDir + "/DataLog.prefab", root => Attach(root, read));
    }

    public static void AttachJumpPad(GameObject root)
    {
        Attach(root, jumpPadGraph);
        var vars = GetOrAdd<Variables>(root).declarations;
        vars.Set("launchSpeed", 13f);       // Kael's launch speed, m/s
        vars.Set("forwardSpeed", 4f);       // forward push while airborne, m/s
        vars.Set("rigidbodyForce", 9f);     // impulse for debris and bones
    }

    private static void Attach(GameObject root, ScriptGraphAsset graph)
    {
        var machine = GetOrAdd<ScriptMachine>(root);
        machine.nest.source = GraphSource.Macro;
        machine.nest.macro = graph;
    }

    private static ScriptGraphAsset Graph(string name, Action<FlowGraph> build)
    {
        string path = $"{Dir}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<ScriptGraphAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ScriptGraphAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.graph = new FlowGraph();
        build(asset.graph);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // ---------------------------------------------------------------- graphs
    private static void LoreLogRead(FlowGraph g)
    {
        Note(g, "Lore data-log", "Raised by LoreLog.Interact when Kael reads a tablet.\n" +
             "Show the text (pauses the game) -> the story counts the log: +500 points, " +
             "toast and autosave -> hide the tablet.", -420, -240);

        var read = Add(g, new CustomEvent(), -400, 0);
        read.defaultValues["name"] = LoreLog.ReadEvent;

        var show = Add(g, Invoke(typeof(LoreLog), "ShowText"), -150, 0);
        var director = Add(g, new GetMember(new Member(typeof(StoryDirector), "Instance")), 60, 160);
        var id = Add(g, new GetMember(new Member(typeof(LoreLog), "Id")), 60, 260);
        var collect = Add(g, Invoke(typeof(StoryDirector), "CollectLog", typeof(string)), 300, 0);
        var hide = Add(g, Invoke(typeof(LoreLog), "MarkRead"), 560, 0);

        Flow(g, read.trigger, show.enter);
        Flow(g, show.exit, collect.enter);
        Flow(g, collect.exit, hide.enter);
        Value(g, director.value, collect.target);
        Value(g, id.value, collect.inputParameters[0]);
    }

    private static void JumpPad(FlowGraph g)
    {
        Note(g, "Frost Vault jump pad", "Kael (tag Player) is launched up and forward through " +
             "PlayerMotor.Launch; any other rigidbody (debris, bones) gets an upward " +
             "AddForce. Speeds are Object variables on the pad.", -620, -300);

        var enter = Add(g, new OnTriggerEnter(), -600, 0);
        var isPlayer = Add(g, Invoke(typeof(Component), "CompareTag", typeof(string)), -380, 160);
        isPlayer.defaultValues["%tag"] = "Player";
        var branch = Add(g, new If(), -150, 0);
        Value(g, enter.collider, isPlayer.target);
        Value(g, isPlayer.result, branch.condition);
        Flow(g, enter.trigger, branch.enter);

        // Kael: Launch(launchSpeed, transform.forward * forwardSpeed)
        var launch = Add(g, Invoke(typeof(PlayerMotor), "Launch", typeof(float), typeof(Vector3)), 300, -120);
        var forward = Add(g, new GetMember(new Member(typeof(Transform), "forward")), -150, -300);
        var planar = Add(g, new GenericMultiply(), 60, -260);
        Value(g, enter.collider, launch.target);   // Collider -> PlayerMotor (GetComponent)
        Value(g, ObjectVar(g, "launchSpeed", 60, -380).value, launch.inputParameters[0]);
        Value(g, forward.value, planar.a);
        Value(g, ObjectVar(g, "forwardSpeed", -150, -200).value, planar.b);
        Value(g, planar.product, launch.inputParameters[1]);
        var feedback = Add(g, Invoke(typeof(global::JumpPad), "LaunchFeedback"), 560, -120);
        Flow(g, branch.ifTrue, launch.enter);
        Flow(g, launch.exit, feedback.enter);

        // anything else with a rigidbody: AddForce(Vector3.up * rigidbodyForce, VelocityChange)
        var body = Add(g, new GetMember(new Member(typeof(Collider), "attachedRigidbody")), -150, 300);
        var hasBody = Add(g, new NullCheck(), 60, 160);
        var push = Add(g, Invoke(typeof(Rigidbody), "AddForce", typeof(Vector3), typeof(ForceMode)), 300, 160);
        push.defaultValues["%mode"] = ForceMode.VelocityChange;
        var up = Add(g, new GetMember(new Member(typeof(Vector3), "up")), -150, 420);
        var impulse = Add(g, new GenericMultiply(), 60, 400);
        Value(g, enter.collider, body.target);
        Value(g, body.value, hasBody.input);
        Value(g, body.value, push.target);
        Value(g, up.value, impulse.a);
        Value(g, ObjectVar(g, "rigidbodyForce", -150, 520).value, impulse.b);
        Value(g, impulse.product, push.inputParameters[0]);
        var pulse = Add(g, Invoke(typeof(global::JumpPad), "Pulse"), 560, 160);
        Flow(g, branch.ifFalse, hasBody.enter);
        Flow(g, hasBody.ifNotNull, push.enter);
        Flow(g, push.exit, pulse.enter);
    }

    // ---------------------------------------------------------------- helpers
    private static T Add<T>(FlowGraph g, T unit, float x, float y) where T : IUnit
    {
        unit.position = new Vector2(x, y);
        g.units.Add(unit);
        return unit;
    }

    private static InvokeMember Invoke(Type type, string method, params Type[] args) =>
        new InvokeMember(new Member(type, method, args));

    private static GetVariable ObjectVar(FlowGraph g, string name, float x, float y)
    {
        var v = Add(g, new GetVariable { kind = VariableKind.Object }, x, y);
        v.defaultValues["name"] = name;
        return v;
    }

    private static void Flow(FlowGraph g, ControlOutput from, ControlInput to) =>
        g.controlConnections.Add(new ControlConnection(from, to));

    private static void Value(FlowGraph g, ValueOutput from, ValueInput to) =>
        g.valueConnections.Add(new ValueConnection(from, to));

    private static void Note(FlowGraph g, string title, string body, float x, float y) =>
        g.elements.Add(new StickyNote { title = title, body = body, position = new Rect(x, y, 420, 130) });
}
