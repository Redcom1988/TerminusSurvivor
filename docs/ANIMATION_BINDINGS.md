# Terminus animation bindings

Source: `as_pc_terminus_skin00a.psa` (Paladins, 30 fps), imported into `Converted/terminus.blend`.
69 actions. Raw frame ranges: `tools/terminus_clip_durations.txt`.

"Used" means the clip is wired in `TerminusAssetBuilder.CreateController` today.
Everything else is available but unused.

## Locomotion (base layer, blend tree on `moveSpeed`)

| Clip | Frames | Duration | Loop | Used | Notes |
| --- | --- | --- | --- | --- | --- |
| `idle_com` | 69 | 2.300 s | yes | **yes** (threshold 0) | idle |
| `run_com_f` | 26 | 0.867 s | yes | **yes** (threshold 1) | forward run |
| `run_com_b` | 25 | 0.833 s | yes | **yes** | backward |
| `run_com_l` / `run_com_r` | 25 / 26 | 0.833 / 0.867 s | yes | **yes** | strafe |
| `run_com_fl` / `fr` / `bl` / `br` | 26 / 26 / 25 / 25 | 0.867 / 0.867 / 0.833 / 0.833 s | yes | **yes** | diagonals, for an 8-way blend |
| `turn_com_l90` / `r90` | 19 / 19 | 0.633 s | no | **yes** | turn in place |
| `idle_com_var_01` | 172 | 5.733 s | yes | **yes** | idle variant, long, use for loadout selection? |
| `idle_com_var_02` | 70 | 2.333 s | yes | **yes** | idle variant, use for loadout selection? |

## Air

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `jump_com_prejump` | 9 | 0.300 s | **yes** | jump start |
| `jump_com_upstate` | 29 | 0.967 s | **yes** | rising |
| `jump_com_downstate` | 29 | 0.967 s | **yes** | falling |
| `jump_com_land` | 4 | 0.133 s | **yes** | land |

## Primary: Massacre Axe

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `fire_01` | 98 | 3.267 s | **yes** (`Gesture, Override/Shoot`) | full axe swing combo 1 |
| `fire_02` | 48 | 1.600 s | **yes** | full axe swing combo 2 |

Swing1 uses fire_01 then swing2 uses fire_02, like a combo if kept spammed/pressed, if x time has elapsed since fire_01 then back to fire_01. Meaning primary has different attacking speed, also need to take into account if attack speed too high making anim impossible to play.

## Secondary: Calamity Blast

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `ability_rmb` | 13 | 0.433 s | **yes** | split at import into `ability_rmb_fire` (frames 0-2, shoot pose, loops while the volley fires) and `ability_rmb_return` (2-13, back to idle) |

## Utility: Shatterfall

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `ability_f_prejump` | 3 | 0.100 s | **yes** | crouch |
| `ability_f_upstate` | 27 | 0.900 s | **yes** (`FullBody, Override/Roll`) | leap |
| `ability_f_apex` | 16 | 0.533 s | **yes** | top of the arc |
| `ability_f_downstate` | 62 | 2.067 s | **yes** | falling slam |
| `ability_f_land` | 20 | 0.667 s | **yes** | landing |

The leap is about 0.45 s in game, so play `ability_f_upstate` fast and cut to `ability_f_land`.

## Special: Power Siphon

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `ability_q_intro` | 4 | 0.133 s | **yes** | raise |
| `ability_q_idle` | 69 | 2.300 s | **yes** | hold, loop |
| `ability_q_outro` | 5 | 0.167 s | **yes** | lower |
| `ability_q_aim_com_*` (9 dirs) | 1 | 0.033 s | **yes** | 1-frame aim poses for a blend tree |
| `ability_q_run_com_*` (8 dirs) | 41-42 | about 1.4 s | **yes** | run while holding |
| `ability_q_jump_prejump` | 9 | 0.300 s | **yes** | jump while holding |
| `ability_q_jump_upstate` | 29 | 0.967 s | **yes** | rising while holding |
| `ability_q_jump_downstate` | 29 | 0.967 s | **yes** | falling while holding |
| `ability_q_jump_land` | 4 | 0.133 s | **yes** | land while holding |

## Reanimate

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `ability_ult_assemble` | 54 | 1.800 s | **yes** | assembling |
| `ability_ult_charge` | 21 | 0.700 s | **yes** | charge |
| `ability_ult_explode` | 26 | 0.867 s | **yes** | eruption |

Assembling is 1.5 s in game, close to assemble plus charge.

## Reaction and other

| Clip | Frames | Duration | Used | Notes |
| --- | --- | --- | --- | --- |
| `death` | 49 | 1.633 s | **yes** | death |
| `stunned` | 174 | 5.800 s | no | long stun loop |
| `stasis` | 28 | 0.933 s | no | frozen in place |
| `feared` | 38 | 1.267 s | no | fear |
| `hookedgrab` / `hookedpull` | 12 / 1 | 0.400 / 0.033 s | no | being hooked |
| `axeblades_spin` | 28 | 0.933 s | no | emote or special spin |
| `mountsummon` | 69 | 2.300 s | no | mount, no RoR2 use |
| `aim_com_*` (9 dirs) | 1 | 0.033 s | **yes** | 1-frame aim poses |

## Summary

- 69 clips total.
- 4 used now: `idle_com`, `run_com_f`, `fire_01`, `ability_f_upstate`.
- 65 unused.
- Recommended next picks: `ability_rmb` for the blast, `ability_q_intro`/`idle`/`outro` for Siphon,
  `ability_ult_assemble`/`charge`/`explode` for Reanimate, `jump_com_*` and `death`.
