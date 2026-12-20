# Terminus ability ideas

Design notes. These three skills were implemented in versions 0.13.0 and 0.13.1. The sections below keep the design record and the decisions made before implementation.

This file covers three planned alternate skills:

1. **Siphon Parry** - alternate Special.
2. **Undying Oath** - alternate Utility.
3. **Three-hit combo with slam finisher** - alternate Primary.

Each section records the animation it reuses, the proposed rules, starting tuning values, interactions with the existing kit, implementation notes, and open questions.

## 1. Design rules

- Reuse animation clips that already exist on the Terminus body model whenever possible.
- Do not add damage over time to Decimation. Decimation's identity is multiple projectiles and blast hits, not Blight.
- Keep multiplayer correct. Damage uses owner-authority `BlastAttack`, `BulletAttack`, or `ProjectileManager.FireProjectile` with R2API modded damage types for hit side effects. Positional or state effects use `NetServerActions` or `NetVfxSpawn`.
- Reuse existing resources where possible: Calamity Charges and the Abyssal Energy meter. Avoid new saved state unless an idea needs it.
- Every alternate skill competes with an existing skill in the same slot. It should give a different play pattern, not a strict upgrade.
- Values below are starting values for testing. Real tuning happens in `Modules/TerminusTuning.cs` and the BepInEx config.

## 2. Current kit baseline

This is what the new ideas compare against.

| Slot | Skill | Role |
| --- | --- | --- |
| Passive | Reanimate | Kills and assists build Apoptosis. At 100%, lethal damage collapses Terminus, then he erupts and revives. |
| Primary | Massacre Axe | Two-swing combo using `fire_01` then `fire_02`. Aimable 6m front hemisphere around the aim origin. Builds Calamity Charges, heals, grounds with Fleeting, applies Fleeting. |
| Secondary | Calamity Blast | Hitscan volley: one shot plus one per stored charge. 200% damage, 0.7 proc, 1.2% heal and 8 Abyssal Energy on direct hit. 2.5s cooldown. |
| Secondary alt | Calamity Supernova | One big plasma projectile. Spends all charges. Base 180% in 3.5m, +90% damage and +1.2m radius per spent charge. 2.5s cooldown. |
| Utility | Shatterfall | Aimed leap and slam with a fault line. Damage and radius scale with fall speed. Heals and builds charges per enemy hit. 10s cooldown. |
| Special | Power Siphon | Channeled frontal funnel. Drains 20 Abyssal Energy per second, blocks ranged attacks in a 6m x 50 degree cone, and turns absorbed damage into Calamity Charges. |
| Talent | Undying | Charges give armor and improve Power Siphon. Kills grant permanent and stage health stacks. |
| Talent | Crush | Shatterfall becomes a 12m slam with stun, pull, and shockwaves. No fault line. |
| Talent | Decimation | Calamity Blast fires 2 projectiles per shot at 100% each, 0.4 proc, 0.8% heal. Calamity Supernova fires 2 projectiles per cast at 85% each. Higher charge gain at low charges. |
| Talent | Seething Rage | Apoptosis grows Terminus, grants stats, and enables Rage health costs. |

Calamity Charges: base cap 4, plus 2 per bonus Secondary stock. Built by Axe hits (0.2 per hit, capped), Shatterfall hits (0.2 per hit, capped at 4 per cast), and Power Siphon absorbs (1 charge per 10% of level max health absorbed). Saved on the character master.

Abyssal Energy (the Siphon meter): 0 to 100 points. Drains 20 per second while Power Siphon is held. Refills 7.5 per second. Needs 20 to raise. Bonus Special stock adds 25 max meter and 25% refill speed per stock. Calamity Blast direct hits restore 8 points. Saved on the character master.

Massacre Axe timing and Fleeting: external attack speed bonuses from items, buffs, and other mods convert into skill damage at 66% through Fleeting. Real attack speed from Seething Rage and Undying speeds the swings. Swing 1 is 1.1s, and the combo finisher swing 2 is faster (0.8x duration, 0.5x grace). Secondary or Special can cancel a swing only after 75% of its duration. A cancelled swing resets the combo.

## 3. Animation inventory and reuse map

Source: Paladins `as_pc_terminus_skin00a.psa`, 30 fps, 69 clips. Full details are in `docs/ANIMATION_BINDINGS.md`.

### 3.1 Clips used by these three ideas

