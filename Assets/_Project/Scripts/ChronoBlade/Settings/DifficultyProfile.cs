using UnityEngine;
using UnityEngine.SceneManagement;

// Easy / Normal / Hard. Picked on New Story or a new Chrono Rift run;
// docs/BALANCE.md explains the numbers.
[CreateAssetMenu(menuName = "ChronoBlade/Difficulty")]
public class DifficultyProfile : ScriptableObject
{
    public string displayName = "Normal";
    [TextArea] public string description = "";
    [Tooltip("Enemy max health multiplier")]
    public float enemyHealth = 1f;
    [Tooltip("Enemy damage multiplier")]
    public float enemyDamage = 1f;
    [Tooltip("Perfect dodge window, s")]
    public float perfectDodgeWindow = 0.2f;
    [Tooltip("Potions at the start of a story or a run")]
    public int startPotions = 2;
    [Tooltip("Chrono Rift: extra enemy health per wave")]
    public float riftHealthPerWave = 0.08f;
}

// The chosen profile (PlayerPrefs) and the scene-wide hooks that apply it
public static class Difficulty
{
    private const string Key = "Difficulty";
    public static readonly string[] Names = { "Easy", "Normal", "Hard" };

    private static DifficultyProfile current;

    public static int Index
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 0, Names.Length - 1);
        set
        {
            PlayerPrefs.SetInt(Key, Mathf.Clamp(value, 0, Names.Length - 1));
            PlayerPrefs.Save();
            current = null;
        }
    }

    public static DifficultyProfile Current
    {
        get
        {
            if (current == null) current = Load(Index);
            return current;
        }
    }

    public static DifficultyProfile Load(int index)
    {
        var p = Resources.Load<DifficultyProfile>("Difficulty/Difficulty_" + Names[index]);
        return p != null ? p : ScriptableObject.CreateInstance<DifficultyProfile>();
    }

    // Story scenes: scale every placed enemy once when the scene loads
    // (the Chrono Rift scales its own spawns)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded += (_, _) => ApplyToScene();
        ApplyToScene();
    }

    private static void ApplyToScene()
    {
        current = null;
        var d = Current;
        foreach (var dodge in Object.FindObjectsByType<PerfectDodge>(FindObjectsInactive.Include))
            dodge.Window = d.perfectDodgeWindow;
        if (Object.FindAnyObjectByType<RiftDirector>() != null) return;   // scales its own waves
        foreach (var brain in Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include))
            ScaleHealth(brain.GetComponent<Health>(), d.enemyHealth);
        foreach (var boss in Object.FindObjectsByType<BossController>(FindObjectsInactive.Include))
            ScaleHealth(boss.GetComponent<Health>(), d.enemyHealth);
    }

    public static void ScaleHealth(Health h, float scale)
    {
        if (h == null || Mathf.Approximately(scale, 1f)) return;
        h.SetMax(h.Max * scale);
        h.ResetFull();
    }
}
