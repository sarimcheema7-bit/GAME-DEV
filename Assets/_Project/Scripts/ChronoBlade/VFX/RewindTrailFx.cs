using UnityEngine;

// Kael leaves a stream of cyan particles while he rewinds
public class RewindTrailFx : MonoBehaviour
{
    [SerializeField] private PlayerRewind rewind;
    [SerializeField] private ParticleSystem trail;

    void OnEnable()
    {
        rewind.Started += OnStarted;
        rewind.Finished += OnFinished;
    }

    void OnDisable()
    {
        rewind.Started -= OnStarted;
        rewind.Finished -= OnFinished;
    }

    private void OnStarted() => trail.Play();
    private void OnFinished() => trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
}