| Clip | Frames | Duration | Layer / state today | Used by idea |
| --- | --- | --- | --- | --- |
| `ability_q_intro` | 4 | 0.133s | Special / `QIntro` | Siphon Parry raise. |
| `ability_q_idle` | 69 | 2.300s | Special / `QIdle` | Siphon Parry parry window (short loop). |
| `ability_q_outro` | 5 | 0.167s | Special / `QOutro` | Siphon Parry release and lower. |
| `stunned` | 174 | 5.800s | Not wired | Undying Oath kneel. Frames 0-84 are about 2.8s of kneeling. Needs a split clip or timed exit. |
| `fire_01` | 98 | 3.267s | Gesture, Override / `Shoot` | Three-hit combo swing 1. Split into `fire_01_waitloop` and `fire_01_return` in the controller. |
| `fire_02` | 48 | 1.600s | Gesture, Override / `Shoot2` | Three-hit combo swing 2. |
| `ability_f_prejump` | 3 | 0.100s | FullBody, Override / `PreJump` | Three-hit combo slam windup. |
| `ability_f_upstate` | 27 | 0.900s | FullBody, Override / `Roll` | Three-hit combo hop. |
| `ability_f_apex` | 16 | 0.533s | FullBody, Override / `Apex` | Top of the hop. |
| `ability_f_downstate` | 62 | 2.067s | FullBody, Override / `Slam` | Three-hit combo fall. |
| `ability_f_land` | 20 | 0.667s | FullBody, Override / `FallLand` | Three-hit combo landing and slam hit. |

All of these clips except `stunned` are already wired in `TerminusAssetBuilder.CreateController`. Only the `stunned` kneel needs new animator work.

### 3.2 Excluded clip

`axeblades_spin` is not a body animation. It only spins the weapon for a specific skin. It cannot be used for a skill, so there is no spin or whirlwind skill in this file.

### 3.3 Layer notes

- `Gesture, Override` clips (axe swings, blast casts) play on the upper body and can layer over locomotion.
- `FullBody, Override` clips (Shatterfall, Reanimate, the slam finisher, the kneel) replace the whole pose. Before playing one, clear the gesture layer. After it ends, clear full body and restore layers so locomotion and aiming return.
- Helper functions live in `Components/TerminusModelAnimator.cs`: `Play`, `PlayAt`, `ResetLayers`, `RestoreLayers`, `ResetCombo`, and layer weights.
- The Special layer (`QIntro`, `QIdle`, `QOutro`, Siphon aim and movement blend trees) is already built. The `Siphoning` animator bool controls the aim pose transition.
- Any new animator state (the kneel clip) needs a Unity asset bundle rebuild with the editor batch command.

## 4. Siphon Parry: Alternate Special

Formerly named "Siphon Release".

### 4.1 Pitch

A short parry-style version of Power Siphon. Terminus spends all Abyssal Energy to raise the funnel for a brief window. The window is 0.35s plus 0.005s per energy point above 20. He blocks frontal ranged attacks for boosted charge gain, then fires a blast scaled by Calamity Charges.

### 4.2 Why it fits

- It uses the Power Siphon clips that are already wired.
- It turns Power Siphon's defensive channel into a short, active parry with a payoff.
- It shares Calamity Charges with the Axe, Shatterfall, Supernova, and Siphon absorbs, so all charge engines feed it.
- It gives Terminus a second Special that is not a hold channel.

### 4.3 Controls and phases

Press Special once. One press, one cast. Use `mustKeyPress` and a cooldown to stop repeat spam.

| Phase | Time (starting value) | Animation | Rules |
| --- | --- | --- | --- |
| Raise | 0.13s | `ability_q_intro` | Pays 20 Abyssal Energy from the meter. No meter drain during the window. No activation push. |
| Parry window | 0.55s | `ability_q_idle` looped | Frontal ranged attacks are blocked and converted. The Siphon VFX is visible. |
| Release | 0.17s | `ability_q_outro` | The blast fires at the end of the window. |
| Recover | 0.20s | Return to idle | Movement locked briefly. |

Total cast is about 1.05s. The player can aim while casting if the state keeps aim mode.

### 4.4 Block and charge rules

