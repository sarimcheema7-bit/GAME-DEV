# CHRONOBLADE: Neon Ruins — Game Design Document

*CSC495 Game Development lab project · Unity 6.6 (URP) · Windows · v1.0*

## 1. Concept

A third-person neon action game. Kael, the last Chrono Knight, fights through a frozen ruined
city with an elemental energy blade and the power to bend time: dash through attacks, trigger
bullet-time with a perfect dodge, rewind three seconds, and finish enemies in slow motion.
Two modes: a short **Story** (prologue, three chapters, boss, epilogue) and the **Chrono Rift**,
a six-wave roguelite arena unlocked by finishing the story.

**Pillars:** readable neon combat · time as a weapon · a short story told through play.

## 2. Story

Centuries ago, the city of **Aetheria** kept time stable with the **Chrono Core**. The tyrant
**Hollow King** shattered it to make himself immortal. The blast froze Aetheria in a broken
moment; its fallen soldiers rose as neon-burning skeletons, and the Core split into three
**Elemental Shards**: Ember, Frost and Storm. Kael wakes outside the ruins with a cracked blade.
**ECHO**, a holographic fragment of the Core, guides him to recover the Shards, rebuild the
blade and end the Hollow King before the moment collapses.

| Chapter | Area | Unlocks | Beat |
|---|---|---|---|
| Prologue — *Awakening* | Aetheria Outskirts (Terrain valley) → start room | Move, 3-hit combo, Dash | Kael wakes; ECHO appears; first skeletons |
| 1 — *Ember Halls* | West wing, orange | Fire stance | ECHO explains the Shards |
| 2 — *Frost Vault* | East wing, cyan, jump pads | Ice stance, Perfect Dodge | Echo-vision of the Core shattering |
| 3 — *Storm Spire* | North-west wing, yellow | Lightning stance, Rewind | ECHO admits it will fade |
| Finale — *The Hollow Throne* | Boss arena, ProBuilder throne | — | Two-phase Hollow King, slow-motion final blow |
| Epilogue | Same arena, dawn | Chrono Rift mode | Time flows again; ECHO says goodbye |

Five lore data-logs are hidden across the ruins (+500 points each).

## 3. Characters

| Character | Role | Abilities | Stats (Normal) |
|---|---|---|---|
| **Kael** | Player, last Chrono Knight | 3-hit combo (10 / 12 / 22 dmg), dash (5 m, 2 charges, 0.6 s recharge, 0.2 s i-frames), perfect dodge → bullet-time (25% speed, 2.5 s), rewind 3 s (50 meter, 10 s cooldown), Fire / Ice / Lightning stances, potions | 100 HP, walk 5.5 m/s, sprint 8.5 m/s |
| **ECHO** | Companion, holographic AI (Hologram Shader Graph) | Follows at shoulder height, points to objectives, speaks hints the first time a mechanic appears | — |
| **The Hollow King** | Final boss (Guardian rig) | Phase 1 armoured (×0.4 damage taken outside the vulnerable window, ×1.5 inside); roars into Phase 2 at 50% HP (+25% speed, elemental phases) | 320 HP, weak to Lightning |
| **Skeleton** | Basic enemy | FSM: Patrol → Investigate → Chase → Attack → Stagger → Frozen → Dead; vision cone 110° / 12 m + hearing 6 m | 45 HP, 15 dmg, chase 3.2 m/s |
| **Ember Skeleton** | Fire variant | As Skeleton | Weak to Ice, resists Fire |
| **Frost Skeleton** | Ice variant | As Skeleton | Weak to Fire, resists Ice |
| **Volt Skeleton** | Lightning variant | As Skeleton | Weak to Ice, resists Lightning |

Weak hits deal ×1.5 damage, resisted hits ×0.5. Fire burns (4 dps for 3 s); Ice slows 40%
and freezes after 3 hits within 3 s (1.2 s); Lightning chains to 2 more enemies for 50%.

## 4. Gameplay

**Layout.** The Ruins: a south start room opening onto the Terrain valley, a central hub with
a sanctuary, three wings (one per Shard, gated by the old key, a lever and the shards), and the
boss arena in the north. Sanctuaries are checkpoints.

