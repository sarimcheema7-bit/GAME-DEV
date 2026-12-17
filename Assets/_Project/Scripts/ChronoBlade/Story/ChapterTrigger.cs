using UnityEngine;

// Entering this volume starts a chapter (once, and only in story order)
[RequireComponent(typeof(Collider))]
public class ChapterTrigger : MonoBehaviour
{
    [SerializeField] private StoryChapter chapter;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || StoryDirector.Instance == null) return;
        StoryDirector.Instance.TryEnterChapter(chapter);
    }
}
