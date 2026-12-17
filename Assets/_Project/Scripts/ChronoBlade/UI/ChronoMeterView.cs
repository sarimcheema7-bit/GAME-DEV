using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Neon Chrono Meter bar with a marker at the rewind cost and an
// "R REWIND" tag that lights up when rewind is ready
public class ChronoMeterView : MonoBehaviour
{
    [SerializeField] private PlayerChrono chrono;
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text rewindTag;
    [SerializeField] private Color low = new(0.6f, 0.2f, 1f);
    [SerializeField] private Color ready = new(1f, 0.17f, 0.84f);
    [Tooltip("Fill animation speed, fraction per second")]
    [SerializeField] private float speed = 2f;

    void Update()
    {
        var meter = chrono.Meter;
        if (meter == null) return;
        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, meter.Fraction,
                                            speed * Time.unscaledDeltaTime);
        bool canRewind = rewind.Ready;
        fill.color = meter.Value >= rewind.Cost ? ready : low;

        float cd = rewind.CooldownRemaining;
        rewindTag.text = !rewind.Unlocked ? "REWIND LOCKED"
                       : rewind.Rewinding ? "<< REWINDING"
                       : cd > 0f ? $"R  REWIND {cd:0}s" : "R  REWIND";
        rewindTag.alpha = canRewind
            ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 0.35f;
    }
}
