using System;
using UnityEngine;

public enum Speaker { Kael, Echo, HollowKing, DataLog, Unknown }

[Serializable]
public class DialogueLine
{
    public Speaker speaker;
    [TextArea(2, 4)] public string text;
    [Tooltip("Seconds after the text is typed before moving on; 0 = wait for E / A")]
    public float autoAdvance;
}

// A run of lines. Story beats pause the game; in-combat barks do not.
[CreateAssetMenu(menuName = "ChronoBlade/Dialogue Sequence")]
public class DialogueSequence : ScriptableObject
{
    [Tooltip("Story beats pause gameplay; barks play over it")]
    public bool pausesGame;
    [Tooltip("Title shown instead of the speaker name (data-logs)")]
    public string headerOverride;
    public DialogueLine[] lines;

    public static DialogueSequence Runtime(Speaker speaker, string header, string text, bool pause)
    {
        var seq = CreateInstance<DialogueSequence>();
        seq.pausesGame = pause;
        seq.headerOverride = header;
        seq.lines = new[] { new DialogueLine { speaker = speaker, text = text } };
        return seq;
    }
}
