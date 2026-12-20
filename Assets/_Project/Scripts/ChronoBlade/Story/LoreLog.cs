using UnityEngine;

// A glowing data-log tablet with a short lore text. Interacting raises the
// "Read" custom event; the prefab's Script Graph (VS_LoreLogRead) runs the
// flow: show the text (pauses the game) -> the story counts it (points +
// save) -> hide the tablet.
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

    public const string ReadEvent = "Read";

    public string Id => logId;

    void Awake() => tabletStart = tablet.localPosition;

    public string GetPrompt(GameObject actor) => "Read data-log";
    public bool CanInteract(GameObject actor) => !read;

    public void Interact(GameObject actor)
    {
        if (read) return;
        Unity.VisualScripting.CustomEvent.Trigger(gameObject, ReadEvent);
    }

    // ---- called by the Script Graph
    public void ShowText()
    {
        SoundPlayer.Instance.Play(readSound, transform.position);
        DialogueRunner.Instance.Play(
            DialogueSequence.Runtime(Speaker.DataLog, title, text, true));
    }

    public void MarkRead() => SetRead(true);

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
