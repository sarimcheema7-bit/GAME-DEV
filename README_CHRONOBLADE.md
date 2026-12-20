# CHRONOBLADE: Neon Ruins

A neon action game built on top of the **Ruins** sample (Unity 6.6, URP). Kael, the last
Chrono Knight, and ECHO, a holographic fragment of the shattered Chrono Core, recover three
Elemental Shards and end the Hollow King. After the story, the **Chrono Rift** roguelite
arena opens.

- **Play:** `Build/Windows/ChronoBlade.exe`
- **Open in Unity:** Unity 6.6 (6000.6.7f1). Start from `Assets/_Project/Scenes/MainMenu.unity`.

## Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move / Run | WASD / Shift | Left stick / L3 |
| Camera | Mouse | Right stick |
| Jump | Space | A |
| Attack (3-hit combo) | Left mouse | X |
| **Dash** (dash just before a hit = perfect dodge + bullet-time) | Ctrl | B |
| **Stances** Fire / Ice / Lightning | 1 / 2 / 3 | D-pad left / up / right |
| **Rewind** 3 s (costs half the Chrono Meter) | R | RB |
| Interact / Potion | E / Q | Y |
| Pause / Skip cutscene | Esc | Start |

The same list is in the game under **How to Play**.

## The four signature systems

1. **Neon Dash.** The roll became a dash with two charges and full invulnerability, an
   afterimage trail and a forward lean. The whole level is reskinned in neon: emissive strips,
   rim-lit characters, an energy blade and post-processing.
2. **Elemental Blade.** Three stances (Fire burns, Ice slows and freezes after three hits,
   Lightning chains to nearby enemies). Each enemy type has a weakness (×1.5) and a resistance
   (×0.5), shown with damage numbers and popups. The Hollow King changes weakness at 50% health.
3. **Time-Bend.** A perfect dodge triggers bullet-time (enemies slow down, Kael doesn't). The
   Chrono Meter fills from fighting and pays for **Rewind**, which plays Kael back 3 seconds
   and restores his earlier health. Slow-motion finishers play on the last enemy of a fight,
   on a third combo hit against an enemy at 15% health or less, and on the boss's phase change
   and final blow.
4. **Story and the Chrono Rift.** The story runs Prologue → Ember Halls → Frost Vault →
   Storm Spire → the Hollow Throne → Epilogue. It has 49 dialogue lines, the ECHO companion,
   4 Timeline + Cinemachine cutscenes, title cards, objectives, data-logs, and abilities that
   unlock with each Shard. After the ending, the **Chrono Rift** opens: 6 waves out of neon
   portals, 15 upgrade cards (Common / Rare / Epic), the Hollow King on wave 6, a run summary
   and a saved best run.

## What changed from the original Ruins

| Phase | Commit | Changes |
|---|---|---|
| 1 | Neon reskin + Dash | Neon materials, skybox and post-FX; energy blade; dash with charges, i-frames, afterimages and SFX; `Docs/ARCHITECTURE_NOTES.md` |
| 2 | Elemental Blade | `ElementDefinition` data, stances and HUD, weakness/resistance, burn/slow/freeze/chain statuses, Ember/Frost/Volt skeleton variants, damage numbers, elemental boss phases |
| 3 | Time-Bend | `ChronoDirector` (enemy time scale, bullet-time, finishers), perfect dodge, Chrono Meter, Rewind with a rewind post-FX, unit tests for the chrono logic |
| 3.5 | Story + Cinematics + Animation | `StoryDirector`, chapters, dialogue system, ECHO, 4 cutscenes, title cards, objectives, data-logs, save v4 with migration, UI Toolkit main menu, new animations (dash lean, stance flourish, rewind, freeze, boss roar) |
| 4 | Chrono Rift | Arena scene, waves, portals, upgrade cards, run summary, best run, How to Play |
| 5 | Polish + Build | AudioMixer (Master/Music/SFX/UI) with Normal / BulletTime / Paused snapshots; Settings (master, music, SFX, camera sensitivity, bloom, fullscreen; saved); UI Toolkit pause menu (Resume, Settings, Restart, Main Menu, Quit); tutorial tips; low-health heartbeat and vignette; perfect-dodge screen flash; boss bar phase marker; gamepad rumble; main menu camera orbiting the arena; Windows build |

### How the project is put together

- New code lives in `Assets/_Project/Scripts/ChronoBlade/<Feature>/`. Data (ScriptableObjects) is in
  `Assets/_Project/Data/ChronoBlade/`.
- Scene wiring is done by re-runnable editor commands under **ChronoBlade → Setup**.
  **Run All Phases** rebuilds everything in order. `ChronoRift.unity` is generated from a copy
  of `Ruins.unity`, so edit Ruins and re-run *Phase 4*.
- **Build:** **ChronoBlade → Build → Windows** writes `Build/Windows/ChronoBlade.exe`.
  **ChronoBlade → Build → Web** writes `Build/Web` once the Web build module is installed
  (it isn't on this machine).
- **Tests:** EditMode and PlayMode tests in `Assets/_Project/Tests` (Window → General → Test Runner).

## Credits

- Base game **"Ruins"** by **Maksim Boiko (LivelyPuer)**, from *unity6-book-projects*, **MIT licence**.
- Characters and dungeon art: **KayKit** by Kay Lousberg, **CC0**.
- Nature and platformer art: **Kenney**, **CC0**.
- Font: **Inter**, **SIL Open Font License**.
- ChronoBlade design and development: Muhammad Saarim, with Claude Code and MCP for Unity.
