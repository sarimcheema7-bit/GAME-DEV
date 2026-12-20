using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The story of CHRONOBLADE on top of the Ruins level:
// Prologue (hub) -> Ember Halls (west) -> Frost Vault (east)
// -> Storm Spire (north-west) -> Hollow Throne (arena) -> Epilogue.
// Abilities unlock with the Shards; progress is saved through SaveSystem.
public class StoryDirector : MonoBehaviour, ISaveable
{
    public static StoryDirector Instance { get; private set; }

    [Serializable]
    private class State
    {
        public int chapter;
        public bool fire, ice, lightning, complete, migrated;
        public List<string> logs = new();
        public List<string> hints = new();
    }

    [Header("Chapters (in StoryChapter order)")]
    [SerializeField] private ChapterDefinition[] chapters;
    [Tooltip("Where ECHO points when each chapter starts")]
    [SerializeField] private Transform[] chapterTargets;
    [Tooltip("Where ECHO points after each chapter's Shard")]
    [SerializeField] private Transform[] afterShardTargets;

    [Header("Player")]
    [SerializeField] private PlayerElements elements;
    [SerializeField] private PerfectDodge dodge;
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private Health playerHealth;
    [SerializeField] private EchoCompanion echo;

    [Header("World")]
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private int saveSlot;
    [SerializeField] private ShardPickup[] shards;
    [SerializeField] private BossArena arena;
    [SerializeField] private BossController boss;
    [SerializeField] private int totalLogs = 5;

    [Header("Cutscenes")]
    [SerializeField] private CutscenePlayer introCutscene;
    [SerializeField] private CutscenePlayer shardCutscene;
    [SerializeField] private Transform shardRig;
    [SerializeField] private CutsceneActions shardActions;
    [Tooltip("Shard cutscene rig yaw away from Kael, deg")]
    [SerializeField] private float shardCameraSwing = -50f;
    [SerializeField] private CutscenePlayer bossCutscene;
    [SerializeField] private CutscenePlayer endingCutscene;
    [SerializeField] private CutsceneActions endingActions;
    [SerializeField] private CreditsRoll credits;
    [Tooltip("Wait after the final blow before the ending, s (slow-mo finisher)")]
    [SerializeField] private float endingDelay = 1.8f;

    [Header("Event channels")]
    [SerializeField] private GameEvent shardCollected;
    [SerializeField] private GameEvent logCollected;
    [Tooltip("Payload: the ChapterDefinition (score keeper shows the chapter results)")]
    [SerializeField] private GameEvent chapterCompleted;

    [Header("Lines")]
    [SerializeField] private DialogueSequence prologueTutorial;
    [SerializeField] private DialogueSequence bossPhase2;
    [SerializeField] private DialogueSequence hintLowHealth;
    [SerializeField] private DialogueSequence hintPerfectDodge;
    [SerializeField] private DialogueSequence hintFirstLog;
    [SerializeField] private DialogueSequence hintRespawn;

    private State state = new();
    private bool restored, bossIntroPlayed, ending;
    private Health bossHealth;

    public StoryChapter Chapter => (StoryChapter)state.chapter;
    public int LogsFound => state.logs.Count;
    public int TotalLogs => totalLogs;
    public bool Complete => state.complete;
    public string Objective { get; private set; } = "";

