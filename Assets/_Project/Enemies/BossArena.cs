using UnityEngine;
using UnityEngine.AI;

// Арена босса: при входе героя будит стража и показывает его полосу
public class BossArena : MonoBehaviour
{
    [SerializeField] private BossController boss;
    [SerializeField] private CanvasGroup bossBar;
    [SerializeField] private Health bossHealth;
    [SerializeField] private Health playerHealth;
    [SerializeField] private string bossName = "THE HOLLOW KING";
    private bool started;

    public event System.Action Started;   // сюжет: вступительная сцена босса
    private Vector3 home;
    private Quaternion homeRotation;

    void Start()
    {
        boss.enabled = false;
        bossBar.alpha = 0f;
        home = boss.transform.position;
        homeRotation = boss.transform.rotation;
        bossHealth.Died += OnBossDied;
        playerHealth.Died += OnPlayerDied;
    }

    void OnTriggerEnter(Collider other)
    {
        if (started || !other.CompareTag("Player")) return;
        // the save is restored before physics runs: no refight after the ending
        if (StoryDirector.Instance != null && StoryDirector.Instance.Complete) return;
        started = true;
        boss.enabled = true;
        bossBar.alpha = 1f;
        CombatMusic.Engaged.Add(this);
        Toast.Show(bossName);
        Started?.Invoke();
    }

    // Герой погиб: страж возвращается на место и восстанавливает силы
    private void OnPlayerDied()
    {
        if (!started || !bossHealth.IsAlive) return;
        started = false;
        boss.enabled = false;
        bossBar.alpha = 0f;
        CombatMusic.Engaged.Remove(this);
        boss.GetComponent<NavMeshAgent>().Warp(home);
        boss.transform.rotation = homeRotation;
        boss.ResetFight();
    }

    private void OnBossDied()
    {
        bossBar.alpha = 0f;
        CombatMusic.Engaged.Remove(this);
        Toast.Show("The Hollow King has fallen. Time flows again!");
    }
}
