using System;
using UnityEngine;

// Story points (see ScoreRules): kills, combo hits, perfect dodges, weak
// hits and data-logs, through the event channels and the player's events.
// At each chapter end it shows the chapter results with an S/A/B/C rank.
public class ScoreKeeper : MonoBehaviour, ISaveable
{
    [Serializable]
    public class Stats
    {
        public int score, kills, comboHits, perfectDodges, weakHits, logs;
    }

    [Serializable]
    private class State
    {
        public int total;
        public Stats chapter = new();
    }

    [SerializeField] private PlayerCombat combat;
    [SerializeField] private PerfectDodge dodge;
    [SerializeField] private GameEvent enemyKilled;
    [SerializeField] private GameEvent logCollected;
    [SerializeField] private GameEvent chapterCompleted;
    [SerializeField] private ChapterResultsView results;
    [Tooltip("Points for the Hollow King")]
    [SerializeField] private int bossKill = 1000;

    private State state = new();

    public int Total => state.total;
    public static event Action<int, int> ScoreChanged;   // total, points just added

    void OnEnable()
    {
        combat.HitLanded += OnHit;
        dodge.Performed += OnPerfect;
        if (enemyKilled != null) enemyKilled.Raised += OnKill;
        if (logCollected != null) logCollected.Raised += OnLog;
        if (chapterCompleted != null) chapterCompleted.Raised += OnChapter;
    }

    void OnDisable()
    {
        combat.HitLanded -= OnHit;
        dodge.Performed -= OnPerfect;
        if (enemyKilled != null) enemyKilled.Raised -= OnKill;
        if (logCollected != null) logCollected.Raised -= OnLog;
        if (chapterCompleted != null) chapterCompleted.Raised -= OnChapter;
    }

    void Start() => ScoreChanged?.Invoke(state.total, 0);

    private void Add(int points)
    {
        state.total += points;
        state.chapter.score += points;
        ScoreChanged?.Invoke(state.total, points);
    }

    private void OnHit(IDamageable target, Vector3 _)
    {
        if (target is not Component c || c.CompareTag("Player")) return;
        state.chapter.comboHits++;
        Add(ScoreRules.ComboHit(combat.ComboIndex));
        if (c.TryGetComponent(out StatusEffects s) && s.LastHit.affinity > 0)
        {
            state.chapter.weakHits++;
            Add(ScoreRules.WeakHit);
        }
    }

    private void OnPerfect(Vector3 _)
    {
        state.chapter.perfectDodges++;
        Add(ScoreRules.PerfectDodge);
    }

    private void OnKill(UnityEngine.Object payload)
    {
        state.chapter.kills++;
        bool boss = payload is GameObject go && go.GetComponent<BossController>() != null;
        Add(boss ? bossKill : ScoreRules.Kill);
    }

    private void OnLog(UnityEngine.Object _)
    {
        state.chapter.logs++;
        Add(ScoreRules.LoreLog);
    }

    private void OnChapter(UnityEngine.Object payload)
    {
        if (payload is not ChapterDefinition def || def.parScore <= 0) return;
        var finished = state.chapter;
        state.chapter = new Stats();
        string rank = ScoreRules.Rank(finished.score, def.parScore);
        if (results != null) results.Show(def, finished, state.total, rank);
    }

    public string CaptureJson() => JsonUtility.ToJson(state);

    public void RestoreJson(string json)
    {
        state = JsonUtility.FromJson<State>(json) ?? new State();
        state.chapter ??= new Stats();
        ScoreChanged?.Invoke(state.total, 0);
    }
}