- Reuse the same absorb shape as Power Siphon: `SiphonAbsorbRadius` (6m times size) and `SiphonConeHalfAngle` (50 degrees). Attacks from inside the cone are blocked.
- Absorbed frontal attacks still feed Calamity Charges at the normal rate: 1 charge per 10% of level max health absorbed. Undying's 50% Siphon charge gain bonus applies. The damage threshold and grant interval must be shared with Power Siphon, not duplicated.
- Each blocked hit adds +0.3 of a Calamity Charge (`SiphonParryBonusChargeFraction`), so multiple blocked attacks in the same window scale the reward. Absorbed damage also builds charges at the 2.5x parry rate (`SiphonParryChargeGainMultiplier`), and Undying's +50% applies on top.
- Blocking a hit does not stop the window early. The blast fires when the window ends.
- If the state is interrupted before release (stun, death, Reanimate), no blast fires, and no charges are spent.
- The raise cost is paid once on cast. The meter does not drain during the window. The meter refills normally after the cast. `SiphonMinToRaisePoints` (20) gates the cast.
- Calamity Blast hits and other charge sources can refill the meter between casts.

### 4.5 Release blast

- Fires automatically when the parry window ends.
- Spends all currently held Calamity Charges, including charges gained during the window and the parry bonus. `TerminusCalamityCharge.SpendAll()` already exists.
- Shape: sphere centered about 1.5m in front of Terminus, or a sphere centered on Terminus. Starting proposal is a 1.5m forward offset so it hits what was in front of the funnel. Radius scales with body size.
- Damage and radius scale with charges spent. Falloff is none. The blast is a server-authoritative `BlastAttack` with the `BlastHit` modded damage type so it builds Apoptosis with Seething Rage, heals, and refunds meter once per burst. If heal and meter refund feel too strong because the blast is cheap, use a separate modded marker instead of reusing `BlastHit`.
- Rage and Seething Rage size and damage multipliers apply like other Secondary skills.
- Skin and Rage colour variants reuse `TerminusEffects.BlastExplosionFor`.

### 4.6 Starting tuning values

Proposed `TerminusTuning` fields, all bound automatically by `TerminusConfig.BindTuning()`:

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `SiphonParryCooldown` | 7s | Skill recharge. Keeps it from spamming. |
| `SiphonParryWindow` | 0.55s | Parry window. |
| `SiphonParryRecover` | 0.2s | Recovery after release. |
| `SiphonParryBaseDamageCoefficient` | 1.5 | 150% base damage at 0 charges. |
| `SiphonParryDamagePerCharge` | 0.75 | +75% damage per spent charge. |
| `SiphonParryBaseRadius` | 3.5m | Base radius before size. |
| `SiphonParryRadiusPerCharge` | 1.0m | +1m radius per spent charge. |
| `SiphonParryProcCoefficient` | 0.7 | Blast proc. |
| `SiphonParryParryBonusCharges` | 1 | Bonus charge from a successful block. |
| `SiphonParryForwardOffset` | 1.5m | Blast center offset in front of Terminus. |

Reused values: `SiphonMinToRaisePoints` = 20. No meter drain during the window.

At 4 charges: 150% + 300% = 450% damage in a 7.5m radius, times size. If the player already holds max charges and gets a parry bonus, the bonus cannot raise charges past the cap.

### 4.7 Talents and interactions

| Source | Interaction |
| --- | --- |
| Undying | Holds charges and armor as normal. Siphon charge gain +50% applies to absorbed hits. Drain reduction does nothing because Siphon Parry does not drain. The refill per charge bonus speeds meter recovery between casts. |
| Decimation | The low-charge gain multiplier lives in `TerminusCalamityCharge.AddCharge`, so it applies to charges gained during the window. Decimation does not change the blast damage. |
| Seething Rage | Decide whether Siphon Parry pays the Secondary cost (`RageCostSecondary`, 0.6) or gets a new Special cost. Rage damage bonus applies to the blast. Size scales the absorb cone and blast radius. |
| Fleeting | No effect on the blast. Attack speed should not shorten the parry window; keep the window fixed. |
| Transcendence | Heals from the blast use the `TerminusHealth` helpers as normal. |
| Crush | Utility only. No effect. |

### 4.8 Implementation notes

