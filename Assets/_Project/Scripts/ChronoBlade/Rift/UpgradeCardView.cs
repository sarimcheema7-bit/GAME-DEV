using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One upgrade card: grows and glows on hover (mouse) or selection (gamepad).
// Animates on unscaled time, since the game is paused while cards are up.
public class UpgradeCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
                                              ISelectHandler, IDeselectHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text rarity;
    [SerializeField] private float hoverScale = 1.08f;

    private bool hovered, selected;
    private float k;
    private Color frameColor;

    public Button Button => button;

    public static Color RarityColor(UpgradeRarity r) => r switch
    {
        UpgradeRarity.Common => new Color(0f, 0.9f, 1f),
        UpgradeRarity.Rare => new Color(1f, 0.17f, 0.84f),
        _ => new Color(1f, 0.75f, 0.1f),
    };

    public void Bind(UpgradeDefinition card)
    {
        frameColor = RarityColor(card.rarity);
        title.text = card.displayName.ToUpperInvariant();
        description.text = card.description;
        rarity.text = card.rarity.ToString().ToUpperInvariant();
        rarity.color = frameColor;
        icon.color = card.color;
        hovered = selected = false;
        k = 0f;
        Apply();
    }

    public void OnPointerEnter(PointerEventData _) => hovered = true;
    public void OnPointerExit(PointerEventData _) => hovered = false;
    public void OnSelect(BaseEventData _) => selected = true;
    public void OnDeselect(BaseEventData _) => selected = false;

    void Update()
    {
        k = Mathf.MoveTowards(k, hovered || selected ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        Apply();
    }

    private void Apply()
    {
        transform.localScale = Vector3.one * Mathf.Lerp(1f, hoverScale, k);
        if (frame != null) frame.color = Color.Lerp(frameColor * 0.7f, frameColor * 1.6f, k);
        if (icon != null) icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f + 90f * k);
    }
}
