using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Victory / Run Over screen (UI Toolkit, RiftSummary.uxml): run stats, the
// cards taken, the best run, Run Again and Main Menu
public class RiftSummaryView : MonoBehaviour
{
    public struct Stats
    {
        public bool victory;
        public int wavesCleared, totalWaves, kills, perfectDodges;
        public float damage, time;
        public bool newBest;
        public string best;
    }

    [SerializeField] private UIDocument document;

    private VisualElement root;

    public event Action RunAgain, MainMenu;

    void Start()
    {
        root = document.rootVisualElement.Q("summary-root");
        root.Q<Button>("run-again").clicked += () => RunAgain?.Invoke();
        root.Q<Button>("summary-menu").clicked += () => MainMenu?.Invoke();
        root.AddToClassList("hidden");
    }

    public void Show(Stats s, IReadOnlyList<UpgradeDefinition> cards)
    {
        var title = root.Q<Label>("summary-title");
        title.text = s.victory ? "VICTORY" : "RUN OVER";
        title.EnableInClassList("victory", s.victory);
        title.EnableInClassList("defeat", !s.victory);
        root.Q<Label>("summary-stats").text =
            $"Waves cleared   {s.wavesCleared} / {s.totalWaves}\n" +
            $"Kills   {s.kills}\n" +
            $"Damage dealt   {Mathf.RoundToInt(s.damage)}\n" +
            $"Perfect dodges   {s.perfectDodges}\n" +
            $"Time   {RiftRules.FormatTime(s.time)}";
        root.Q<Label>("summary-best").text = (s.newBest ? "NEW BEST!   " : "") + s.best;

        var row = root.Q("summary-cards");
        row.Clear();
        foreach (var card in cards)
        {
            var icon = new VisualElement();
            icon.AddToClassList("summary-card");
            icon.style.backgroundColor = card.color;
            icon.tooltip = card.displayName;
            icon.Add(new Label(Initials(card.displayName)));
            row.Add(icon);
        }

        root.style.opacity = 0f;
        root.RemoveFromClassList("hidden");
        StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            root.style.opacity = t / 0.6f;
            yield return null;
        }
        root.style.opacity = 1f;
        root.Q<Button>("run-again").Focus();
    }

    private static string Initials(string name)
    {
        string s = "";
        foreach (var p in name.Split(' ')) if (p.Length > 0) s += char.ToUpperInvariant(p[0]);
        return s.Length > 2 ? s.Substring(0, 2) : s;
    }
}