- Skill def: add `SiphonParryDef` in `TerminusSurvivor.cs`. Register with `Modules.Skills.AddSpecialSkills(bodyPrefab, PowerSiphonDef, SiphonParryDef)`. Set slot to `SkillSlot.Special`. Add `keywordTokens = { KEYWORD_SIPHON, KEYWORD_CALAMITY }`. Icon: reuse `Ability_Power_Siphon.png` unless new art is made.
- State: new `SkillStates/SiphonParry : BaseSkillState`, or refactor the shared absorb code out of `PowerSiphon.cs` and `TerminusSiphonMeter.cs`. The absorb and block logic lives around the meter component; extract a helper that does not depend on the long channel.
- Blocking still feeds charge gain through the existing Siphon damage path. Do not duplicate it, or absorbed hits grant double charges.
- Charge spend: read `charges.Charges` at release, then on a client owner call `charges.SpendAll()` locally and `NetServerActions.SendConsumeCharge(characterBody, stored)`. On the host, `SendConsumeCharge` applies to the server. Same pattern as Calamity Supernova. Use `stockSyncSuppressedUntil` and `mirrorSuppressedUntil` like Calamity Blast.
- Animation: `TerminusModelAnimator` with the Special layer clips. Existing Power Siphon uses the `Siphoning` bool for aim. Siphon Parry can use the same bool or only intro, idle, and outro.
- VFX and audio: reuse Siphon activation VFX, Siphon loop, and a normal blast fire plus impact sound. Keep the loop short and per body.
- Interrupt behavior: `GetMinimumInterruptPriority()` must allow death and Reanimate interruption. If interrupted before release, clear VFX and do not spend charges.

### 4.9 Open questions

- Resolved: forward-offset sphere (1.5m in front of Terminus, scaled by size).
- Resolved: no activation push.
- Resolved: a successful block adds +1 Calamity Charge only, once per cast.
- Uses `BlastHit` for the release blast (heals and refunds meter once per burst).
- Release visual uses the skin/Rage colour blast explosion plus Blast fire and impact sounds.

## 5. Undying Oath: Alternate Utility

### Implemented final behavior (0.13.1)

- Hold Utility to kneel from 0.5s up to 5s (5 segments). Releasing after 0.5s rises early; holding to 5s auto-rises. The `ability_kneel` clip loops while kneeling.
- While kneeling: rooted, 50% less damage taken, cannot be stunned or knocked back, and rotation is locked.
- Every completed second knelt (1s interval, max 5 ticks) applies immediately while still kneeling: heal 10% max health, gain 50% of a Calamity Charge, grant one Oath stack, and ground enemies within 6m for 1.5s. Each Oath stack gives +8% damage and 5% damage reduction (max 5 stacks). Oath duration scales from 4s to 10s with channel length; kills extend it by 1s up to 10s. Stacks use the Shatterfall skill icon. With Crush, each threshold fires an Oath Crush pulse with increasing damage (1x to 3x) plus shockwaves instead of grounding. Charge bar ticks match the 5 segments.
- Oath audio uses the Siphon activate, loop, and end sounds pitched down 700 cents via the Wwise `OathDistort` RTPC. No axe impact sound on rise.
- On rising: grounding pulse in 6m (scaled) for 1.5s. With Crush, the rise becomes a 12m damaging slam (360%) that stuns 1.5s, slows, and sends two Crush shockwaves.
- 10s cooldown starting after the kneel ends (`beginSkillCooldownOnSkillEnd`). Shows a charge bar while kneeling with tick marks at each reward second. Pays Utility Rage cost like Shatterfall. Kept as a stationary, non-movement Utility so it stays a deliberate risk/reward alternative to Shatterfall's mobility.

### 5.1 Pitch

Terminus plants himself and kneels for a short time, enduring attacks, then rises with a heal, a Calamity Charge, and a pulse that grounds nearby enemies.

### 5.2 Animation source

`stunned` frames 0-84 are about 2.8s of kneeling. The clip is not wired in the animator today.

Options:
1. **Split the clip in the asset builder.** Add a build-time range clip named `ability_kneel` from frames 0-84 and wire it as FullBody Override state `Kneel`. Cleanest timing and clean exit back to `Empty`.
2. **Timed state exit.** Wire the raw `stunned` clip and exit after the kneel duration. More fragile because the later part of the clip may show the stand or other motion.

Option 1 is recommended. It needs an asset bundle rebuild.

### 5.3 Controls and phases

Press Utility once. Terminus kneels in place. The ability finishes by itself.

| Phase | Time (starting value) | Animation | Rules |
| --- | --- | --- | --- |
| Kneel down | 0.15s | First part of the kneel clip | Movement stops, velocity is zeroed, and the action lock blocks other skills. |
| Kneel | 1.65s | Kneel clip held or looped | Rooted. Cannot move or attack. Takes 50% less damage. Cannot be stunned or knocked back. |
| Rise | 0.20s | Blend from the kneel clip to idle | Triggers the heal, charge, and pulse. |
| Recover | 0.15s | Idle | Return control. |

Total is about 2.15s. If the clip plays at normal speed, the kneel portion is about 1.8s. Play at a suitable speed or trim in the asset builder.

### 5.4 Rules

