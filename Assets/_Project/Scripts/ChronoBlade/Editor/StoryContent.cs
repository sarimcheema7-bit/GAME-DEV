using System.Collections.Generic;
using UnityEditor;
using static SetupUtil;

// The script of CHRONOBLADE: Neon Ruins. StorySetup turns this into
// DialogueSequence and ChapterDefinition assets (re-run to apply edits).
public static class StoryContent
{
    public const string Dir = DataDir + "/Story";

    private static DialogueLine L(Speaker s, string text, float auto = 0f) =>
        new() { speaker = s, text = text, autoAdvance = auto };

    private const Speaker K = Speaker.Kael, E = Speaker.Echo, H = Speaker.HollowKing, U = Speaker.Unknown;

    // name -> (pauses game, lines). Cutscene lines auto-advance to fit the Timeline.
    public static readonly Dictionary<string, (bool pause, DialogueLine[] lines)> Sequences = new()
    {
        // ---- Intro cutscene -------------------------------------------------
        ["DLG_Intro_Wake"] = (false, new[]
        {
            L(E, "Kael... Kael, wake up. The moment is breaking.", 1.2f),
            L(K, "Where... Aetheria? Why is everything frozen?", 1.2f),
        }),
        ["DLG_Intro_Echo"] = (false, new[]
        {
            L(E, "I am ECHO, a fragment of the Chrono Core. The Hollow King shattered it, and time itself is cracking.", 1.4f),
            L(K, "Then my blade...", 1f),
            L(E, "Cracked, like the Core. Find the three Shards and we can make it whole again.", 1.4f),
        }),
        // ---- Prologue ---------------------------------------------------------
        ["DLG_Prologue_Tutorial"] = (false, new[]
        {
            L(E, "Skeletons ahead: soldiers of the old guard, burning with stolen time. Strike with your blade."),
            L(E, "Dash with Ctrl. Nothing can touch you mid-dash, and you have two charges."),
        }),
        // ---- Chapter 1: Ember Halls ----------------------------------------
        ["DLG_Ch1_Intro"] = (true, new[]
        {
            L(E, "The Ember Halls. I can feel the first Shard burning somewhere inside."),
            L(K, "Those skeletons are glowing hot."),
            L(E, "Ember-born. Fire barely scratches them. They guard the Shard above the altar. Clear them first."),
        }),
        ["DLG_Ch1_Shard"] = (true, new[]
        {
            L(E, "The Ember Shard! Let it flow into the blade."),
            L(K, "It burns... but it answers me."),
            L(E, "Press 1 for the Fire stance. Burning foes keep burning, and the Frost-born fear it most."),
            L(E, "The Shard also freed an old key. The east gate, Kael. The Frost Vault is beyond it."),
        }),
        // ---- Chapter 2: Frost Vault ----------------------------------------
        ["DLG_Ch2_Intro"] = (true, new[]
        {
            L(E, "The Frost Vault. This cold is not natural. It is time, standing still."),
            L(K, "Stay close, ECHO."),
            L(E, "Always. Their weakness floats above their heads. Match it, and they fall twice as fast."),
        }),
        ["DLG_Ch2_Shard"] = (true, new[]
        {
            L(E, "The Frost Shard. Press 2. Ice slows them, and three quick strikes freeze them solid."),
            L(E, "It brings a gift: dash at the very last instant before a blow lands, and time will bend around you."),
            L(H, "A hundred years of glory, and they would have me die like any other man?"),
            L(H, "No. I will break the Core and keep this moment forever."),
            L(K, "That was him. The Hollow King, on the night of the shattering."),
            L(E, "A memory caught in the frost. The lever, Kael. It opens the way north-west, to the Storm Spire."),
        }),
        // ---- Chapter 3: Storm Spire -----------------------------------------
        ["DLG_Ch3_Intro"] = (true, new[]
        {
            L(E, "The Storm Spire. The last Shard is crackling above the altar."),
            L(K, "Then let's finish this."),
        }),
        ["DLG_Ch3_Shard"] = (true, new[]
        {
            L(E, "The Storm Shard. Press 3. Lightning leaps from one foe to the next."),
            L(E, "Your Chrono Meter holds borrowed seconds. When it is half full, press R to rewind three of them."),
            L(K, "ECHO... your light is fading."),
            L(E, "I am part of the Core, Kael. When it is whole again, I will return to it."),
            L(K, "There has to be another way."),
            L(E, "There isn't. And this is what I was made for. The Sanctum is open. The Hollow King is waiting."),
        }),
        // ---- Finale ------------------------------------------------------------
        ["DLG_Boss_Intro"] = (false, new[]
        {
            L(H, "A Chrono Knight. I thought I had frozen the last of you.", 0.8f),
            L(K, "You froze a whole city to keep yourself alive.", 0.8f),
            L(H, "And I would do it again. Kneel, and become part of my moment.", 0.8f),
            L(E, "His core answers to lightning. Strike when it glows!", 0.8f),
        }),
        ["DLG_Boss_Phase2"] = (false, new[]
        {
            L(H, "Enough! Burn with me!"),
            L(E, "His core has changed. Fire, Kael! Use fire!"),
        }),
        // ---- Ending ------------------------------------------------------------
        ["DLG_Ending"] = (false, new[]
        {
            L(H, "My moment... it's slipping away...", 1.2f),
            L(E, "The Shards are singing. The Core is rebuilding!", 1.2f),
            L(K, "Look at the sky. It's morning.", 1.2f),
            L(E, "Time flows again. The people of Aetheria will wake as if from a dream.", 1.4f),
            L(K, "And you?", 1f),
            L(E, "I will be in every second that passes. Thank you, Kael.", 1.6f),
            L(K, "Goodbye, ECHO.", 2f),
        }),
        // ---- Hints (barks, never pause) ---------------------------------------
        ["DLG_Hint_LowHealth"] = (false, new[]
        {
            L(E, "You're hurt. Press Q for a potion, and rest at a sanctuary to heal and save."),
        }),
        ["DLG_Hint_Perfect"] = (false, new[]
        {
            L(E, "PERFECT! That is how you bend time. And it fills your Chrono Meter."),
        }),
        ["DLG_Hint_Log"] = (false, new[]
        {
            L(E, "A data-log: a memory of Aetheria. There are five. Your count is in the pause menu."),
        }),
        ["DLG_Hint_Respawn"] = (false, new[]
        {
            L(E, "I pulled you back to the last sanctuary. Time is on our side... for now."),
        }),
        ["DLG_Epilogue"] = (false, new[]
        {
            L(U, "The Core is whole. But far beneath the Sanctum, a crack in time remains open...", 2f),
        }),
    };

