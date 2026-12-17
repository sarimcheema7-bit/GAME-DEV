using UnityEngine;

// A glowing data-log tablet with a short lore text. Reading it pauses the
// game and shows the text in the dialogue box; the story counts it.
public class LoreLog : MonoBehaviour, IInteractable, ISaveable
{
    [SerializeField] private string logId = "log01";
    [SerializeField] private string title = "DATA-LOG 01";
    [TextArea(3, 6)]
    [SerializeField] private string text;
    [SerializeField] private SoundData readSound;
    [SerializeField] private Transform tablet;
    [Tooltip("Hover bob height, m")]
    [SerializeField] private float bob = 0.1f;

    private Vector3 tabletStart;
    private bool read;

    public string Id => logId;

    void Awake() => tabletStart = tablet.localPosition;

    public string GetPrompt(GameObject actor) => "Read data-log";
    public bool CanInteract(GameObject actor) => !read;

    public void Interact(GameObject actor)
    {
        if (read) return;
        SoundPlayer.Instance.Play(readSound, transform.position);
        DialogueRunner.Instance.Play(
            DialogueSequence.Runtime(Speaker.DataLog, title, text, true));
        SetRead(true);
        StoryDirector.Instance.CollectLog(logId);
    }

    private void SetRead(bool value)
    {
        read = value;
        tablet.gameObject.SetActive(!value);
    }

    void Update()
    {
        if (read) return;
        tablet.localPosition = tabletStart + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * bob);
    }

    public string CaptureJson() => read ? "1" : "0";
    public void RestoreJson(string json) => SetRead(json == "1");
}
