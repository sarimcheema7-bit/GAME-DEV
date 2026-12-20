using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Three upgrade cards after a cleared wave. Time stays paused until one is
// picked; mouse and gamepad both work (uGUI navigation).
public class UpgradeCardsView : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private UpgradeCardView[] cards;
    [Tooltip("Fade-in time; the cards ignore input until it ends, s")]
    [SerializeField] private float fade = 0.45f;

    private List<UpgradeDefinition> hand;
    private Action<UpgradeDefinition> picked;

    void Awake()
    {
        Hide();
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].Button.onClick.AddListener(() => Pick(index));
        }
    }

    public void Show(List<UpgradeDefinition> options, Action<UpgradeDefinition> onPicked)
    {
        hand = options;
        picked = onPicked;
        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < options.Count;
            cards[i].gameObject.SetActive(used);
            if (used) cards[i].Bind(options[i]);
        }
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / fade;
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        if (EventSystem.current != null && cards.Length > 0)
            EventSystem.current.SetSelectedGameObject(cards[0].gameObject);
    }

    private void Pick(int index)
    {
        if (!group.interactable || hand == null || index >= hand.Count) return;
        var card = hand[index];
        var done = picked;
        hand = null;
        picked = null;
        Hide();
        done?.Invoke(card);
    }

    private void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        gameObject.SetActive(false);
    }
}