- **Movement lock.** Same treatment as Reanimate: zero horizontal velocity, skip movement input in `TerminusMainState.HandleMovements`, keep camera aim if possible, and block skill use with `TerminusActionLock`.
- **Cannot be cancelled** by the player. Stun immunity while kneeling means the scripted duration ends normally.
- **Damage taken** is reduced by 50% while kneeling. Terminus is still targetable and can still die. Death cancels the reward.
- **On standing:**
  - Heal 20% max health (`UndyingOathHealFraction = 0.2`) through `TerminusHealth.HealFraction`, so Transcendence works. A barrier was considered and rejected in favor of a heal.
  - Gain 1 Calamity Charge through `TerminusCalamityCharge.AddCharge(1f)`.
  - Grounding pulse: enemies within 6m times size are pulled to the ground for 1.5s. Reuse `TerminusFleeting.Apply` or the grounding helper. No damage unless a later pass says so.
- **Cooldown:** 10s starting value. One stock base. Use `resetCooldownTimerOnUse = false` and `mustKeyPress = true` like Shatterfall if stocks are possible.
- **Cost:** Utility skill stock. Decide whether Seething Rage's utility cost (`RageCostUtility`, 1.2) applies like it does to Shatterfall.
- **Grounded only?** The kneel should only start while grounded. If used in the air, either start after landing or reject the input.
- **Charge cap:** if already at max charges, the 1 charge becomes partial progress as normal.

### 5.5 Starting tuning values

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `UndyingOathCooldown` | 10s | Recharge. |
| `UndyingOathKneelDuration` | 1.8s | Kneeling time. |
| `UndyingOathDamageReduction` | 0.5 | 50% less damage taken while kneeling. |
| `UndyingOathHealFraction` | 0.2 | 20% max health heal on rise. |
| `UndyingOathChargeGain` | 1 | Whole Calamity Charge on rise. |
| `UndyingOathPulseRadius` | 6m | Grounding pulse radius before size. |
| `UndyingOathPulseGroundDuration` | 1.5s | Grounding duration. |

### 5.6 Talents and interactions

| Source | Interaction |
| --- | --- |
| Crush | Chosen: Crush also upgrades Oath. The rise pulse becomes a 12m (scaled) damaging slam for 360%, stuns for 1.5s (stun-immune enemies get Weaken), slows 3s, and sends two Crush shockwaves. |
| Undying | Heal, armor from held charges, and the new charge from Oath all stack. Undying is a strong pairing. |
| Seething Rage | Size scales the pulse radius. Rage health cost applies to the cast like Shatterfall if selected. Apoptosis hit gain does not apply because Oath deals no damage. |
| Decimation | No effect. |
| Fleeting | No effect. |
| Transcendence | The heal uses `TerminusHealth`, which fills health first and then recharges shield when shields hold most of the pool. |

### 5.7 Implementation notes

- Asset builder: split `stunned` 0-84 as a FullBody Override state, rebuild `terminusassetbundle`, and verify the exit blend and loop.
- State: new `SkillStates/UndyingOath : BaseSkillState`. Register with `Modules.Content.AddEntityState`. Add `UndyingOathDef` to the Utility skill family with `AddUtilitySkills(bodyPrefab, ShatterfallDef, UndyingOathDef)`.
- Movement lock: reuse the Reanimate freeze pattern from `TerminusMainState` and `TerminusCameraFacing`, or add a small `TerminusMovementLock` helper. Zero velocity each fixed frame while kneeling.
- Damage reduction: server-authoritative multiplier on incoming damage while kneeling. Check how `TerminusHealth`, R2API `RecalculateStatsAPI`, or the damage hook can apply a temporary reduction. Verify the final damage path before implementing.
- Stun and knockback immunity while kneeling: `HiddenInvincibility` is too strong because it blocks all damage. A custom status flag checked in `TerminusStunHandler` or the game's stun handling is safer.
- Pulse: server-authoritative in the OathRise case; Crush version deals a BlastAttack, stuns, slows, and spawns TerminusShockwaveSequence.
- Heal: applied once at rise inside the `NetServerActions` OathRise case.
- If a new persistent resource is added later, save it on `TerminusPersistentState` and sync it in `NetPersistentSnapshot`.

### 5.8 Resolved choices

- Resolved: heal 20% max health instead of barrier. No damage pulse without Crush (grounds only). Crush upgrades the rise to a damaging stun slam with shockwaves. Pays the same Rage cost as Shatterfall.
- Does the kneel use exactly frames 0-84, and is the stand-up inside frame 84 or after it? Verify in Blender or the editor first.