**Start conditions.** *New Story* (choose Easy / Normal / Hard) → intro cutscene in the valley.
*Continue* loads the last save. *Chrono Rift* (after the story) starts wave 1 with the chosen difficulty.

**End conditions.** Story — **win:** defeat the Hollow King → ending cutscene, results, credits;
**lose:** death respawns at the last sanctuary (no game over). Rift — **win:** clear wave 6 (the
Hollow King); **lose:** death ends the run → run summary (waves, time, score; best run saved).

**Point system.** Kill +100 · combo hit +10 × combo step · perfect dodge +250 · weak-element hit
+50 · lore log +500. The score is on the HUD (top right). Each chapter ends with a results screen
and a rank against its par (1500 / 1800 / 2200 / 3500): **S** ≥ par, **A** ≥ 75%, **B** ≥ 50%, **C** below.

**HUD.** Top-left: health bar, Chrono Meter, objective tracker. Top-right: score. Bottom-left:
potions and key items. Bottom-centre: element stances (locked ones greyed). Boss bar with a
phase-2 notch. Damage numbers, toasts, chapter title cards, tutorial tips.

## 5. Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move / Run | WASD / Shift | Left stick / L3 |
| Jump | Space | A |
| Attack (3-hit combo) | Left Mouse | X |
| Dash (perfect dodge = bullet-time) | Ctrl | B |
| Stances Fire / Ice / Lightning | 1 / 2 / 3 | D-pad ← ↑ → |
| Rewind | R | RB |
| Interact / Potion | E / Q | Y |
| Pause | Esc | Start |

## 6. Chrono Rift

A 40 × 40 m ProBuilder neon arena with six spawn portals. Six waves (the last is the Hollow
King); between waves the player picks one of three upgrade cards from 14 (e.g. Sharpened Edge
+15% damage, Third Charge, Wildfire, Deep Freeze, Storm Chain, Siphon, Echo Strike). Enemy health
grows per wave (+5 / 8 / 12% by difficulty). Best waves and time are saved.

## 7. Engine and tools

| Tool | Used for |
|---|---|
| **Unity 6.6, URP** (Forward+) | Rendering, Global + chrono Volumes, Full Screen Pass (VHS rewind) |
| **Shader Graph** | Hologram (ECHO), Dissolve (skeleton death), Elemental Blade, VHS Rewind |
| **Input System** | Keyboard/mouse + gamepad actions, rebind-free action map |
| **Cinemachine** | Gameplay camera, one CinemachineCamera per cutscene shot, Impulse shakes |
| **Timeline** | Four cutscenes with signals for dialogue and actions |
| **AI Navigation** | NavMeshSurface bakes for Ruins and the Rift |
| **ProBuilder** | Altar daises, throne platform, valley gate arch and lamps, Rift pillars and dais |
| **Terrain** | Aetheria Outskirts prologue: sculpted heights, 3 painted layers, trees, grass |
| **Particle System** | Pooled VFX: burn, ice shards, sparks, rewind trail, portal spawn, roar shockwave |
| **UI Toolkit** | Main menu, pause, settings, upgrade cards, results, credits, feedback form |
| **Visual Scripting** | Lore log read flow; Frost Vault jump pads |
| **Animator** | Blend tree locomotion, UpperBody Avatar Mask layer, Combat sub-state machine, animation events |
| **AudioMixer** | Master / Music / SFX / UI groups; Normal, BulletTime, Paused snapshots |
| **Lighting** | Baked shadowmask lightmaps, light probes, box-projected reflection probes, emissive GI |
| **Test Framework** | Edit-mode tests (scoring, ranks, elements, rewind buffer, …) |

**Asset import.** KayKit Dungeon/Characters and Kenney Nature (CC0) FBX: scale 1 (file scale),
Generic rigs (characters share the KayKit rig, no avatar), animation compression Keyframe
Reduction, mesh compression off, materials from the FBX description; **lightmap UVs generated**
for every static model used in a baked scene. Generated textures (terrain layers, grass blade) are
PNGs written by the setup scripts (repeat wrap, mipmaps; the blade uses alpha transparency).

**Future work — AR.** An `ARMuseum` scene with AR Foundation (place the Hollow King and Kael on
a real table) was scoped as optional; the Android build module is not installed, so it is left
as future work.
