using UnityEngine;

// Hollow King FSM states (transitions in BossController)
public abstract class BossState : IState
{
    protected readonly BossController boss;
    protected BossState(BossController boss) => this.boss = boss;

    public abstract string Name { get; }
    public abstract Color GizmoColor { get; }
    public virtual void Enter() { }
    public virtual void Tick(float dt) { }
    public virtual void Exit() { }
}

// Phase1 / Phase2: close in and attack (phase 2 adds attacks and speed)
public class BossPhaseState : BossState
{
    private readonly int phase;
    public BossPhaseState(BossController b, int phase) : base(b) => this.phase = phase;
    public override string Name => "Phase" + phase;
    public override Color GizmoColor => phase == 1 ? new Color(0.6f, 0.3f, 1f) : new Color(1f, 0.2f, 0.4f);
    public override void Tick(float dt) => boss.FightTick(dt);
}

// Phase change: roar, invulnerable, then phase 2
public class BossTransitionState : BossState
{
    private float timer;
    public BossTransitionState(BossController b) : base(b) { }
    public override string Name => "Transition";
    public override Color GizmoColor => Color.white;
    public bool Done => timer <= 0f;

    public override void Enter()
    {
        timer = boss.TransitionTime;
        boss.BeginTransition();
    }

    public override void Tick(float dt) => timer -= dt;
    public override void Exit() => boss.EndTransition();
}

// The opening after an attack: takes ×1.5 damage until the window closes
public class BossVulnerableState : BossState
{
    private float timer;
    public BossVulnerableState(BossController b) : base(b) { }
    public override string Name => "Vulnerable";
    public override Color GizmoColor => Color.yellow;
    public bool Done => timer <= 0f;

    public override void Enter()
    {
        timer = boss.VulnerableTime;
        boss.BeginVulnerable();
    }

    public override void Tick(float dt)
    {
        timer -= dt;
        boss.BusyTimer -= dt;   // the recovery is part of the attack's busy time
    }

    public override void Exit() => boss.EndVulnerable();
}
