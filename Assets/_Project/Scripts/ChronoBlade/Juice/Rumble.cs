using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Gamepad rumble pulses (if a gamepad is connected). Stops while paused and
// when the app quits, so a pad is never left buzzing.
public class Rumble : MonoBehaviour
{
    private static Rumble instance;
    private Coroutine running;

    public static void Pulse(float low, float high, float duration)
    {
        if (Gamepad.current == null) return;
        if (instance == null)
        {
            instance = new GameObject("Rumble").AddComponent<Rumble>();
            DontDestroyOnLoad(instance.gameObject);
        }
        if (instance.running != null) instance.StopCoroutine(instance.running);
        instance.running = instance.StartCoroutine(instance.Run(low, high, duration));
    }

    private IEnumerator Run(float low, float high, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            var pad = Gamepad.current;
            if (pad == null) yield break;
            float k = 1f - t / duration;   // fades out
            if (GamePause.IsPaused) pad.SetMotorSpeeds(0f, 0f);
            else pad.SetMotorSpeeds(low * k, high * k);
            yield return null;
        }
        Stop();
    }

    private void Stop()
    {
        running = null;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    void OnApplicationQuit() => Stop();
    void OnDisable() => Gamepad.current?.SetMotorSpeeds(0f, 0f);
}
