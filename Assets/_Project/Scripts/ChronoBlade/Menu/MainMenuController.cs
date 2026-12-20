using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Main menu (UI Toolkit): Continue / New Story / Chrono Rift / Settings / Quit.
// Mouse, keyboard and gamepad all work (focus starts on the first button).
public class MainMenuController : MonoBehaviour
{
    private const string MasterVolumeKey = "MasterVolume";

    [SerializeField] private UIDocument document;
    [Tooltip("Scene of the roguelite mode")]
    [SerializeField] private string riftScene = "ChronoRift";
    [Tooltip("Title glow pulse speed, rad/s")]
    [SerializeField] private float pulseSpeed = 2.4f;

    private Button continueButton, riftButton;
    private VisualElement main, settings, howTo, titleBlock;
    private Label title, status;

    void OnEnable()
    {
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        GamePause.Clear();
        AudioListener.volume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        var root = document.rootVisualElement;
        main = root.Q("main");
        settings = root.Q("settings-panel");
        title = root.Q<Label>("title");
        status = root.Q<Label>("status");

        continueButton = root.Q<Button>("continue");
        continueButton.clicked += Continue;
        continueButton.SetEnabled(SaveSystem.Exists(0));
        root.Q<Button>("new-story").clicked += NewStory;
        riftButton = root.Q<Button>("rift");
        riftButton.clicked += Rift;
        root.Q<Button>("settings").clicked += () => ShowSettings(true);
        root.Q<Button>("settings-back").clicked += () => ShowSettings(false);
        howTo = root.Q("how-to-panel");
        titleBlock = root.Q("title-block");
        root.Q<Button>("how-to").clicked += () => ShowHowTo(true);
        root.Q<Button>("how-to-back").clicked += () => ShowHowTo(false);
        root.Q<Label>("best").text = GameLaunch.RiftUnlocked ? RiftDirector.BestText() : "";
        root.Q<Button>("quit").clicked += Quit;

        var master = root.Q<Slider>("master");
        master.value = AudioListener.volume;
        master.RegisterValueChangedCallback(e =>
        {
            AudioListener.volume = e.newValue;
            PlayerPrefs.SetFloat(MasterVolumeKey, e.newValue);
        });
        var debug = root.Q<Toggle>("rift-debug");
        debug.value = PlayerPrefs.GetInt(GameLaunch.RiftDebugKey, 0) == 1;
        debug.RegisterValueChangedCallback(e =>
        {
            PlayerPrefs.SetInt(GameLaunch.RiftDebugKey, e.newValue ? 1 : 0);
            RefreshRift();
        });

        RefreshRift();
        (continueButton.enabledSelf ? continueButton : root.Q<Button>("new-story")).Focus();
    }

    private void RefreshRift()
    {
        bool unlocked = GameLaunch.RiftUnlocked;
        riftButton.text = unlocked ? "CHRONO RIFT" : "CHRONO RIFT  [LOCKED]";
        riftButton.EnableInClassList("locked", !unlocked);
    }

    void Update()
    {
        if (title == null) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        title.style.color = Color.Lerp(new Color(0f, 0.75f, 0.95f), new Color(0.55f, 1f, 1f), k);
        title.style.scale = new Scale(Vector3.one * (1f + 0.015f * k));
    }

    private void Continue()
    {
        GameLaunch.Mode = LaunchMode.Continue;
        SceneManager.LoadScene(GameLaunch.StoryScene);
    }

    private void NewStory()
    {
        GameLaunch.Mode = LaunchMode.NewStory;
        SceneManager.LoadScene(GameLaunch.StoryScene);
    }

    private void Rift()
    {
        if (!GameLaunch.RiftUnlocked)
        {
            status.text = "Finish the story to open the Chrono Rift (or use the debug toggle in Settings).";
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(riftScene))
        {
            status.text = "The Chrono Rift is not built yet.";
            return;
        }
        SceneManager.LoadScene(riftScene);
    }

    private void ShowSettings(bool show)
    {
        settings.EnableInClassList("hidden", !show);
        main.EnableInClassList("hidden", show);
        status.text = "";
        if (show) settings.Q<Slider>("master").Focus();
        else main.Q<Button>("settings").Focus();
    }

    private void ShowHowTo(bool show)
    {
        howTo.EnableInClassList("hidden", !show);
        main.EnableInClassList("hidden", show);
        titleBlock.EnableInClassList("hidden", show);   // the control table needs the room
        status.text = "";
        if (show) howTo.Q<Button>("how-to-back").Focus();
        else main.Q<Button>("how-to").Focus();
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
