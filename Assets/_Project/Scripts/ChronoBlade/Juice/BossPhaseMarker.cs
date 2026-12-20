using UnityEngine;
using UnityEngine.UI;

// A notch on the boss bar at the phase-2 threshold: bright while phase 2 is
// still ahead, then it pulses once and dims
public class BossPhaseMarker : MonoBehaviour
{
    [SerializeField] private BossController boss;
    [SerializeField] private Image notch;
    [SerializeField] private Color ahead = Color.white;
    [SerializeField] private Color passed = new(1f, 1f, 1f, 0.25f);

    private float pulse;

    void OnEnable()
    {
        if (boss != null) boss.PhaseChanged += OnPhase;
    }

    void OnDisable()
    {
        if (boss != null) boss.PhaseChanged -= OnPhase;
    }

    private void OnPhase(int phase)
    {
        if (phase >= 2) pulse = 1f;
        else notch.color = ahead;
    }

    void Update()
    {
        if (boss == null || boss.Phase < 2) { notch.color = ahead; notch.transform.localScale = Vector3.one; return; }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 1.5f);
        notch.color = Color.Lerp(passed, Color.white, pulse);
        notch.transform.localScale = new Vector3(1f + 2f * pulse, 1f + 0.6f * pulse, 1f);
    }
}
