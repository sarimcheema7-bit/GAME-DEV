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

---

# ChronoBlade additions (Phases 1–5.5)

All new runtime code is in `_Project/Scripts/ChronoBlade/<Feature>/` and compiles into `Ruins.Gameplay`, which now
also references Visual Scripting Core/Flow. Editor tooling is in `Scripts/ChronoBlade/Editor` (the
`ChronoBlade.Editor` asmdef) and in `_Project/Editor/ShaderGraphGen` (the Shader Graph generator).

## Systems by folder
| Folder | Main types | Notes |
|---|---|---|
| `Dash` | `DashCharges` | 2 charges, recharged one at a time (unit-tested); replaces the roll in `PlayerMotor` |
| `Elements` | `ElementDefinition` (SO), `PlayerElements`, `StatusEffects`, `ElementalAffinity`, `LightningBolt` | Fire burn / Ice freeze build-up / Lightning chain; weak ×1.5, resist ×0.5 |
| `Time` | `ChronoTime`, `EnemyClock`, `ChronoDirector`, `PerfectDodge`, `PlayerRewind`, `RewindBuffer` | Bullet-time slows enemy clocks instead of `Time.timeScale`; rewind replays a 3 s ring buffer |
| `Story` | `StoryDirector`, `ChapterDefinition`, `DialogueRunner`/`DialogueSequence`, `CutscenePlayer` (Timeline), `ShardPickup`, `LoreLog`, `EchoCompanion` | Chapters, unlocks, saved story state |
| `Score` | `ScoreRules` (pure), `ScoreKeeper`, `ChapterResultsView` | Point system + S/A/B/C ranks against the chapter par |
| `Events` | `GameEvent` (SO channel), `GameEventListener`, `RaiseOnDeath` | Channels: EnemyKilled, ShardCollected, LogCollected, ChapterCompleted, WaveCleared |
| `Rift` | `RiftDirector`, `WaveDefinition`, `UpgradeDeck`/`UpgradeDefinition`, `RiftUpgrades`, `EnemyPool`, `RiftPortal` | 6 waves, pooled enemies (no Instantiate per spawn), 14 upgrade cards |
| `Physics` | `DestructibleProp`, `BoneCollapse`, `JumpPad`, `ShrinkAway` | Debris has its own layer; the jump pad logic is a Script Graph |
| `Settings` | `DifficultyProfile` (SO), `GameSettings`, `SettingsPanel`, `PerfMonitor` | Easy/Normal/Hard; `-perflog` FPS logging in builds |
| `Menu`, `UI` | `MainMenuController`, `FeedbackForm`, UI Toolkit views, `RewindOverlay` | UXML/USS neon theme; feedback saved as JSON |
| `Touch` | `TouchControls`, `TouchJoystick`, `TouchButton`, `TouchLookArea` | On-screen controls for phones (Phase 6): a virtual gamepad, so every action reuses its gamepad binding |
| `Juice`, `Look`, `VFX` | `JuiceHooks`, `ScreenFlash`, `Rumble`, `VfxPool`, `RewindTrailFx` | Pooled one-shot particles |

The enemy AI is now explicit. `EnemySensor` (110° / 12 m vision with line of sight, plus 6 m hearing of `PlayerNoise`)
feeds the `EnemyBrain` FSM: Patrol → Investigate → Chase → Attack → Stagger → Frozen → Dead (debug gizmos show
the state). The boss runs Phase1 → Transition → Phase2 → Vulnerable.

## Physics layers
6 Player, 7 Enemy, 8 Weapon, 9 Interactable, 10 Environment, 11 Debris, 12 Trigger. Debris collides with the world,
itself and trigger volumes (so the jump pads toss it). Triggers see Player, Enemy and Debris. Weapon colliders
never push anything.

## Visual Scripting
`VisualScripting/VS_LoreLogRead` (custom event "Read" → show the log → `StoryDirector.CollectLog` → hide the tablet) and
`VS_JumpPad` (On Trigger Enter → `PlayerMotor.Launch`, or `Rigidbody.AddForce` for other bodies; speeds are Object
variables). Both are generated by `VisualScriptingGraphs` and run through Script Machines on the prefabs.

## Rendering
URP Forward+, the Global Volume plus chrono/rewind Volumes, and a Full Screen Pass Renderer Feature (`SG_VhsRewind`,
driven by the global `_VhsIntensity`). The Shader Graphs are in `Art/ChronoBlade/Shaders/Graphs`. Lighting is baked
(shadowmask) with light and reflection probes; occlusion culling is baked and props have LOD Groups (`LightingSetup`).

## Scene generation (re-runnable, in this order)
`ChronoBlade/Setup/...`: Neon → Element → Time → Story → Polish → **Phase 5.5 - Course Coverage** (Ruins) →
**Phase 6 - Touch Controls** (builds `Resources/TouchControls.prefab` only; no scene changes) →
**Phase 4 - Chrono Rift** (copies Ruins to `ChronoRift.unity`, builds the arena and the menu backdrop) →
**Phase 5.5 - Bake Lighting + Occlusion** (bakes Ruins, then the Rift). Re-run the bake after any setup re-run,
and never hand-edit `ChronoRift.unity`.

## Touch controls (Phase 6)
`TouchControls` spawns `Resources/TouchControls` in any scene with a `PlayerInputReader` when
`Application.isMobilePlatform` is true, or on desktop when the PlayerPrefs key `ChronoTouchControls` is 1 (editor
testing). The joystick, buttons and look area are `OnScreenControl`s that drive a virtual gamepad and mouse, so the
Player action map is unchanged; while the controls are up, the `<Touchscreen>` tap-to-attack and `<Pointer>/delta`
look bindings are overridden off. The gameplay buttons hide during cutscenes, dialogue pauses, the pause menu and the
credits (`PauseScreen.IsOpen`, `CreditsRoll.Rolling`); the pause button turns into SKIP during cutscenes. Tutorial tips
name the on-screen buttons instead of keys.

Android build: **ChronoBlade/Build/Android APK** writes `Build/Android/ChronoBlade.apk` (`com.saarim.chronoblade`,
IL2CPP ARM64, landscape only, min API 26 / target 36). On the dev laptop, the SDK, NDK r27c, CMake 3.22.1 and
OpenJDK 17 live in `F:\AndroidTools`, set under Preferences > External Tools. The first build took 34 min (58 MB APK).
