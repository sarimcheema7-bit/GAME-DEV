using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// On-screen controls for phones and tablets (Resources/TouchControls prefab,
// built by ChronoBlade > Setup > Phase 6 - Touch Controls). The joystick and
// buttons act as a virtual gamepad, so every Player action works through its
// existing gamepad binding. Spawned in any scene with a player.
public class TouchControls : MonoBehaviour
{
    // 1 = show the controls on desktop too (testing in the editor)
    public const string ForceKey = "ChronoTouchControls";

    [Tooltip("Joystick, look area and combat buttons: hidden while the game is paused or a cutscene plays")]
    [SerializeField] private GameObject gameplay;
    [Tooltip("Interact: also advances dialogue")]
    [SerializeField] private GameObject interact;
    [SerializeField] private GameObject pause;
    [SerializeField] private TMPro.TMP_Text pauseLabel;

    // Touch bindings that fight the on-screen controls: a tap anywhere attacked,
    // a drag anywhere (even on the joystick) turned the camera
    private const string TapAttack = "<Touchscreen>/primaryTouch/tap";
    private const string PointerLook = "<Pointer>/delta";

    public static bool Enabled => Application.isMobilePlatform || PlayerPrefs.GetInt(ForceKey, 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded += (_, _) => Spawn();
        Spawn();
    }

    private static void Spawn()
    {
        if (!Enabled || FindAnyObjectByType<TouchControls>() != null) return;
        if (FindAnyObjectByType<PlayerInputReader>() == null) return;   // main menu: UI Toolkit takes touches
        var prefab = Resources.Load<TouchControls>("TouchControls");
        if (prefab != null) Instantiate(prefab);
    }

    void OnEnable()
    {
        // The look area sends a virtual mouse delta; real touches stop driving Look directly
        Override("Player/Look", PointerLook, "<Mouse>/delta");
        Override("Player/Attack", TapAttack, "");
    }

    // Keyboard / gamepad prompts baked into the HUD: hide or reword them
    void Start()
    {
        foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include))
        {
            if (t.text == null || t.transform.IsChildOf(transform)) continue;
            if (t.text.StartsWith("WASD move")) t.gameObject.SetActive(false);   // key list along the bottom
            else if (t.text == "E / A  >") t.text = "USE  >";                     // dialogue: next line
            else if (t.text == "ESC / START   SKIP") t.text = "TAP  SKIP";   // the pause button turns into SKIP
        }
    }

    void OnDisable()
    {
        InputSystem.actions.FindAction("Player/Look")?.RemoveAllBindingOverrides();
        InputSystem.actions.FindAction("Player/Attack")?.RemoveAllBindingOverrides();
    }

    private static void Override(string actionName, string path, string newPath)
    {
        var action = InputSystem.actions.FindAction(actionName);
        if (action == null) return;
        for (int i = 0; i < action.bindings.Count; i++)
            if (action.bindings[i].path == path) action.ApplyBindingOverride(i, newPath);
    }

    void Update()
    {
        bool cutscene = CutscenePlayer.Current != null;
        bool menu = GamePause.ModalOpen || PauseScreen.IsOpen || CreditsRoll.Rolling;
        // Pausing dialogue pauses the game too; Interact stays up to advance it
        Show(gameplay, !menu && !cutscene && !GamePause.IsPaused);
        Show(interact, !menu && !cutscene);
        Show(pause, !menu);
        if (pauseLabel != null) pauseLabel.text = cutscene ? "SKIP" : "II";
    }

    private static void Show(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
