using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

// Pause menu (UI Toolkit), Esc / Start: Resume, Settings, Restart, Main Menu,
// Quit. Restart = last save in the story, a fresh run in the Chrono Rift.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [SerializeField] private PlayerInputReader playerInput;

    private InputAction pause;
    private VisualElement root, main, settings;
    private bool open;

    public static bool IsOpen { get; private set; }   // touch controls hide behind the menu

    private static bool InRift => Object.FindAnyObjectByType<RiftDirector>() != null;

    void Start()
    {
        pause = InputSystem.actions.FindAction("Player/Pause");
        var doc = document.rootVisualElement;
        root = doc.Q("pause-root");
        main = doc.Q("pause-main");
        settings = doc.Q("settings-panel");

        doc.Q<Button>("resume").clicked += () => SetOpen(false);
        doc.Q<Button>("pause-settings").clicked += () => ShowSettings(true);
        doc.Q<Button>("settings-back").clicked += () => ShowSettings(false);
        doc.Q<Button>("restart").clicked += Restart;
        doc.Q<Button>("main-menu").clicked += ToMainMenu;
        doc.Q<Button>("pause-quit").clicked += Quit;
        SettingsPanel.Bind(settings);

        bool rift = InRift;
        doc.Q<Label>("pause-subtitle").text = rift ? "CHRONO RIFT" : "NEON RUINS";
        doc.Q<Button>("restart").text = rift ? "RESTART RUN" : "RESTART FROM SAVE";
        root.AddToClassList("hidden");
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!pause.WasPressedThisFrame() || CutscenePlayer.BlocksPause || GamePause.ModalOpen && !open) return;
        if (open && !settings.ClassListContains("hidden")) ShowSettings(false);   // Esc backs out of settings
        else SetOpen(!open);
    }

    private void SetOpen(bool value)
    {
        open = IsOpen = value;
        root.EnableInClassList("hidden", !value);
        ShowSettings(false);
        GamePause.Set(this, value);
        playerInput.enabled = !value;   // a click on the menu must not swing the blade
        Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = value;
        if (value)
        {
            var story = StoryDirector.Instance;
            root.Q<Label>("logs").text = story == null ? "" : $"DATA-LOGS  {story.LogsFound} / {story.TotalLogs}";
            root.Q<Button>("resume").Focus();
        }
    }

    private void ShowSettings(bool show)
    {
        settings.EnableInClassList("hidden", !show);
        main.EnableInClassList("hidden", show);
        if (show) settings.Q<Slider>("master").Focus();
        else if (open) root.Q<Button>("pause-settings").Focus();
    }

    private void Restart()
    {
        GamePause.Clear();
        if (!InRift) GameLaunch.Mode = LaunchMode.Continue;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static void ToMainMenu()
    {
        GamePause.Clear();
        SceneManager.LoadScene(GameLaunch.MainMenuScene);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        IsOpen = false;
        GamePause.Set(this, false);
    }
}
