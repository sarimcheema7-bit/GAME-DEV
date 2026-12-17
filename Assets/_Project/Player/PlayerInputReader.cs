using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    public Vector2 Move { get; private set; }
    public bool Sprint { get; private set; }

    public event Action JumpPressed;
    public event Action AttackPressed;
    public event Action DodgePressed;
    public event Action InteractPressed;
    public event Action<int> StancePressed;   // 0 fire, 1 ice, 2 lightning
    public event Action RewindPressed;

    private InputAction move, sprint, jump, attack, dodge, interact, rewind;
    private InputAction[] stances;

    void Awake()
    {
        var a = InputSystem.actions;
        move = a.FindAction("Player/Move");
        sprint = a.FindAction("Player/Sprint");
        jump = a.FindAction("Player/Jump");
        attack = a.FindAction("Player/Attack");
        dodge = a.FindAction("Player/Dodge");
        interact = a.FindAction("Player/Interact");
        rewind = a.FindAction("Player/Rewind");
        stances = new[] { a.FindAction("Player/StanceFire"),
                          a.FindAction("Player/StanceIce"),
                          a.FindAction("Player/StanceLightning") };
    }

    void Update()
    {
        Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        Sprint = sprint.IsPressed();
        if (jump.WasPressedThisFrame()) JumpPressed?.Invoke();
        if (attack.WasPressedThisFrame()) AttackPressed?.Invoke();
        if (dodge.WasPressedThisFrame()) DodgePressed?.Invoke();
        if (interact.WasPressedThisFrame()) InteractPressed?.Invoke();
        if (rewind.WasPressedThisFrame()) RewindPressed?.Invoke();
        for (int i = 0; i < stances.Length; i++)
            if (stances[i].WasPressedThisFrame()) StancePressed?.Invoke(i);
    }
}
