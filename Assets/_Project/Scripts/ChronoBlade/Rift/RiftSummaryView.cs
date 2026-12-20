using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Victory / Run Over screen: run stats, the cards taken, the best run,
// Run Again and Main Menu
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

    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text statsLabel;
    [SerializeField] private TMP_Text bestLabel;
    [SerializeField] private RectTransform cardRow;
    [SerializeField] private Image cardIconTemplate;
    [SerializeField] private Button runAgain;
    [SerializeField] private Button mainMenu;
    [SerializeField] private Color victoryColor = new(0f, 0.9f, 1f);
    [SerializeField] private Color defeatColor = new(1f, 0.17f, 0.84f);

    public Button RunAgain => runAgain;
    public Button MainMenu => mainMenu;

    void Awake()
    {
        group.alpha = 0f;
        group.interactable = group.blocksRaycasts = false;
        cardIconTemplate.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    public void Show(Stats s, IReadOnlyList<UpgradeDefinition> cards)
    {
        title.text = s.victory ? "VICTORY" : "RUN OVER";
        title.color = s.victory ? victoryColor : defeatColor;
        statsLabel.text =
            $"Waves cleared    <color=#FFFFFF>{s.wavesCleared} / {s.totalWaves}</color>\n" +
            $"Kills    <color=#FFFFFF>{s.kills}</color>\n" +
            $"Damage dealt    <color=#FFFFFF>{Mathf.RoundToInt(s.damage)}</color>\n" +
            $"Perfect dodges    <color=#FFFFFF>{s.perfectDodges}</color>\n" +
            $"Time    <color=#FFFFFF>{RiftRules.FormatTime(s.time)}</color>";
        bestLabel.text = (s.newBest ? "<color=#FFD21A>NEW BEST!</color>   " : "") + s.best;

        foreach (Transform c in cardRow)
            if (c != cardIconTemplate.transform) Destroy(c.gameObject);
        foreach (var card in cards)
        {
            var icon = Instantiate(cardIconTemplate, cardRow);
            icon.gameObject.SetActive(true);
            icon.color = card.color;
            var label = icon.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = Initials(card.displayName);
        }

        gameObject.SetActive(true);
        StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        group.blocksRaycasts = true;
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / 0.6f;
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(runAgain.gameObject);
    }

    private static string Initials(string name)
    {
        var parts = name.Split(' ');
        string s = "";
        foreach (var p in parts) if (p.Length > 0) s += char.ToUpperInvariant(p[0]);
        return s.Length > 2 ? s.Substring(0, 2) : s;
    }
}
