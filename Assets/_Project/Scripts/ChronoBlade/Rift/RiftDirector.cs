using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Chrono Rift run: waves out of the portals (+8% enemy health per wave),
// three upgrade cards after each cleared wave, the Hollow King on the last
// wave, then Victory. Death ends the run (no respawn). The best run is kept
// in PlayerPrefs (it is global, not part of the story save).
public class RiftDirector : MonoBehaviour
{
    public const string BestWavesKey = "RiftBestWaves";
    public const string BestTimeKey = "RiftBestTime";

    [Header("Run")]
    [SerializeField] private WaveDefinition[] waves;
    [SerializeField] private UpgradeDefinition[] upgradePool;
    [SerializeField] private RiftPortal[] portals;
    [SerializeField] private Transform enemiesRoot;
    [SerializeField] private float introDelay = 3f;
    [SerializeField] private float waveTitleDelay = 1.6f;

    [Header("Player")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerInputReader playerInput;
    [SerializeField] private PlayerRespawn respawn;
    [SerializeField] private PlayerElements elements;
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private PerfectDodge dodge;
    [SerializeField] private RiftUpgrades upgrades;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private ItemData potion;

    [Header("World")]
    [SerializeField] private AttackTokens tokens;
    [SerializeField] private BossController boss;
    [SerializeField] private CanvasGroup bossBar;

    [Header("Events")]
    [Tooltip("Raised after each cleared wave (payload: the WaveDefinition)")]
    [SerializeField] private GameEvent waveCleared;

    [Header("UI")]
    [SerializeField] private UpgradeCardsView cards;
    [SerializeField] private RiftSummaryView summary;

    private readonly HashSet<Health> alive = new();
    private EnemyPool pool;
    private readonly HashSet<Health> watched = new();   // Died subscribed once per (pooled) enemy
    private int wave, toSpawn, wavesCleared, kills, perfectDodges, nextPortal;
    private float damage, runTime;
    private bool running, over;

    public int Wave => wave;
    public int Remaining => toSpawn + alive.Count;

    void Awake()
    {
        pool = new GameObject("EnemyPool").AddComponent<EnemyPool>();
        pool.transform.SetParent(transform, false);
    }

    void OnEnable()
    {
        playerHealth.Died += OnPlayerDied;
        dodge.Performed += OnPerfectDodge;
        Health.AnyDamaged += OnAnyDamaged;
    }

    void OnDisable()
    {
        playerHealth.Died -= OnPlayerDied;
        dodge.Performed -= OnPerfectDodge;
        Health.AnyDamaged -= OnAnyDamaged;
    }

    void Start()
    {
        // Every ability from the start; death ends the run instead of respawning
        foreach (var e in new[] { Element.Fire, Element.Ice, Element.Lightning })
            elements.SetUnlocked(e, true);
        elements.SelectStance(Element.Fire);
        rewind.Unlocked = true;
        dodge.enabled = true;
        respawn.enabled = false;
        int potions = Difficulty.Current.startPotions;
        if (potion != null && potions > 0) inventory.Inventory.TryAdd(potion, potions);
        boss.gameObject.SetActive(false);
        bossBar.alpha = 0f;
        ObjectiveText.Set("");
        StartCoroutine(Run());
    }

    void Update()
    {
        if (running && !over && !GamePause.IsPaused) runTime += Time.unscaledDeltaTime;
    }

    private IEnumerator Run()
    {
        TitleCard.Show("CHRONO RIFT", "survive the waves");
        yield return new WaitForSeconds(introDelay);
        running = true;

        for (int i = 0; i < waves.Length && !over; i++)
        {
            wave = i + 1;
            var def = waves[i];
            TitleCard.Show($"WAVE {wave}", def.subtitle);
            toSpawn = def.EnemyCount;
            UpdateHud();
            yield return new WaitForSeconds(waveTitleDelay);
            yield return SpawnWave(def);
            while (Remaining > 0 && !over) yield return null;
            if (over) yield break;

            wavesCleared = wave;
            if (waveCleared != null) waveCleared.Raise(def);
            if (i == waves.Length - 1) break;
            Toast.Show($"Wave {wave} cleared");
            yield return new WaitForSeconds(1f);
            yield return PickCard();
        }
        if (!over) yield return EndRun(true);
    }

    private IEnumerator SpawnWave(WaveDefinition def)
    {
        var difficulty = Difficulty.Current;
        float scale = RiftRules.HealthScale(wave, difficulty.riftHealthPerWave) * difficulty.enemyHealth;
        if (def.boss) SpawnBoss(scale);
        foreach (var group in def.groups)
            for (int n = 0; n < group.count && !over; n++)
            {
                Spawn(group.prefab, scale, def.speedMultiplier);
                yield return new WaitForSeconds(def.spawnInterval);
            }
    }

    private void Spawn(GameObject prefab, float healthScale, float speed)
    {
        var portal = portals[nextPortal++ % portals.Length];
        Vector2 jitter = Random.insideUnitCircle * 0.8f;
        Vector3 pos = portal.SpawnPoint + new Vector3(jitter.x, 0f, jitter.y);
        Vector3 toCentre = -portal.SpawnPoint;
        toCentre.y = 0f;
        var rot = toCentre.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCentre) : Quaternion.identity;

        // Pooled: the brain gets its scene references before it wakes
        var go = pool.Spawn(prefab, pos, rot, enemiesRoot, e =>
        {
            if (!e.TryGetComponent(out EnemyBrain brain)) return;
            brain.Init(playerHealth, tokens);
            brain.Hunt = true;
            brain.SpeedMultiplier = speed;
        });
        portal.Flare();
        Track(go.GetComponent<Health>(), healthScale);
    }