## 6. Three-hit combo with slam finisher: Alternate Primary

### 6.1 Pitch

A new alternate Primary, separate from the default Massacre Axe. The default Massacre Axe stays a two-hit combo. This alternate uses the same first two swings, then adds a third combo hit: Terminus hops and ends in a high-damage AoE slam.

### 6.2 Why it fits

- It reuses `fire_01`, `fire_02`, and the already wired Shatterfall FullBody clips. No new animation clip is needed.
- It gives the Primary slot a committed finisher that rewards landing the full combo.
- It spends no new resources and reuses the existing charge and heal systems.
- It gives Terminus an AoE control finisher on Primary. The slam always includes a small forward hop, about 2m, so the slam does not look static.

### 6.3 Combo flow and timings

The hop slam **always happens on the third press**. There is no optional hop and no alternate third hit.

| Hit | Animation | Duration (starting value) | Hit timing | Notes |
| --- | --- | --- | --- | --- |
| Swing 1 | Gesture / `Shoot` (`fire_01`) | Same as current Massacre Axe swing 1: 1.1s / attack speed | Hit at 35% of swing time | Same as default swing 1. |
| Swing 2 | Gesture / `Shoot2` (`fire_02`) | Same as current finisher: 0.8x duration + 0.5x grace | Hit at 35% of swing time | Same as default swing 2. |
| Slam windup | FullBody / `PreJump` | 0.12s | None | Clear gesture layer. Movement stops. |
| Hop and fall | FullBody / `Roll`, then `Apex`, then `Slam` | About 0.45-0.6s total | None | Movement locked. Fixed short hop picked by aim. |
| Landing | FullBody / `FallLand` | 0.4s total including recovery | Damage lands on the first frame of ground contact | High-damage AoE hit. Recovery plays from `FallLand`. |

- Swing 1, swing 2, and the third press use the same combo window and grace rules as the default Massacre Axe. If the player presses again inside the grace after swing 1, swing 2 starts. If the player presses again inside the grace after swing 2, the hop slam starts.
- If the player does not press again inside the grace, the combo resets to swing 1, same as today.
- Once the hop starts, the player cannot cancel it. After landing, the combo resets to swing 1.

### 6.4 Attack speed and Fleeting

- This Primary has the same Fleeting rule as the default Massacre Axe. Item, buff, and mod attack speed bonuses convert into skill damage at 66% and do not speed the swings. Real attack speed from Seething Rage and Undying speeds swings 1, 2, and the cast.
- Because the attack speed handling matches the default Massacre Axe, high attack speed does not break the combo or the hop timing.
- Swing 1 and swing 2 keep the same duration, grace, cancel window, and feedback delay helpers as Massacre Axe. The slam timings are fixed base timings with the same real attack speed scale.

### 6.5 Movement and aim during the slam

- On starting the slam, zero horizontal movement input and use `TerminusActionLock` to block other skills. The player cannot move by walking.
- Camera aim still works. Aim selects the landing direction. The slam always makes a small fixed hop forward along aim, starting at 2.0m (tune between 1.5m and 2m). An in-place slam was rejected because it looks static. The player cannot steer in the air.
- Cap the hop with a ground or world ray so Terminus does not hop off a cliff or into a wall. If the landing point is blocked, land at the last safe point.
- Reuse the Shatterfall fall handling: extra gravity, no floatiness, and cancel fall damage during the slam.
- Only start the slam while grounded. If airborne, reject the third press or wait until grounded; decide in implementation.
- Hop height and arc: short and fast. Keep the hop low so the slam still reads as an axe finisher, not a second Shatterfall.
- Landing snaps to ground height and plays `FallLand`.

### 6.6 Slam hit rules (high-damage AoE)

- Shape: sphere centered on Terminus at the landing position, using `AxeSlamRadius` (4.5m times size). Falloff is none.
- Damage coefficient starting value: **6.0 (600%)**, a high-damage AoE finisher. Compare: one default Massacre Axe swing is 320%.
- Proc coefficient: 1.0.
- Grounds enemies for 1.5s and slows them 50% for 2s. No stun.
- No fault line. Fault lines stay with Shatterfall.
- Heals 1.5% max health per unique enemy hit, capped at 4 hits, reusing the Axe heal numbers.
- Builds 0.2 of a Calamity Charge per unique enemy hit, capped at 4 hits per slam. Decide whether the slam shares or uses its own cap.
- Reuses the normal Axe hit helper so slam hits also trigger Fleeting grounding.
- Uses the existing modded damage types (`AxeHit`, and optionally `AxeComboHit`) so the server applies hit side effects through `TerminusDamageTypes.OnServerDamageDealt`. If the tracker's 0.15s swing window merges the slam with swing 2, add a dedicated marker such as `AxeSlamHit`.
- Rage and size multipliers apply as normal: Seething Rage increases the slam radius, and Rage increases the slam damage.

