using UnityEngine;

public enum StoryChapter { Prologue, EmberHalls, FrostVault, StormSpire, Finale, Epilogue }

// One chapter of the story: its title card, objective and opening lines
[CreateAssetMenu(menuName = "ChronoBlade/Chapter")]
public class ChapterDefinition : ScriptableObject
{
    public StoryChapter chapter;
    [Tooltip("Title card: big line, e.g. CHAPTER 1")]
    public string title = "CHAPTER 1";
    [Tooltip("Title card: small line, e.g. EMBER HALLS")]
    public string subtitle = "EMBER HALLS";
    [Tooltip("Objective when the chapter starts")]
    public string objective = "Find the Ember Shard";
    [Tooltip("Objective after the chapter's Shard is claimed")]
    public string objectiveAfterShard = "";
    [Tooltip("Story beat when the chapter starts")]
    public DialogueSequence intro;
    [Tooltip("Lines after the chapter's Shard is claimed")]
    public DialogueSequence shardLines;
    [Tooltip("The Shard found in this chapter (None for the others)")]
    public Element shard = Element.None;
    [Tooltip("Chapter score for an S rank (0 = no results screen)")]
    public int parScore;
}
