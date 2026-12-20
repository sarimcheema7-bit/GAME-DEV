using UnityEngine;
using UnityEngine.AI;

public class EnemyHitReaction : MonoBehaviour, IPoolable
{
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");

    [SerializeField] private Health health;
    [SerializeField] private Animator animator;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Behaviour brain;  // EnemyBrain или BossController
    [SerializeField] private float knockback = 2.5f;
    [SerializeField] private GameObject[] dropOnDeath;

    [Header("Отклик")]
    [SerializeField] private HitFlash flash;
    [SerializeField] private SoundData hitSound, deathSound;
    [SerializeField] private GameObject deathVfx;

    void OnEnable()
    {
        health.Damaged += OnDamaged;
        health.Died += OnDied;
    }

    void OnDisable()
    {
        health.Damaged -= OnDamaged;
        health.Died -= OnDied;
    }

    private void OnDamaged(float amount, Vector3 point)
    {
        if (health.LastDamageWasTick) return;   // горение: без реакции на каждый тик
        animator.SetTrigger(HitId);
        flash.Flash();
        SoundPlayer.Instance.Play(hitSound, point);
        Vector3 away = transform.position - point;
        away.y = 0f;
        agent.Move(away.normalized * knockback * 0.1f); // небольшой отброс
    }

    private void OnDied()
    {
        animator.SetBool(DeadId, true);
        SoundPlayer.Instance.Play(deathSound, transform.position);
        if (deathVfx != null)
            Destroy(Instantiate(deathVfx, transform.position,
                                Quaternion.identity), 3f);
        brain.enabled = false;
        agent.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        foreach (var drop in dropOnDeath)
            Instantiate(drop, transform.position + Vector3.up,
                        Quaternion.identity);
        // pooled enemies (Chrono Rift) go back to their pool instead
        if (TryGetComponent(out PooledEnemy pooled)) StartCoroutine(ReleaseLater(pooled));
        else Destroy(gameObject, 4f);
    }

    private System.Collections.IEnumerator ReleaseLater(PooledEnemy pooled)
    {
        yield return new WaitForSeconds(4f);
        pooled.Release();
    }

    // Back from the pool: undo what dying switched off
    public void OnSpawn()
    {
        brain.enabled = true;
        agent.enabled = true;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = true;
        animator.Rebind();
        animator.SetBool(DeadId, false);
        animator.Update(0f);
    }
}