    public event Action LogsChanged;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        dodge.Performed += OnPerfectDodge;
        playerHealth.Changed += OnPlayerHealth;
        playerHealth.Died += OnPlayerDied;
        arena.Started += OnArenaStarted;
        boss.PhaseChanged += OnBossPhase;
    }

    void OnDisable()
    {
        dodge.Performed -= OnPerfectDodge;
        playerHealth.Changed -= OnPlayerHealth;
        playerHealth.Died -= OnPlayerDied;
        arena.Started -= OnArenaStarted;
        boss.PhaseChanged -= OnBossPhase;
        if (bossHealth != null) bossHealth.Died -= OnBossDied;
    }

    IEnumerator Start()
    {
        bossHealth = boss.GetComponent<Health>();
        bossHealth.Died += OnBossDied;
        yield return null;   // GameStart loads the save in its Start; read it after
        if (restored) Resume();
        else NewStory();
    }

    public bool HasShard(Element e) => e switch
    {
        Element.Fire => state.fire,
        Element.Ice => state.ice,
        Element.Lightning => state.lightning,
        _ => true,
    };

    private ChapterDefinition Def(StoryChapter c) => chapters[(int)c];

    // ---------------------------------------------------------------- flow
    private void NewStory()
    {
        state = new State();
        TutorialTip.ResetAll();
        var consumables = playerHealth.GetComponent<PlayerConsumables>();
        int potions = Difficulty.Current.startPotions;
        if (consumables != null && consumables.Potion != null && potions > 0)
            playerHealth.GetComponent<PlayerInventory>().Inventory.TryAdd(consumables.Potion, potions);
        ApplyUnlocks();
        echo.SetHidden(true);
        introCutscene.Play(() =>
        {
            echo.SetHidden(false);
            SetObjective(Def(StoryChapter.Prologue).objective, Target(chapterTargets, 0));
            DialogueRunner.Instance.Play(prologueTutorial);
            TutorialTip.Show("dash", "CTRL  /  B", "DASH — untouchable while dashing, two charges");
            MarkHint("dash");
        });
    }

    private void Resume()
    {
        // Saves from before the story (or edited ones): trust the altars
        foreach (var s in shards)
        {
            if (s == null) continue;
            if (!s.Taken && AltarAwake(s)) { SetShard(s.Element.element, true); s.Hide(); }
        }
        ApplyUnlocks();
        echo.SetHidden(state.complete);   // ECHO went back into the Core
        if (state.complete) AfterTheStory();
        var def = Def(Chapter);
        TitleCard.Show(def.title, def.subtitle);
        bool shardDone = def.shard != Element.None && HasShard(def.shard);
        SetObjective(shardDone && def.objectiveAfterShard.Length > 0 ? def.objectiveAfterShard : def.objective,
                     Target(shardDone ? afterShardTargets : chapterTargets, state.chapter));
    }

    private static bool AltarAwake(ShardPickup s) => s.Altar != null && s.Altar.IsAwakened;

    // Continue after the ending: free roam at dawn, no Hollow King to refight
    private void AfterTheStory()
    {
        ending = true;
        arena.gameObject.SetActive(false);
        boss.gameObject.SetActive(false);
        endingActions.CompleteDawn();
    }

    // Story order only: each chapter needs the previous chapter's Shard
    public void TryEnterChapter(StoryChapter c)
    {
        if ((int)c != state.chapter + 1 || ending) return;
        var previous = Def((StoryChapter)state.chapter);
        if (previous.shard != Element.None && !HasShard(previous.shard)) return;
        EnterChapter(c);
    }

    private void EnterChapter(StoryChapter c)
    {
        state.chapter = (int)c;
        var def = Def(c);
        TitleCard.Show(def.title, def.subtitle);
        SetObjective(def.objective, Target(chapterTargets, (int)c));
        if (def.intro != null) DialogueRunner.Instance.Play(def.intro);
    }

    public void CollectShard(ShardPickup shard)
    {
        var e = shard.Element;
        SetShard(e.element, true);
        ApplyUnlocks();

        shardRig.position = shard.Crystal.position;
        Vector3 toPlayer = playerHealth.transform.position - shard.Crystal.position;
        toPlayer.y = 0f;
        // Swing the rig off the crystal-to-Kael line, or the close camera sits on his head
        if (toPlayer.sqrMagnitude > 0.01f)
            shardRig.rotation = Quaternion.LookRotation(toPlayer) * Quaternion.Euler(0f, shardCameraSwing, 0f);
        shardActions.SetShard(e);

        shardCutscene.Play(() =>
        {
            shard.Hide();
            elements.SelectStance(e.element);
            var def = Def(Chapter);
            DialogueRunner.Instance.Play(def.shardLines, () =>
            {
                SetObjective(def.objectiveAfterShard, Target(afterShardTargets, state.chapter));
                if (shardCollected != null) shardCollected.Raise(e);
                if (chapterCompleted != null) chapterCompleted.Raise(def);   // results, before the save
                saveSystem.Save(saveSlot);
                Toast.Show("Progress saved");
                ShowShardTip(e.element);
            });
        });
    }

    private static void ShowShardTip(Element e)
    {
        if (e == Element.Fire)
            TutorialTip.Show("stance", "1  2  3  /  D-PAD", "SWITCH STANCE — hit what each enemy is weak to");
        else if (e == Element.Ice)
            TutorialTip.Show("perfect", "CTRL  /  B", "PERFECT DODGE — dash just before a hit lands for bullet-time");
        else if (e == Element.Lightning)
            TutorialTip.Show("rewind", "R  /  RB", "REWIND — undo the last 3 s (costs half the Chrono Meter)");
    }

    public void CollectLog(string id)
    {
        if (state.logs.Contains(id)) return;
        state.logs.Add(id);
        LogsChanged?.Invoke();
        if (logCollected != null) logCollected.Raise(this);
        Toast.Show($"Data-log {state.logs.Count} / {totalLogs}");
        if (MarkHint("log")) DialogueRunner.Instance.Play(hintFirstLog);
        saveSystem.Save(saveSlot);
    }

    private void OnArenaStarted()
    {
        if (bossIntroPlayed || ending) return;
        bossIntroPlayed = true;
        if (state.chapter < (int)StoryChapter.Finale) state.chapter = (int)StoryChapter.Finale;
        var def = Def(StoryChapter.Finale);
        SetObjective(def.objective, boss.transform);
        bossCutscene.Play();
    }

    private void OnBossPhase(int phase)
    {
        if (phase >= 2 && bossHealth.IsAlive) DialogueRunner.Instance.Play(bossPhase2);
    }

    private void OnBossDied()
    {
        if (ending) return;
        ending = true;
        StartCoroutine(Ending());
    }

    private IEnumerator Ending()
    {
        yield return new WaitForSecondsRealtime(endingDelay);
        if (chapterCompleted != null) chapterCompleted.Raise(Def(StoryChapter.Finale));
        yield return null;
        while (ChapterResultsView.IsOpen) yield return null;
        state.chapter = (int)StoryChapter.Epilogue;
        state.complete = true;
        PlayerPrefs.SetInt(GameLaunch.RiftUnlockedKey, 1);
        PlayerPrefs.Save();
        saveSystem.Save(saveSlot);
        SetObjective("", null);

        bool done = false;
        endingCutscene.Play(() => done = true, hold: true);
        while (!done) yield return null;
        endingActions.BeginDawn();      // in case the cutscene was skipped
        endingActions.EchoFarewell();
        TitleCard.Show("CHRONO RIFT UNLOCKED", "the Rift remains open...");
        yield return new WaitForSecondsRealtime(3.5f);
        done = false;
        credits.Play(() => done = true);
        while (!done) yield return null;
        GamePause.Clear();
        SceneManager.LoadScene(GameLaunch.MainMenuScene);
    }

    // ---------------------------------------------------------------- hints
    private void OnPerfectDodge(Vector3 _)
    {
        if (MarkHint("perfect")) DialogueRunner.Instance.Play(hintPerfectDodge);
    }

    private void OnPlayerHealth(float current, float max)
    {
        if (current > 0f && current < max * 0.4f && MarkHint("lowhp"))
            DialogueRunner.Instance.Play(hintLowHealth);
    }

    private void OnPlayerDied()
    {
        if (MarkHint("respawn")) StartCoroutine(AfterRespawn());
    }

    private IEnumerator AfterRespawn()
    {
        yield return new WaitForSeconds(3f);
        DialogueRunner.Instance.Play(hintRespawn);
    }

    // True the first time a hint id is seen (saved, so hints never repeat)
    public bool MarkHint(string id)
    {
        if (state.hints.Contains(id)) return false;
        state.hints.Add(id);
        return true;
    }

    // ---------------------------------------------------------------- helpers
    private void SetShard(Element e, bool value)
    {
        if (e == Element.Fire) state.fire = value;
        else if (e == Element.Ice) state.ice = value;
        else if (e == Element.Lightning) state.lightning = value;
    }

    private void ApplyUnlocks()
    {
        elements.SetUnlocked(Element.Fire, state.fire);
        elements.SetUnlocked(Element.Ice, state.ice);
        elements.SetUnlocked(Element.Lightning, state.lightning);
        dodge.enabled = state.ice;            // Perfect Dodge comes with the Frost Shard
        rewind.Unlocked = state.lightning;    // Rewind comes with the Storm Shard
    }

    private void SetObjective(string text, Transform target)
    {
        Objective = text ?? "";
        echo.Objective = target;
        ObjectiveText.Set(Objective);
    }

    private static Transform Target(Transform[] list, int i) =>
        list != null && i >= 0 && i < list.Length ? list[i] : null;

    // ---------------------------------------------------------------- save
    public string CaptureJson() => JsonUtility.ToJson(state);

    public void RestoreJson(string json)
    {
        state = JsonUtility.FromJson<State>(json) ?? new State();
        state.logs ??= new List<string>();
        state.hints ??= new List<string>();
        restored = true;
    }
}
