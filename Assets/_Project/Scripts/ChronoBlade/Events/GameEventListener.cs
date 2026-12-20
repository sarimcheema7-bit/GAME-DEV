using UnityEngine;
using UnityEngine.Events;

// Inspector-friendly listener: forwards a channel to a UnityEvent
public class GameEventListener : MonoBehaviour
{
    [SerializeField] private GameEvent channel;
    [SerializeField] private UnityEvent<UnityEngine.Object> response;

    void OnEnable() { if (channel != null) channel.Raised += Respond; }
    void OnDisable() { if (channel != null) channel.Raised -= Respond; }

    private void Respond(UnityEngine.Object payload) => response.Invoke(payload);
}