### 6.7 Starting tuning values

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `AxeSlamRadius` | 4.5m | Slam hit radius before size. |
| `AxeSlamDamageCoefficient` | 6.0 | 600% high-damage slam. |
| `AxeSlamProcCoefficient` | 1.0 | Proc coefficient. |
| `AxeSlamHopDistance` | 2.0m | Small fixed forward hop along aim, capped by ray. Tune between 1.5m and 2m. |
| `AxeSlamWindupDuration` | 0.12s | `PreJump` crouch. |
| `AxeSlamAirDuration` | 0.5s | Target hop and fall time. |
| `AxeSlamRecoveryDuration` | 0.25s | Recovery after landing. |
| `AxeSlamSlowDuration` | 2s | Slow after landing. |
| `AxeSlamGroundDuration` | 1.5s | Grounding after landing. |
| `AxeSlamChargeFractionPerHit` | 0.2 | Charge per enemy hit. |
| `AxeSlamChargeHitsCap` | 4 | Charge hit cap per slam. |

### 6.8 Animation and layer details

- Gesture layer: after swing 2 ends, clear `Gesture, Override` to `Empty` before the FullBody clip plays, so the upper-body pose does not fight the body.
- FullBody layer: `PreJump`, then `Roll`, then `Apex` briefly, then `Slam` while falling, then `FallLand` on contact.
- Unlike Shatterfall, there is no fault line and no linger in the air. Keep the sequence short.
- Observers: serialize the combo step and let observer states play the same clips, or use the existing `RefreshAnimation` pattern. The state change to the slam should be networked by the Primary entity state machine.
- On death, stun, or Reanimate during the hop, clear FullBody Override and do not deal the slam hit.
- Check `TerminusModelAnimator`, `TerminusCameraFacing`, and `TerminusMainState` so the movement lock during the hop does not fight camera-facing correction.
- The default Massacre Axe and this combo Primary are separate SkillDefs, both using the `Weapon` state machine.
- Add the new Primary with `Modules.Skills.AddPrimarySkills(bodyPrefab, MassacreAxeDef, ComboPrimaryDef)`.

### 6.9 Talents and interactions

| Source | Interaction |
| --- | --- |
| Undying | Held charges and armor unchanged. Slam hits build Apoptosis with Seething Rage only; Undying has no special slam effect. |
| Crush | Utility only. Does not change the slam. |
| Decimation | Secondary only. No effect. |
| Seething Rage | Size scales slam radius; Rage health cost applies to Primary casts as normal; Rage damage applies to the slam hit. |
| Fleeting | Same rule as default Massacre Axe. External attack speed becomes damage; grounding applies to slam hits if the shared Axe hit helper is reused. |

### 6.10 Open questions

- Resolved: named Seismic Cleave.
- Slam uses the shared `AxeHit` caps (heal 1.5% and 0.2 charge per unique hit, capped at 4 hits), plus `AxeSlamHit` for the 2s slow.
- Combo resets after landing.
- Hop distance starts at 4.5m and hop height at 2.75m, scaled by size and capped by walls and ledges. Uses Shatterfall-style velocity launch + ForceUnground, not SetPosition. Slam is Heavy: +0.3 coefficient per m/s fall speed (no cap) and radius +1.5% per m/s up to 2.5x, then times size.
- Fully committed once the hop starts; no cancel into Secondary or Special during the slam.

## 7. Cross-cutting implementation guidance

### 7.1 Adding an alternate skill

1. Add a `SkillDef` field on `TerminusSurvivor` and create it in `InitializeSkills()` with `CreateSkill(...)`. Use the correct activation state machine (`Weapon`, `Secondary`, `Utility`, `Special`).
2. Add it to the main slot family: `AddPrimarySkills`, `AddSecondarySkills`, `AddUtilitySkills`, or `AddSpecialSkills`. The first skill is the default.
3. Set `((TerminusSkillDef)def).slot` to the matching `SkillSlot`.
4. Give it keyword tokens and an icon. Icons are embedded resources from `Assets/Icons/*.png` loaded with `TerminusIcons.LoadEmbeddedSprite`. Reusing an existing icon is fine when no new art exists.
5. Register any new `EntityState` with `Modules.Content.AddEntityState(...)`.
6. Add tuning values as public static fields on `TerminusTuning`. `TerminusConfig` binds them automatically. If changing an existing default, add the old value to `HistoricTuningDefaults`.
7. Update `README.md`, `CHANGELOG.md`, and `manifest.json` / `TerminusSurvivorPlugin.cs` version when shipping.

