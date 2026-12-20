using UnityEngine;
using UnityEngine.UI;

// Low health: a red vignette that pulses with a heartbeat. The beat speeds
// up as health drops.
public class LowHealthPulse : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private Image vignette;
    [SerializeField] private SoundData heartbeat;
    [Tooltip("Starts below this share of max health")]
    [SerializeField] private float threshold = 0.3f;
    [SerializeField] private float maxAlpha = 0.55f;
    [Tooltip("Beats per second at the threshold and near death")]
    [SerializeField] private Vector2 beatRate = new(1.1f, 2f);

    private float phase;

    void Update()
    {
        float share = health.IsAlive ? health.Current / health.Max : 0f;
        bool low = health.IsAlive && share < threshold && !GamePause.IsPaused;
        if (!low)
        {
            SetAlpha(Mathf.MoveTowards(vignette.color.a, 0f, Time.unscaledDeltaTime * 2f));
            phase = 0f;
            return;
        }

        float danger = 1f - share / threshold;   // 0 at the threshold, 1 near death
        float rate = Mathf.Lerp(beatRate.x, beatRate.y, danger);
        float before = phase;
        phase += Time.unscaledDeltaTime * rate;
        if (Mathf.Floor(phase) > Mathf.Floor(before) || before == 0f)
        {
            SoundPlayer.Instance.Play(heartbeat, health.transform.position);
            Rumble.Pulse(0.25f, 0f, 0.12f);
        }
        // double thump shape: a sharp peak, a smaller one, then rest
        float f = phase - Mathf.Floor(phase);
        float beat = Mathf.Exp(-f * 14f) + 0.6f * Mathf.Exp(-Mathf.Abs(f - 0.22f) * 18f);
        SetAlpha(maxAlpha * (0.35f + 0.65f * Mathf.Clamp01(beat)) * (0.5f + 0.5f * danger));
    }

    private void SetAlpha(float a)
    {
        var c = vignette.color;
        c.a = a;
        vignette.color = c;
        vignette.enabled = a > 0.001f;
    }
}
