using System;
using UnityEngine;
using UnityEngine.Events;

// ScriptableObject event channel: the raiser and the listeners only share
// the asset (EnemyKilled, ShardCollected, LogCollected, ChapterCompleted,
// WaveCleared). The payload is whatever object the raiser passes.
[CreateAssetMenu(menuName = "ChronoBlade/Game Event")]
public class GameEvent : ScriptableObject
{
    [TextArea] public string note = "";

    public event Action<UnityEngine.Object> Raised;

    public void Raise(UnityEngine.Object payload = null) => Raised?.Invoke(payload);
}
