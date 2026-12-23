# Performance — CHRONOBLADE

Test machine: Dell Latitude 5420 laptop, Intel Iris Xe (shared memory), Windows 10, Unity 6.6, URP Forward+,
quality level "PC". Measured on 2026-12-20.

## What was optimized
| Area | Technique |
|---|---|
| Graphics | **Baked lighting** (shadowmask): static shadows and bounce light come from lightmaps; **Shadowmask** quality mode so static geometry no longer renders into the realtime shadow map |
| Graphics | **Occlusion culling** baked (walls and floors are occluders) |
| Graphics | **LOD Groups** on trees, rocks and big props (culled below 2–3% of the screen) |
| Graphics | **Static batching** flags on level geometry; the SRP Batcher on URP Lit materials; GPU instancing enabled on the neon emissive materials |
| Graphics | Terrain: trees drawn to 90 m and grass to 45 m at 60% density (the fog ends at 75 m), instanced terrain drawing |
| Processing | **Object pooling**: `VfxPool` for every particle effect, `EnemyPool` for Rift spawns, pooled `SoundPlayer` sources |
| Processing | No `Find` in `Update` (only in `Start`, setup and save code); components are cached in `Awake`/`Start`; at most 2 enemies attack at once (AttackTokens) |
| Processing | Bullet-time slows the enemy clocks instead of changing `Time.timeScale` for the whole game |
| Memory | Pools fill on first use and are then reused, so combat does not create garbage per hit or per spawn (see GC below); textures are compressed, and the generated terrain textures are 256² |

## Profiler pass — before / after
Ruins, start room looking north (a view with the valley, the terrain trees and most of the level behind the walls).
Editor Play mode, `ProfilerRecorder` averages over ~100–130 frames.
"Before" = occlusion culling and LOD Groups off, Distance Shadowmask, terrain defaults (trees to 5 km, grass to 70 m at
100%). "After" = everything in the table above.

| Metric (per frame) | Before | After | Change |
|---|---|---|---|
| Draw calls | 4 831 | 1 666 | **−66%** |
| SetPass calls | 172 | ~150 | −13% |
| Triangles | 1.44 M | 0.41 M | **−72%** |
| Shadow casters | 2 491 | 297 | **−88%** |
| GC allocated per frame | 14.9 KB | 14.3 KB | ≈ same (mostly editor/UI) |

Step by step, from the same view:
| Change | Draw calls |
|---|---|
| Everything off | 4 831 |
| + occlusion culling + LOD Groups | 3 515 |
| + terrain distances | ~2 350 |
| + Shadowmask instead of Distance Shadowmask | ~1 670 |

The draw counts were cross-checked with `UnityStats` at single frames. Main-thread times in the editor (20–22 ms)
mostly measure editor overhead, so frame rate is measured in the Windows build instead (below).

## Windows build
v1.0 build (2026-12-23, 165.7 MB). Measured with:

```
Build\Windows\ChronoBlade.exe -perflog -perfscene Ruins -perfquit 60 -logFile perf.log
```

`PerfMonitor` writes average / worst FPS and frame time every 5 s to `perf.log`.
1280×720 windowed, quality "PC", D3D12 on Intel Iris Xe, 60 Hz display.

| 5 s window | Avg FPS | Avg frame | Worst frame |
|---|---|---|---|
| 0–5 s (scene load) | 0.4 | 2 812 ms | 3 919 ms |
| 5–10 s | 58.3 | 17.2 ms | 193 ms |
| 10–30 s | 57.6–60.4 | 16.5–17.4 ms | 21–128 ms |
| 30–60 s | **60.0** | **16.7 ms** | 17–20 ms |

After loading, the game holds **60 FPS**, with a few one-off hitches (≤ 193 ms) in the first 25 s while shaders
and pools warm up. No script caps the frame rate and vSync is 0, so the 16.7 ms frames come from the 60 Hz display
(windowed D3D12 presents at the refresh rate). The log has 0 errors or exceptions. Mono heap stays at 13–14 MB.

Build note: the first build after adding the terrain spends ~70 min compiling the URP Terrain Lit shaders
(2 × 1 024 variants) on this laptop. Later builds reuse the shader cache.
