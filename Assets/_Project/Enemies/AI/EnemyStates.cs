using UnityEngine;

// Skeleton FSM states (see EnemyBrain for the transitions):
// Patrol → Investigate → Chase → Attack, plus Stagger, Frozen and Dead.
public abstract class EnemyState : IState
{
    protected readonly EnemyBrain brain;
    protected EnemyState(EnemyBrain brain) => this.brain = brain;

    public abstract string Name { get; }
    public abstract Color GizmoColor { get; }
    public virtual void Enter() { }
    public virtual void Tick(float dt) { }
    public virtual void Exit() { }
}

// Walk the waypoint route (or go back home)
public class PatrolState : EnemyState
{
    public PatrolState(EnemyBrain b) : base(b) { }
    public override string Name => "Patrol";
    public override Color GizmoColor => Color.green;

    public override void Enter()
    {
        brain.Disengage();
        brain.SetSpeed(brain.PatrolSpeed);
        brain.GoToWaypoint();
    }

    public override void Tick(float dt)
    {
        if (brain.Arrived()) brain.NextWaypoint();
    }
}

// Walk to a heard noise or the last place Kael was seen, then look around
public class InvestigateState : EnemyState
{
    private float timer;
    public InvestigateState(EnemyBrain b) : base(b) { }
    public override string Name => "Investigate";
    public override Color GizmoColor => new(1f, 0.85f, 0f);
    public bool Done => timer <= 0f;

    public override void Enter()
    {
        brain.Disengage();
        brain.SetSpeed(brain.PatrolSpeed * 1.4f);
        brain.MoveTo(brain.PointOfInterest);
        timer = brain.SearchDuration;
    }

    public override void Tick(float dt)
    {
        if (brain.HeardNoise())   // something new: go there instead
        {
            brain.MoveTo(brain.PointOfInterest);
            timer = brain.SearchDuration;
        }
        if (!brain.Arrived()) return;
        timer -= dt;
        brain.transform.Rotate(0f, 60f * dt, 0f);   // look around
    }
}

// Run at Kael; hold back at a distance while others have the attack tokens
public class ChaseState : EnemyState
{
    public ChaseState(EnemyBrain b) : base(b) { }
    public override string Name => "Chase";
    public override Color GizmoColor => new(1f, 0.5f, 0f);

    public override void Enter()
    {
        brain.Engage();
        brain.SetSpeed(brain.ChaseSpeed);
    }

    public override void Tick(float dt)
    {
        bool waiting = brain.InRange(brain.HoldDistance) && !brain.TryTakeToken();
        if (waiting) { brain.Stop(); brain.FacePlayer(dt); }
        else brain.MoveTo(brain.LastSeen);
    }
}

// Swing on a cooldown (damage comes from animation events)
public class AttackState : EnemyState
{
    private float timer;
    public AttackState(EnemyBrain b) : base(b) { }
    public override string Name => "Attack";
    public override Color GizmoColor => Color.red;

    public override void Enter()
    {
        brain.Stop();
        timer = 0.3f;
    }

    public override void Tick(float dt)
    {
        brain.FacePlayer(dt);
        timer -= dt;
        if (timer > 0f) return;
        timer = brain.AttackCooldown;
        brain.TriggerAttack();
    }

    public override void Exit() => brain.ReleaseToken();
}

// Knocked back by a hit: stop for a moment
public class StaggerState : EnemyState
{
    public StaggerState(EnemyBrain b) : base(b) { }
    public override string Name => "Stagger";
    public override Color GizmoColor => Color.magenta;
    public override void Enter() => brain.Stop();
}

// Frozen solid by Ice: hold still until the ice breaks
public class FrozenState : EnemyState
{
    public FrozenState(EnemyBrain b) : base(b) { }
    public override string Name => "Frozen";
    public override Color GizmoColor => Color.cyan;
    public override void Enter() => brain.Stop();
}

public class DeadState : EnemyState
{
    public DeadState(EnemyBrain b) : base(b) { }
    public override string Name => "Dead";
    public override Color GizmoColor => Color.gray;

    public override void Enter()
    {
        brain.ReleaseToken();
        brain.Disengage();
    }
}
