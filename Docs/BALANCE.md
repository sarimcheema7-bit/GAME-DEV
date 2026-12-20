# Balance — CHRONOBLADE

How the difficulty was decided: the questions we asked, the numbers we chose and why.
The values live in `Data/ChronoBlade/Difficulty_*.asset` (`DifficultyProfile`) and on the prefabs.

## Balance questions
1. **How long should a basic skeleton take to kill?** About one full combo on Normal, so the 3-hit combo
   and its finisher are the main verb.
2. **How many hits can Kael take?** Six or seven basic hits on Normal: mistakes are punished, but one bad dodge
   is not fatal.
3. **How hard is a perfect dodge?** It has to feel earned. It is the gateway to bullet-time and gives the biggest
   point bonus.
4. **How much do elements matter?** Enough that switching stance is clearly better (×1.5), but never required:
   a resisted hit still does half damage.
5. **How does the boss stay a fight, not a damage race?** Armour outside his recovery windows rewards reading his
   attack pattern instead of mashing.
6. **How do Rift waves stay a threat when upgrades stack?** Enemy health grows every wave, and the last regular
   waves are faster rather than bigger.

## Chosen numbers (Normal)
| Item | Value | Reason |
|---|---|---|
| Kael health | 100 | 6–7 skeleton hits (15 each) — Q2 |
| Combo damage | 10 / 12 / 22 | A full combo (44) ≈ one skeleton (45 HP); the third hit is the finisher — Q1 |
| Skeleton health / damage | 45 / 15 | Q1, Q2 |
| Skeleton attack cooldown | 1.8 s, at most 2 attackers at once (AttackTokens) | Crowds stay readable; there is a dodge window between swings |
| Dash | 5 m, 2 charges, 0.6 s recharge, 0.2 s i-frames | Two escapes in a row, but not endless |
| Perfect dodge window | 0.2 s (1 s cooldown) | Q3: tight but learnable |
| Bullet-time | enemies at 25% speed for 2.5 s | Long enough for one full combo |
| Rewind | 3 s of history, costs 50 meter, 10 s cooldown | Undoes a mistake; not a free heal every fight |
| Elements | weak ×1.5, resist ×0.5; burn 4 dps for 3 s; freeze after 3 hits in 3 s, for 1.2 s; lightning chains to 2 at 50% | Q4 |
| Hollow King | 320 HP; takes ×0.4 armoured, ×1.5 when vulnerable; phase 2 at 50% (+25% speed) | Q5 |
| Rift enemy health | +8% per wave | Q6: wave-5 skeletons have about 1.3× health |
| Rift waves 4 / 5 | speed ×1.05 / ×1.3, 9–10 enemies | Q6: harder without crowding the arena |
| Chapter par score | 1500 / 1800 / 2200 / 3500 | S rank ≈ every enemy killed, with combos and some perfect dodges |

## Difficulty profiles
| | Easy | Normal | Hard |
|---|---|---|---|
| Enemy health | ×0.7 | ×1.0 | ×1.4 |
| Enemy damage | ×0.6 | ×1.0 | ×1.4 |
| Perfect dodge window | 0.30 s | 0.20 s | 0.12 s |
| Starting potions | 3 | 2 | 1 |
| Rift health per wave | +5% | +8% | +12% |

**Easy** is for players who want the story: a skeleton (31.5 HP) always dies within one combo, and Kael survives
11 hits (9 damage each). **Hard** makes the perfect dodge a real skill check (0.12 s ≈ 7 frames at 60 FPS); a skeleton
needs about one and a half combos (63 HP), and Kael survives about 5 hits.

The difficulty is chosen on New Story / New Run and applied by `Difficulty.Current` (enemy `Health` and
`EnemyAttack` multipliers, `PerfectDodge` window, starting potions, Rift wave scaling).
