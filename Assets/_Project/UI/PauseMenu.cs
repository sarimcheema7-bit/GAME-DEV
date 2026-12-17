using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameStart game;
    [SerializeField] private PlayerInputReader playerInput;
    private InputAction pause;

    void Start()
    {
        pause = InputSystem.actions.FindAction("Player/Pause");
        panel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Esc / Start skips cutscenes instead of pausing
        if (pause.WasPressedThisFrame() && !CutscenePlayer.BlocksPause) Toggle();
    }

    public void Toggle()
    {
        bool paused = !panel.activeSelf;
        panel.SetActive(paused);
        GamePause.Set(this, paused);
        playerInput.enabled = !paused;   // клик по кнопке меню — не удар
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    public void NewGame() => game.NewGame();

    public void MainMenu()
    {
        GamePause.Clear();
        UnityEngine.SceneManagement.SceneManager.LoadScene(GameLaunch.MainMenuScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