### 7.2 Animation wiring

- Existing wired states can be reused from code without a bundle rebuild: `Shoot`, `Shoot2`, `PreJump`, `Roll`, `Apex`, `Slam`, `FallLand`, `QIntro`, `QIdle`, `QOutro`, and the other controller states.
- The new `Kneel` state for `stunned` frames 0-84 needs edits in `TerminusSurvivorUnityProject/Assets/Editor/TerminusAssetBuilder.cs`, then a bundle rebuild.
- Asset bundle rebuild command: `Unity.exe -batchmode -nographics -quit -projectPath C:\Personal\projects\TerminusSurvivor\TerminusSurvivorUnityProject -executeMethod TerminusAssetBuilder.BuildAssetBundle -logFile ...` (see `README.md` and `tools/`).
- After a bundle rebuild, copy the new bundle to `test` and `test2` only, never to `Aryax`.

### 7.3 Multiplayer and side effects

- Damage hit effects belong on the vanilla damage packet through R2API modded damage types, handled in `TerminusDamageTypes.OnServerDamageDealt`. Existing types: `AxeHit`, `AxeComboHit`, `BlastHit`, `DecimationHit`.
- New server-side self rewards (barrier, charges, grounding) run from the damage event or server-authoritative state calls. Do not add a client-to-server message per hit.
- Positional or VFX-only events use `NetVfxSpawn`. Client-to-server state actions use `NetServerActions`. Charge spend uses `NetServerActions.SendConsumeCharge(characterBody, count)`.
- State animation on observers must be refreshed through the state's serialized fields and `RefreshAnimation`, or use the existing networked skill state machine sync.
- Movement freezes (Oath, combo hop, Reanimate) must zero movement on observers too if they simulate it, or the owner must serialize the lock state.

### 7.4 UI and HUD

- Calamity Charges and the Abyssal Energy meter already have a custom HUD. These three skills spend those resources and need no new HUD.
- Cooldown display comes from the vanilla skill slot automatically.

### 7.5 Saving and stage transitions

- Calamity Charge progress, Abyssal Energy, Apoptosis, Undying stacks, and the revival counter already persist through `TerminusPersistentState` on the character master, with `NetPersistentSnapshot` for joining clients.
- These three skills reuse those resources and inherit persistence for free.
- Add new saved fields only when an idea truly needs a new resource.

### 7.6 Testing checklist for each new skill

- Build Release and Dev with 0 warnings and 0 errors.
- Copy to `test` and `test2` only. Never touch `Aryax`.
- Host and client-owner: charges spend once, HUD pips update, no double spend, no negative charges.
- Observers: animation and VFX play once, no stuck FullBody, Gesture, or Special layer.
- Interrupts: stun, death, Reanimate, stage change, and leaving the game mid-cast.
- Size scaling with Seething Rage 0% and 100%, both skins (default and Abominable), and Rage colour variants.
- Config: new values appear in the tuning config and reload with defaults.
- No regressions to the default skills in the same slot: Massacre Axe, Power Siphon, Shatterfall, Calamity Blast, and Calamity Supernova.

## 8. Suggested build order

1. **Siphon Parry** (alternate Special). Reuses wired Special clips. Refactor shared Power Siphon absorb logic. Tests charge spend and parry timing.
2. **Three-hit combo with slam finisher** (alternate Primary). Reuses wired FullBody slam clips. Tests layer clearing, movement lock, combo state changes, and high-damage AoE.
3. **Undying Oath** (alternate Utility). Needs the `stunned` 0-84 split in the asset builder and a movement and damage lock. Resolve the Crush interaction first.

## 9. Open decisions summary

- Siphon Parry blast shape, heal marker, activation push, Rage cost type, and whether a parry adds a cooldown refund.
- Whether Crush upgrades or is disabled with Undying Oath.
- Whether Undying Oath is grounded-only, and whether it costs Rage health.
- Final name for the three-hit combo Primary.
- Slam caps: shared with Massacre Axe or separate per cast.
- Whether alternate skills are unlocked by default like the current skills and talents. If new unlock conditions are wanted, add them in `TerminusUnlockables` and language tokens.
- Tuning pass after first playtest (values are implemented starting points).
