using System.Collections;
using UnityEngine;

// Shows a title card shortly after the level starts
public class ShowTitleOnStart : MonoBehaviour
{
    [SerializeField] private string title = "CHRONOBLADE";
    [SerializeField] private string subtitle = "NEON RUINS";
    [Tooltip("Delay after the scene starts, s")]
    [SerializeField] private float delay = 0.5f;

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(delay);
        TitleCard.Show(title, subtitle);
    }
}
