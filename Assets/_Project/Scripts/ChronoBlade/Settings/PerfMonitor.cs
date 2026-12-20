using UnityEngine;
using UnityEngine.SceneManagement;

// Profiling helper for the Windows build (Docs/PERFORMANCE.md). Off unless the
// player is started with -perflog:
//   ChronoBlade.exe -perflog [-perfscene Ruins] [-perfquit 60]
// Every 5 s it logs average / worst FPS and frame time to the player log.
public class PerfMonitor : MonoBehaviour
{
    private const float Window = 5f;

    private float elapsed, worst, quitAfter;
    private int frames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "-perflog") < 0) return;
        var go = new GameObject("PerfMonitor");
        DontDestroyOnLoad(go);
        var monitor = go.AddComponent<PerfMonitor>();
        string scene = Arg(args, "-perfscene");
        if (float.TryParse(Arg(args, "-perfquit"), out float quit)) monitor.quitAfter = quit;
        if (!string.IsNullOrEmpty(scene)) SceneManager.LoadScene(scene);
        Debug.Log($"[Perf] logging every {Window} s, {Screen.width}x{Screen.height}, vSync {QualitySettings.vSyncCount}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
    }

    private static string Arg(string[] args, string name)
    {
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        frames++;
        if (dt > worst) worst = dt;
        if (elapsed >= Window)
        {
            Debug.Log($"[Perf] {SceneManager.GetActiveScene().name}: avg {frames / elapsed:0.0} FPS " +
                      $"({1000f * elapsed / frames:0.00} ms), worst frame {1000f * worst:0.0} ms, " +
                      $"mono heap {System.GC.GetTotalMemory(false) / (1024 * 1024)} MB");
            elapsed = 0f;
            frames = 0;
            worst = 0f;
        }
        if (quitAfter > 0f && Time.realtimeSinceStartup > quitAfter) Application.Quit();
    }
}