    // (chapter, title, subtitle, objective, objective after shard, intro, shard lines, shard)
    public static readonly (StoryChapter c, string title, string sub, string obj, string after,
                            string intro, string shardLines, Element shard)[] Chapters =
    {
        (StoryChapter.Prologue, "PROLOGUE", "AWAKENING", "Follow ECHO into the ruins (west)", "",
            null, null, Element.None),
        (StoryChapter.EmberHalls, "CHAPTER 1", "EMBER HALLS", "Defeat the Ember guardians and claim the Ember Shard",
            "Open the east gate with the old key", "DLG_Ch1_Intro", "DLG_Ch1_Shard", Element.Fire),
        (StoryChapter.FrostVault, "CHAPTER 2", "FROST VAULT", "Defeat the Frost guardians and claim the Frost Shard",
            "Pull the lever to open the north-west gate", "DLG_Ch2_Intro", "DLG_Ch2_Shard", Element.Ice),
        (StoryChapter.StormSpire, "CHAPTER 3", "STORM SPIRE", "Defeat the Storm guardians and claim the Storm Shard",
            "Enter the Sanctum (north)", "DLG_Ch3_Intro", "DLG_Ch3_Shard", Element.Lightning),
        (StoryChapter.Finale, "FINALE", "THE HOLLOW THRONE", "Defeat the Hollow King", "",
            null, null, Element.None),
        (StoryChapter.Epilogue, "EPILOGUE", "A NEW DAWN",
            "Explore Aetheria. The Chrono Rift waits in the main menu", "", null, null, Element.None),
    };

    // (id, title, text, position)
    public static readonly (string id, string title, string text, UnityEngine.Vector3 pos)[] Logs =
    {
        ("log01", "DATA-LOG 01 — THE CHRONO CORE",
            "Built in the age of the first clockmakers, the Chrono Core kept every second of Aetheria in step. While it turned, no hour was ever lost.",
            new UnityEngine.Vector3(6f, 0f, -14f)),
        ("log02", "DATA-LOG 02 — THE CHRONO KNIGHTS",
            "Sworn guardians of the Core. Their blades were tuned to its heartbeat, so they could feel time itself bend.",
            new UnityEngine.Vector3(-9f, 0f, -6f)),
        ("log03", "DATA-LOG 03 — KING VAROS",
            "Beloved in his youth, feared in old age. When his heart stopped trusting time, he began to call himself the Hollow King.",
            new UnityEngine.Vector3(-26f, 0f, -4f)),
        ("log04", "DATA-LOG 04 — THE SHATTERING",
            "At midnight the Core split into three Shards: Ember, Frost and Storm. The city froze mid-breath, and the fallen guard rose as skeletons of light.",
            new UnityEngine.Vector3(24f, 0f, 2f)),
        ("log05", "DATA-LOG 05 — ECHO",
            "When the Core broke, a sliver of its mind survived. It whispered only one name into the frozen dark: Kael.",
            new UnityEngine.Vector3(-26f, 0f, 12f)),
    };

    public const string Credits =
        "<size=150%><color=#00E5FF>CHRONOBLADE</color></size>\n<color=#FF2BD6>NEON RUINS</color>\n\n\n" +
        "<color=#FF2BD6>GAME BY</color>\nMuhammad Saarim\n\n" +
        "<color=#FF2BD6>BASED ON</color>\n\"Ruins\" by Maksim Boiko (LivelyPuer)\nunity6-book-projects, MIT licence\n\n" +
        "<color=#FF2BD6>CHARACTERS AND DUNGEON ART</color>\nKayKit by Kay Lousberg (CC0)\n\n" +
        "<color=#FF2BD6>NATURE AND PLATFORMER ART</color>\nKenney (CC0)\n\n" +
        "<color=#FF2BD6>FONT</color>\nInter (SIL Open Font License)\n\n" +
        "<color=#FF2BD6>ENGINE</color>\nUnity 6 — URP, Cinemachine, Timeline, Input System, UI Toolkit\n\n" +
        "<color=#FF2BD6>BUILT WITH</color>\nClaude Code + MCP for Unity\n\n\n" +
        "<color=#00E5FF>Thank you for playing.</color>\n\n<size=80%>The Rift remains open...</size>";
}
