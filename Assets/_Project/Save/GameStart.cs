using UnityEngine;
using UnityEngine.SceneManagement;

// Старт уровня: сброс задания, загрузка сохранения, точка возрождения
public class GameStart : MonoBehaviour
{
    [SerializeField] private Objective objective;
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private PlayerRespawn respawn;
    [SerializeField] private Transform startPoint;
    [SerializeField] private int slot = 0;

    void Start()
    {
        objective.ResetRuntime();
        respawn.RespawnPoint = startPoint;
        GamePause.Clear();
        if (GameLaunch.Mode == LaunchMode.NewStory)
        {
            saveSystem.Delete(slot);          // новая история
            GameLaunch.Mode = LaunchMode.Continue;
        }
        else if (saveSystem.TryLoad(slot))
            Toast.Show("Game loaded");
    }

    public void NewGame()
    {
        GameLaunch.Mode = LaunchMode.NewStory;
        GamePause.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
