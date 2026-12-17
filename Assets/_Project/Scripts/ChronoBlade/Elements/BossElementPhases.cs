using TMPro;
using UnityEngine;

// The Hollow King's weakness changes with his phase (Lightning, then Fire).
// The change shows on his core colour, the boss bar and a toast.
public class BossElementPhases : MonoBehaviour
{
    [SerializeField] private BossController boss;
    [SerializeField] private ElementalAffinity affinity;
    [SerializeField] private BossCorePulse core;
    [Tooltip("Boss bar name label (scene object)")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private string bossName = "THE HOLLOW KING";
    [SerializeField] private Element phase1Weakness = Element.Lightning;
    [SerializeField] private Element phase2Weakness = Element.Fire;

    void OnEnable() => boss.PhaseChanged += OnPhase;
    void OnDisable() => boss.PhaseChanged -= OnPhase;
    void Start() => Apply(phase1Weakness, false);

    private void OnPhase(int phase) =>
        Apply(phase >= 2 ? phase2Weakness : phase1Weakness, phase >= 2);

    private void Apply(Element weakness, bool announce)
    {
        affinity.Set(weakness, Element.None);
        var def = affinity.Definition(weakness);
        if (def == null) return;
        core.SetColor(def.color);
        if (label != null)
            label.text = $"{bossName}   <size=70%><color=#{ColorUtility.ToHtmlStringRGB(def.color)}>"
                       + $"WEAK: {def.displayName.ToUpperInvariant()}</color></size>";
        if (announce)
            Toast.Show($"The Hollow King shifts! Weakness: {def.displayName.ToUpperInvariant()}");
    }
}
