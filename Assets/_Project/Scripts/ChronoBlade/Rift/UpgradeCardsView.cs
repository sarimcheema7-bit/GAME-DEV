using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Three upgrade cards after a cleared wave (UI Toolkit, RiftCards.uxml).
// Time stays paused until one is picked. Cards grow and their diamond turns
// on hover (mouse) or focus (gamepad); they ignore input while fading in,
// so a button held in the fight can't pick one by accident.
public class UpgradeCardsView : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [Tooltip("Fade-in time; the cards ignore input until it ends, s")]
    [SerializeField] private float fade = 0.45f;

    private VisualElement root;
    private readonly Button[] cards = new Button[3];
    private List<UpgradeDefinition> hand;
    private Action<UpgradeDefinition> picked;
    private bool interactable;

    void Start()
    {
        root = document.rootVisualElement.Q("cards-root");
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i] = root.Q<Button>("card-" + i);
            cards[i].clicked += () => Pick(index);
        }
        Hide();
    }

    public void Show(List<UpgradeDefinition> options, Action<UpgradeDefinition> onPicked)
    {
        hand = options;
        picked = onPicked;
        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < options.Count;
            cards[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
            if (used) Bind(cards[i], options[i]);
        }
        root.RemoveFromClassList("hidden");
        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    private static void Bind(Button card, UpgradeDefinition def)
    {
        foreach (UpgradeRarity r in Enum.GetValues(typeof(UpgradeRarity)))
            card.EnableInClassList("rarity-" + r.ToString().ToLowerInvariant(), r == def.rarity);
        card.Q("icon").style.backgroundColor = def.color;
        card.Q<Label>("title").text = def.displayName.ToUpperInvariant();
        var rarity = card.Q<Label>("rarity");
        rarity.text = def.rarity.ToString().ToUpperInvariant();
        rarity.style.color = RarityColor(def.rarity);
        card.Q<Label>("description").text = def.description;
    }

    public static Color RarityColor(UpgradeRarity r) => r switch
    {
        UpgradeRarity.Common => new Color(0f, 0.9f, 1f),
        UpgradeRarity.Rare => new Color(1f, 0.17f, 0.84f),
        _ => new Color(1f, 0.75f, 0.1f),
    };

    private IEnumerator FadeIn()
    {
        interactable = false;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            root.style.opacity = t / fade;
            yield return null;
        }
        root.style.opacity = 1f;
        interactable = true;
        cards[0].Focus();
    }

    private void Pick(int index)
    {
        if (!interactable || hand == null || index >= hand.Count) return;
        var card = hand[index];
        var done = picked;
        hand = null;
        picked = null;
        Hide();
        done?.Invoke(card);
    }

    private void Hide()
    {
        interactable = false;
        root.AddToClassList("hidden");
    }
}
