using UnityEngine;

// Methods that Timeline signals call (wired through SignalReceivers):
// dialogue, title cards, ECHO's entrance, the Shard burst, the dawn.
public class CutsceneActions : MonoBehaviour
{
    [SerializeField] private EchoCompanion echo;
    [SerializeField] private DawnTransition dawn;
    [SerializeField] private GameObject burstVfx;
    [SerializeField] private SoundData burstSound;
    [Tooltip("Light flashed during a Shard / Core burst")]
    [SerializeField] private Light burstLight;
    [Tooltip("Peak intensity of the burst light")]
    [SerializeField] private float burstIntensity = 25f;

    private Color burstColor = Color.white;
    private string shardName = "", stanceName = "";
    private float burst;

    public void SetBurstColor(Color c) => burstColor = c;

    public void SetShard(ElementDefinition e)
    {
        burstColor = e.color;
        shardName = e.shardName.ToUpperInvariant();
        stanceName = e.displayName.ToLowerInvariant();
    }

    public void ShardTitle() => TitleCard.Show($"{shardName} SHARD", $"{stanceName} stance unlocked");

    public void PlayDialogue(DialogueSequence seq)
    {
        // a skip jumps over the signals and fires them late: drop their lines
        if (!CutscenePlayer.SpeaksNow) return;
        if (DialogueRunner.Instance != null) DialogueRunner.Instance.Play(seq);
    }

    public void ShowTitle(string text)
    {
        // "TITLE|subtitle"
        int bar = text.IndexOf('|');
        if (bar < 0) TitleCard.Show(text);
        else TitleCard.Show(text.Substring(0, bar), text.Substring(bar + 1));
    }

    public void EchoAppear()
    {
        if (echo != null) echo.Appear();
    }

    public void Burst()
    {
        Vector3 at = burstLight != null ? burstLight.transform.position : transform.position;
        VfxPool.Spawn(burstVfx, at, Quaternion.identity, 1.5f, burstColor);
        SoundPlayer.Instance.Play(burstSound, at);
        burst = 1f;
    }

    public void BeginDawn()
    {
        if (dawn != null) dawn.Begin();
    }

    public void CompleteDawn()
    {
        if (dawn != null) dawn.Complete();
    }

    public void EchoFarewell()
    {
        if (echo != null) echo.FadeOut();
    }

    void Update()
    {
        if (burstLight == null) return;
        burst = Mathf.MoveTowards(burst, 0f, Time.unscaledDeltaTime * 1.5f);
        burstLight.enabled = burst > 0f;
        burstLight.color = burstColor;
        burstLight.intensity = burstIntensity * burst * burst;
    }
}
