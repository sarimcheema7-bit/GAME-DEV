using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Dash charge pips under the health bar: full pips glow cyan, the pip
// that is refilling fills up dimly. Extra pips appear for upgrades.
public class DashChargesView : MonoBehaviour
{
    [SerializeField] private PlayerMotor motor;
    [Tooltip("Pip template (Image Type: Filled); cloned for extra charges")]
    [SerializeField] private Image pipTemplate;
    [SerializeField] private Color full = new(0f, 0.9f, 1f, 1f);
    [SerializeField] private Color empty = new(0f, 0.9f, 1f, 0.25f);

    private readonly List<Image> pips = new();

    void Start() => pips.Add(pipTemplate);

    void Update()
    {
        DashCharges c = motor.Charges;
        if (c == null) return;
        while (pips.Count < c.Max)
            pips.Add(Instantiate(pipTemplate, pipTemplate.transform.parent));

        for (int i = 0; i < pips.Count; i++)
        {
            Image pip = pips[i];
            pip.gameObject.SetActive(i < c.Max);
            if (i < c.Current) { pip.fillAmount = 1f; pip.color = full; }
            else if (i == c.Current) { pip.fillAmount = c.Progress01; pip.color = empty; }
            else { pip.fillAmount = 0f; pip.color = empty; }
        }
    }
}