    private void SpawnBoss(float healthScale)
    {
        boss.gameObject.SetActive(true);
        boss.enabled = true;
        bossBar.alpha = 1f;
        Track(boss.GetComponent<Health>(), healthScale);
    }

    private void Track(Health h, float healthScale)
    {
        toSpawn--;
        if (h == null) { UpdateHud(); return; }
        float baseMax = h.TryGetComponent(out PooledEnemy pooled) ? pooled.BaseMaxHealth : h.Max;
        h.SetMax(baseMax * healthScale);
        h.ResetFull();
        alive.Add(h);
        if (watched.Add(h)) h.Died += () => OnEnemyDied(h);
        UpdateHud();
    }

    private void OnEnemyDied(Health h)
    {
        if (!alive.Remove(h)) return;
        kills++;
        upgrades.OnEnemyDied(h);
        if (boss != null && h.gameObject == boss.gameObject) bossBar.alpha = 0f;
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (over || wave == 0) return;
        ObjectiveText.Set($"WAVE {wave} / {waves.Length}   ·   {Remaining} LEFT");
    }

    // --- upgrade cards ---
    private IEnumerator PickCard()
    {
        var hand = UpgradeDeck.Draw(upgradePool, new List<UpgradeDefinition>(upgrades.Taken), 3, () => Random.value);
        if (hand.Count == 0) yield break;
        UpgradeDefinition chosen = null;
        SetModal(true);
        cards.Show(hand, c => chosen = c);
        while (chosen == null) yield return null;
        SetModal(false);
        upgrades.Apply(chosen);
        Toast.Show($"{chosen.displayName}: {chosen.description}");
    }

    private void SetModal(bool on)
    {
        GamePause.Set(this, on);
        GamePause.ModalOpen = on;
        playerInput.enabled = !on;
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    // --- end of the run ---
    private void OnPlayerDied()
    {
        if (over) return;
        StopAllCoroutines();
        StartCoroutine(EndRun(false));
    }

    private IEnumerator EndRun(bool victory)
    {
        over = true;
        ObjectiveText.Set("");
        yield return new WaitForSecondsRealtime(victory ? 2.2f : 2.5f);

        int bestWaves = PlayerPrefs.GetInt(BestWavesKey, 0);
        float bestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);
        bool newBest = RiftRules.IsNewBest(wavesCleared, runTime, victory, bestWaves, bestTime);
        if (newBest)
        {
            PlayerPrefs.SetInt(BestWavesKey, wavesCleared);
            if (victory) PlayerPrefs.SetFloat(BestTimeKey, runTime);
            PlayerPrefs.Save();
        }

        SetModal(true);
        summary.RunAgain += RunAgain;
        summary.MainMenu += ToMainMenu;
        summary.Show(new RiftSummaryView.Stats
        {
            victory = victory,
            wavesCleared = wavesCleared,
            totalWaves = waves.Length,
            kills = kills,
            perfectDodges = perfectDodges,
            damage = damage,
            time = runTime,
            newBest = newBest,
            best = BestText(),
        }, upgrades.Taken);
    }

    public static string BestText()
    {
        int w = PlayerPrefs.GetInt(BestWavesKey, 0);
        float t = PlayerPrefs.GetFloat(BestTimeKey, 0f);
        if (w == 0) return "No best run yet";
        return t > 0f ? $"Best run: full clear in {RiftRules.FormatTime(t)}" : $"Best run: {w} waves cleared";
    }

    private void RunAgain()
    {
        GamePause.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ToMainMenu()
    {
        GamePause.Clear();
        SceneManager.LoadScene(GameLaunch.MainMenuScene);
    }

    // --- stats ---
    private void OnPerfectDodge(Vector3 _) => perfectDodges++;

    private void OnAnyDamaged(Health target, float amount, Vector3 point)
    {
        if (target != playerHealth && running && !over) damage += amount;
    }
}
