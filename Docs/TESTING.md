# Testing and feedback — CHRONOBLADE

## Automated tests (Unity Test Framework)
Run them from *Window → General → Test Runner*. **26 edit-mode tests pass** (2026-12-20). There are also 2 play-mode tests from the base game.

| Suite | What it checks |
|---|---|
| `ChronoLogicTests` | Chrono Meter clamps and spends; rewind ring buffer (60 samples for 3 s at 20 Hz, overwrites the oldest, interpolates, clears) |
| `DashChargesTests` | Charges start full, recharge one at a time, never exceed the max; raising the max grants a charge |
| `ElementLogicTests` | Weak / resist / neutral affinity, damage multipliers, burn total and refresh, freeze needs 3 hits inside the window |
| `InventoryTests` | Add/remove limits and change events (base game) |
| `RiftLogicTests` | Upgrade draw: 3 distinct cards, skips taken non-stackable cards, weights by rarity; +8% health per wave; best-run comparison |
| `ScoreRulesTests` | Combo-hit points scale with the combo position; rank thresholds against par |
| `HealthPlayModeTests` (play mode) | `Died` is raised at 0 HP; physics sanity |

## Playtest checklist
"Verified" says when the check was last done: in an earlier phase (full play-throughs) or on 2026-12-20, after the
Phase 5.5 changes.

| # | Check | Verified |
|---|---|---|
| 1 | Main menu: New Story with a difficulty choice, Continue, Chrono Rift locked until the story is done, Settings, Quit, version shown | Phase 5.5 part 1 |
| 2 | Full story Prologue → Epilogue: dialogue, ECHO, 4 cutscenes, title cards, objectives, stance unlocks, Continue from a save | Phase 3.5 full play-through; 2026-12-23 scripted run on v1.0 (below) |
| 3 | Prologue valley (Terrain): Kael starts outside, can't leave the valley, walks in through the gate arch | 2026-12-20 |
| 4 | Combo, dash charges, perfect dodge → bullet-time, Chrono Meter | Phase 3 |
| 5 | Elements: burn embers, freeze + ice-shard burst, lightning sparks, weak/resist numbers | 2026-12-20 (VFX) |
| 6 | Rewind: VHS full-screen pass, rewind trail, Kael returns 3 s back | 2026-12-20 |
| 7 | Data-log (Visual Scripting): popup, +500 points, "Data-log n/5" toast, autosave | 2026-12-20 (score 200 → 700) |
| 8 | Frost Vault jump pads (Visual Scripting) launch Kael and toss debris | 2026-12-20 |
| 9 | Destructible crates, skeleton bone collapse, then the Dissolve Shader Graph | Phase 5.5 part 1 / part 2a |
| 10 | Hollow King: armour/vulnerable windows, roar shockwave into phase 2, slow-motion final blow, credits | Phase 3.5; roar VFX 2026-12-20 |
| 11 | Death → sanctuary respawn | Phase 3.5 |
| 12 | Chrono Rift: 6 waves from portals, upgrade cards, boss wave, run summary, best run saved | Phase 4 full run |
| 13 | Pause and Settings (UI Toolkit); volume sliders drive the AudioMixer; bullet-time and pause snapshots | Phase 5 |
| 14 | Send Feedback form writes a JSON file | Phase 5.5 part 1 |
| 15 | Baked lighting: no black or blotchy lightmaps; dynamic characters lit by probes | 2026-12-20 |
| 16 | NavMesh after the ProBuilder pieces: all 9 agents on the mesh, a path up onto the throne | 2026-12-20 |
| 17 | 0 Console errors and warnings during the checks above | 2026-12-20 |
| 18 | Windows build starts and plays | see `PERFORMANCE.md` (build run) |
| 18b | Android APK builds (IL2CPP ARM64) with 0 errors | 2026-12-24: Succeeded in 2016 s, 58 MB; `aapt` shows arm64-v8a, API 26-36 |
| 19 | Touch controls (forced on in the editor): joystick drives Move, all 7 combat buttons fire their actions, the pause button opens the menu and the overlay hides behind it, no WASD hint row | 2026-12-24 (simulated touches in the editor; the APK builds, but no phone test yet) |

### Scripted story run (2026-12-23, v1.0)
New Story → main menu in Play mode, driven through the MCP bridge. Kael is moved into each chapter trigger,
guards take real `Health` damage, and Shards, gates and the lever are used through their `Interact`.
Cutscenes are skipped and dialogue advanced through their public APIs.
Passed: intro in the Prologue valley; Ember Halls → old key opens the east gate; Frost Vault → Perfect Dodge
unlocks, the thawed lever opens the north-west gate; Storm Spire → Rewind unlocks, the Sanctum opens; data-log
counted; chapter results after every Shard; save written; Hollow King phase 2 ("Use fire!") and slow-motion final
blow; Epilogue, Chrono Rift unlocked, credits, main menu with CHRONO RIFT enabled. **0 Console errors or warnings.**
This run skips the real fighting and walking. Those were play-tested by hand in the earlier phases.

## Bugs found and fixed
| Bug | Fix |
|---|---|
| `EditorSceneManager.OpenScene` unloaded ScriptableObjects created just before it, saving their references as missing | Setup scripts load or create assets *after* opening the scene |
| The old uGUI rewind scanlines drew on top of the new full-screen VHS pass | The scanline image is disabled; the Shader Graph pass drives the effect |
| Portal-spawn particles spammed "Particle Velocity curves must all be in the same mode" | All velocity axes use two-constant curves |
| Re-saving the jump pad prefab after `PlaceProps` had placed it reset both pads to the origin | The Script Machine is attached while the prefab is built |
| Debris never reached the jump pads (collision matrix) | Debris ↔ Trigger enabled |
| ProBuilder pieces showed the KayKit texture atlas smeared across them | Plain `PB_Stone` material on ProBuilder meshes |
| Terrain trees warned "must use the Nature/Soft Occlusion shader" | Each tree model is wrapped in a one-level LODGroup prefab |
| Distance Shadowmask re-rendered the baked static shadows every frame (~1000 extra draw calls) | Quality set to Shadowmask |

## Feedback
The main menu has a **Send Feedback** button (UI Toolkit form). Each entry is saved as
`feedback/feedback_<date>_<time>.json` under `Application.persistentDataPath`
(`%USERPROFILE%\AppData\LocalLow\<company>\ChronoBlade\`), with the game version.
