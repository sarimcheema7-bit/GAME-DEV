# ChronoBlade — Architecture notes (base game "Ruins")

Unity 6.6 (6000.6.7f1), URP 17.6, Input System 1.20, Cinemachine 3 (6.6), Timeline, AI Navigation 2.0.
About 2,300 lines of C#. No namespaces: every class is global. The original comments are in Russian.

## Assemblies
| asmdef | Folder | References |
|---|---|---|
| `Ruins.Core` | `_Project/Core` | none. Interfaces `IDamageable`, `IInteractable`, `ISaveable`; `StateMachine`/`IState`/`FuncState`; `SaveableId`; `Toast` (static event bus for messages) |
| `Ruins.Gameplay` | `_Project/` (root; everything not in another asmdef) | Core, InputSystem, Cinemachine |
| `Ruins.UI` | `_Project/UI` | Core, Gameplay, InputSystem, TMP, uGUI |
| `Ruins.Editor` | `_Project/Editor` | Core. `BuildScript` (menu *Ruins/Сборка/…*), `SaveIdValidator` |
| `Ruins.Tests.EditMode` / `PlayMode` | `_Project/Tests/…` | Core, Gameplay |

**New ChronoBlade code** lives in `_Project/Scripts/ChronoBlade/<Feature>/`. With no asmdef of its own it compiles into
`Ruins.Gameplay`, so existing gameplay code (enemy AI, boss) can call it directly (`ChronoTime`, elements…).
Gameplay therefore also references TMP, uGUI and URP for the new HUD and VFX code.

## Scene `Scenes/Ruins.unity`
- `Level` (NavMeshSurface) → Floors, Walls, Decor, Nature, Ground, Gates.
- `--- Systems ---` → SaveSystem, SoundPlayer (pooled AudioSources), AttackTokens, CombatMusic, GameStart, HitStop.
- `--- Gameplay ---` → StartPoint, **Player** (prefab), Shrines (sanctuaries), Items, Altars (3), Lever, Sanctum (gate opened by the altar objective), Enemies (6 Skeleton prefab instances + waypoint routes, **Guardian** = boss), BossArena trigger.
- `FreeLook Camera` (CinemachineCamera + OrbitalFollow + Deoccluder + **ImpulseListener**), `Main Camera` (Brain), `Global Volume` (profile `Data/PostFX_Ruins`).
- `--- UI ---` (PauseMenu) → HUD canvas (DamageVignette, PlayerHealth, Objective, Potion/Key slots, InteractionPrompt, Toast, BossBar, Controls, PausePanel) + EventSystem.
- Layers: 6 Player, 7 Enemy, 8 Hitbox, 9 Interactable, 10 Ground.

## Player (`Prefabs/Player.prefab`)
- `PlayerInputReader`: reads `InputSystem.actions` ("Player/Move", "Attack", "Dodge"…) and raises C# events.
- `PlayerMotor` (CharacterController): walk/sprint, jump, **dodge roll** (`dodgeSpeed`/`dodgeDuration`, i-frames by setting `Health.Invulnerable`, cooldown). Exposes `CanMove`, `IsDodging`, `Nudge`, `Teleport`, events `Jumped`/`Dodged`.
- `PlayerCombat`: 3-hit combo, driven by **animation events** (`AttackStart`, `AttackEnd`, `ComboWindow`, `AttackFinished(i)`); hitbox is an OverlapSphere on `hitPoint`; `TrailRenderer trail` emits during the hit window; event `HitLanded(IDamageable, point)`; `IsFinisher` = third hit.
- `CombatFeedback`: on `HitLanded` → VFX + SFX + `HitStop.Instance.Freeze` + `CinemachineImpulseSource.GenerateImpulse` (the camera shake). Same for damage taken.
- `PlayerAnimation` (parameters Speed, Grounded, Jump, Dodge, Hit, Dead), `PlayerRespawn` (sanctuary respawn), `PlayerConsumables` (potion on "UseItem"), `PlayerInventory`, `PlayerSave` (ISaveable), `Interactor` (E).
- `Knight.controller`: Locomotion blend tree, Jump/Fall/Land, Dodge, Attack1-3, Hit, Death; **UpperBody layer** (`UpperBody.mask`) with Drink.

## Combat and damage pipeline
`Health : IDamageable` is the only health implementation: `TakeDamage(amount, point)` → × `DamageScale` → events
`Damaged(amount, point)`, `Changed(cur, max)`, `Died`. It has `Invulnerable` and a short hit-invulnerability window.
Attackers (`PlayerCombat`, `EnemyAttack`) call `IDamageable.TakeDamage`. **Hook point for elements:** compute a
multiplier before `TakeDamage`, and apply status effects from `HitLanded`.
`HitStop` changes `Time.timeScale` briefly (real-time coroutine). `HitFlash` uses an emission MaterialPropertyBlock.

## Enemies
- `EnemyBrain`: FSM built from `FuncState` (patrol → chase → attack → search → returnHome), `Vision` (cone + raycast),
  **AttackTokens** (at most 2 attackers at once), NavMeshAgent, drives `CombatMusic.Engaged`.
- `EnemyAttack`: hitbox enabled by animation events `AttackStart`/`AttackEnd` (0.6 s safety timeout).
- `EnemyHitReaction`: Hit trigger, flash, knockback, death (disable brain/agent/colliders, drops, Destroy after 4 s).
- `AgentAnimator`: agent speed → Animator "Speed".
- **Boss** `BossController` (Guardian): attack list (Slam/Sweep/Lunge), armoured (`DamageScale` 0.4) except in a
  **vulnerability window** after `AttackEnd` (×1.5); phase 2 at 50% HP (Roar, `animator.speed` 1.25). Events
  `PhaseChanged`, `VulnerabilityChanged`. `BossVulnerabilityView` pulses the colour; `BossArena` starts/resets the fight.

## Interaction, quests and saving
- `IInteractable`: Altar, Lever (UnityEvent), LockedDoor (key item), Pickup, Shrine (heal, set respawn, **save**).
- `Objective` ScriptableObject (altars 0/3) → `SanctumGate` opens the gate.
- `SaveSystem`: JSON in `persistentDataPath/save{slot}.json`, atomic write, `version` = 3 with `SaveMigrations.Upgrade`.
  Every `SaveableId` + `ISaveable` component pair stores a string. `GameStart` loads on scene start.

## Audio
`SoundData` ScriptableObject (clips, volume, pitch range, mixer group) played by `SoundPlayer.Instance.Play`.
`CombatMusic` cross-fades explore and combat stems by `Engaged.Count`. No AudioMixer asset yet.

## Rules for extending
- Subscribe to the existing events (`Health.*`, `PlayerCombat.HitLanded`, `PlayerMotor.Dodged`, `BossController.*`, `Toast`).
- New input actions go into `Assets/InputSystem_Actions.inputactions` (Player map) and are read like `PlayerInputReader` does.
- Data goes in ScriptableObjects under `_Project/Data/ChronoBlade/`; new prefabs under `_Project/Prefabs/ChronoBlade/`.
- Scene and prefab wiring is done by editor setup scripts (`Scripts/ChronoBlade/Editor/`), so it can be re-run.
