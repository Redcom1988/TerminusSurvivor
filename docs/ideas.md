# Terminus ability ideas

Design notes for future work. **Nothing in this file is implemented yet** unless a section says so.

This file is the working design document for new skills, alternate skills, and talents. It records the animation each idea reuses, the proposed rules, starting tuning values, interactions with the existing kit, implementation notes, and open questions.

## 1. Design rules

- Reuse animation clips that already exist on the Terminus model whenever possible.
- Do not add damage over time to Decimation. Decimation's identity is multiple projectiles and blast hits, not Blight.
- Keep multiplayer correct. Damage uses owner-authority `BlastAttack`, `BulletAttack`, or `ProjectileManager.FireProjectile` with R2API modded damage types for hit side effects. Positional or state effects use `NetServerActions` or `NetVfxSpawn`.
- Reuse existing resources where possible: Calamity Charges and the Abyssal Energy meter. Avoid new saved state unless the idea needs it.
- Every alternate skill must compete with an existing skill in the same slot. It should give a different play pattern, not a strict upgrade.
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

## 3. Animation inventory and reuse map

Source: Paladins `as_pc_terminus_skin00a.psa`, 30 fps, 69 clips. Details are in `docs/ANIMATION_BINDINGS.md`.

### 3.1 Clips used today

| Clip | Frames | Duration | Layer / state | Notes |
| --- | --- | --- | --- | --- |
| `fire_01` | 98 | 3.267s | Gesture, Override / `Shoot` | Primary swing 1. Split into `fire_01_waitloop` and `fire_01_return` in the controller. |
| `fire_02` | 48 | 1.600s | Gesture, Override / `Shoot2` | Primary swing 2, faster. |
| `ability_rmb` | 13 | 0.433s | Gesture, Override / `BlastEnter`, `Blast`, `BlastReturn` | Split into `ability_rmb_fire` (0-2, shooting pose, loops) and `ability_rmb_return` (2-13, back to idle). Shared by Calamity Blast and Calamity Supernova. |
| `ability_f_prejump` | 3 | 0.100s | FullBody, Override / `PreJump` | Shatterfall crouch. |
| `ability_f_upstate` | 27 | 0.900s | FullBody, Override / `Roll` | Shatterfall leap. |
| `ability_f_apex` | 16 | 0.533s | FullBody, Override / `Apex` | Top of leap. |
| `ability_f_downstate` | 62 | 2.067s | FullBody, Override / `Slam` | Falling slam. |
| `ability_f_land` | 20 | 0.667s | FullBody, Override / `FallLand` | Landing. |
| `ability_q_intro` | 4 | 0.133s | Special / `QIntro` | Raise funnel. |
| `ability_q_idle` | 69 | 2.300s | Special / `QIdle` | Channel loop. |
| `ability_q_outro` | 5 | 0.167s | Special / `QOutro` | Lower funnel. |
| `ability_ult_assemble` | 54 | 1.800s | FullBody, Override / `UltAssemble` | Reanimate collapse. |
| `ability_ult_charge` | 21 | 0.700s | FullBody, Override / `UltCharge` | Reanimate charge. |
| `ability_ult_explode` | 26 | 0.867s | FullBody, Override / `UltExplode` | Reanimate eruption. |

### 3.2 Clips available for new skills

| Clip | Frames | Duration | Wired today | Reuse idea |
| --- | --- | --- | --- | --- |
| `axeblades_spin` | 28 | 0.933s | No | Axeblade Spin alternate Primary. Needs a new animator state. |
| `stunned` | 174 | 5.800s | No | Undying Oath alternate Utility. Frames 0-84 are about 2.8s of kneeling. Needs a split clip or a timed exit. |
| `ability_q_*` (intro, idle, outro) | see above | see above | Yes, for Power Siphon | Siphon Blast and Calamity Ward alternate Specials. The Special layer is already built. |
| `ability_f_*` (prejump, upstate, apex, downstate, land) | see above | see above | Yes, for Shatterfall | Aftershock alternate Utility, or third-hit slam finisher of the three-hit combo alternate Primary. |
| `ability_rmb_fire`, `ability_rmb_return` | 13 total | 0.433s | Yes, for Secondary | Any alternate Secondary, for example Calamity Spread. |
| `fire_02` | 48 | 1.600s | Yes, combo finisher | Heavy Cleave alternate Primary as a standalone swing. |

### 3.3 Clips that are not good fits

| Clip | Reason |
| --- | --- |
| `stasis`, `feared`, `hookedgrab`, `hookedpull` | Reaction poses for being frozen, feared, or hooked. Not useful for a player skill. |
| `mountsummon` | Mount animation. RoR2 has no mount. |
| `turn_com_l90`, `turn_com_r90` | Locomotion turns. Already used by movement. |
| `idle_com_var_01`, `idle_com_var_02` | Long idle variants. Good for loadout preview, not for skills. |

### 3.4 Layer notes

- `Gesture, Override` clips (axe swings, blast casts) play on the upper body and can layer over locomotion.
- `FullBody, Override` clips (Shatterfall, Reanimate, the slam finisher, a kneel) replace the whole pose. Before playing one, clear the gesture layer. After it ends, clear full body and restore layers so locomotion and aiming return.
- Helper functions live in `Components/TerminusModelAnimator.cs`. Existing helpers cover `Play`, `PlayAt`, `ResetLayers`, `RestoreLayers`, `ResetCombo`, and layer weights.
- The Special layer (`QIntro`, `QIdle`, `QOutro`, Siphon aim and movement blend trees) is already built in `TerminusAssetBuilder.CreateController`. The `Siphoning` animator bool controls the aim pose transition.
- Any new animator state (such as a spin or a dedicated kneel clip) needs a Unity asset bundle rebuild with the editor batch command.

## 4. Siphon Blast: Alternate Special

Formerly named "Siphon Release".

### 4.1 Pitch

A short parry-style version of Power Siphon. Terminus raises the funnel for a brief window, blocks frontal ranged attacks during it, then fires the stored energy back out as a blast scaled by Calamity Charges.

### 4.2 Why it fits

- It uses the Power Siphon clips that are already wired.
- It turns Power Siphon's defensive channel into a short, active parry with a payoff.
- It shares Calamity Charges with Axe, Shatterfall, Supernova, and Siphon absorbs, so all charge engines feed it.
- It gives Terminus a second Special that is not a hold channel.

### 4.3 Controls and phases

Press Special once. One press, one cast. Must key press and a cooldown stop repeat spam.

| Phase | Time (starting value) | Animation | Rules |
| --- | --- | --- | --- |
| Raise | 0.13s | `ability_q_intro` | Pays 20 Abyssal Energy. No drain during the window. Push nearby enemies like Power Siphon activation, or skip the push; see open questions. |
| Parry window | 0.55s | `ability_q_idle` looped | Frontal ranged attacks are blocked and converted. The Siphon VFX is visible. |
| Release | 0.17s | `ability_q_outro` | The blast fires at the end of the window. |
| Recover | 0.20s | Return to idle | Movement locked briefly. |

Total cast is about 1.05s. The player can aim while casting if the state keeps aim mode.

### 4.4 Block and charge rules

- Reuse the same absorb shape as Power Siphon: `SiphonAbsorbRadius` (6m times size) and `SiphonConeHalfAngle` (50 degrees). Attacks from inside the cone are blocked.
- Absorbed frontal enemies still feed Calamity Charges at the normal rate: 1 charge per 10% of level max health absorbed. Undying's 50% Siphon charge gain bonus applies. The damage threshold and grant interval should be shared with Power Siphon, not duplicated.
- A successful block during the window sets a parry flag. The flag adds +1 Calamity Charge to the release (once per cast, capped at max charges). A clean parry always pays off.
- Blocking a hit does not stop the window early. The blast fires when the window ends.
- If the state is interrupted before release (stun, death, Reanimate), no blast fires. Charges are not spent on an interrupted cast.
- The raise cost is paid once on cast. The meter does not drain during the window. The meter refills normally after the cast. `SiphonMinToRaisePoints` (20) gates the cast.
- Calamity Blast hits and other charge sources can refill the meter between casts.

### 4.5 Release blast

- Fires automatically when the parry window ends.
- Spends all currently held Calamity Charges, including charges gained during the window and the parry bonus. `TerminusCalamityCharge.SpendAll()` already exists.
- Shape: sphere centered about 1m in front of Terminus, or a sphere centered on Terminus. Starting proposal is a 1.5m forward offset so it hits what was in front of the funnel. Radius scales with body size.
- Damage and radius scale with charges spent. Falloff is none. The blast is a real `BlastAttack` (server-authoritative) with `BlastHit` modded damage type so it charges Apoptosis with Seething Rage, heals, and refunds meter once per burst. If the heal and meter refund on the blast feel too strong because the blast is cheap, create a separate modded marker instead of reusing `BlastHit`.
- Rage and Seething Rage size and damage multipliers apply like other Secondary skills.
- Skin and Rage colour variants reuse `TerminusEffects.BlastExplosionFor`.

### 4.6 Starting tuning values

Proposed `TerminusTuning` fields, all bound automatically by `TerminusConfig.BindTuning()`:

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `SiphonBlastCooldown` | 7s | Skill recharge. Keeps it from spamming. |
| `SiphonBlastWindow` | 0.55s | Parry window. |
| `SiphonBlastRecover` | 0.2s | Recovery after release. |
| `SiphonBlastBaseDamageCoefficient` | 1.5 | 150% base damage at 0 charges. |
| `SiphonBlastDamagePerCharge` | 0.75 | +75% damage per spent charge. |
| `SiphonBlastBaseRadius` | 3.5m | Base radius before size. |
| `SiphonBlastRadiusPerCharge` | 1.0m | +1m radius per spent charge. |
| `SiphonBlastProcCoefficient` | 0.7 | Blast proc. |
| `SiphonBlastParryBonusCharges` | 1 | Bonus charge from a successful block. |
| `SiphonBlastForwardOffset` | 1.5m | Blast center offset in front of Terminus. |

Reused values: `SiphonMinToRaisePoints` = 20. No meter drain during the window.

At 4 charges: 150% + 300% = 450% damage in a 7.5m radius, times size. With a successful parry and 4 held charges the cap stays at max charges; the bonus only helps when fewer than max charges are held.

### 4.7 Talents and interactions

| Source | Interaction |
| --- | --- |
| Undying | Holds charges and armor as normal. Siphon charge gain +50% applies to absorbed hits. Drain reduction does nothing because Siphon Blast does not drain. The refill per charge bonus speeds meter recovery between casts. |
| Decimation | The low-charge gain multiplier lives in `TerminusCalamityCharge.AddCharge`, so it applies to charges gained during the window. Decimation should not change the blast damage. |
| Seething Rage | Decide whether Siphon Blast pays the Secondary cost (`RageCostSecondary`, 0.6) or gets a new Special cost. Rage damage bonus applies to the blast. Size scales the absorb cone and blast radius. |
| Crush | Utility only. No effect. |
| Fleeting | No effect on the blast. Attack speed should not shorten the parry window; keep the window fixed. |
| Transcendence | Heals from the blast use `TerminusHealth` helpers as normal. |

### 4.8 Implementation notes

- Skill def: add `SiphonBlastDef` in `TerminusSurvivor.cs`. Register with `Modules.Skills.AddSpecialSkills(bodyPrefab, PowerSiphonDef, SiphonBlastDef)`. Set slot to `SkillSlot.Special`. Add `keywordTokens = { KEYWORD_SIPHON, KEYWORD_CALAMITY }`. Icon: reuse `Ability_Power_Siphon.png` unless a new icon is made.
- State: new `SkillStates/SiphonBlast : BaseSkillState` or refactor the shared absorb code out of `PowerSiphon.cs` and `TerminusSiphonMeter.cs`. The absorb and block logic currently lives around the meter component; extract a helper that does not depend on the long channel.
- Blocking still feeds charge gain through the existing Siphon damage path. Do not duplicate it, or absorbed hits grant double charges.
- Charge spend: read `charges.Charges` at release, then on a client owner call `charges.SpendAll()` locally and `NetServerActions.SendConsumeCharge(characterBody, stored)`. On the host, `SendConsumeCharge` applies to the server. Same pattern as Calamity Supernova. Consider `stockSyncSuppressedUntil` / `mirrorSuppressedUntil` like Calamity Blast.
- Animation: `TerminusModelAnimator` with the Special layer clips. Existing Power Siphon uses `Siphoning` bool for aim; check whether Siphon Blast should also set it or keep the basic intro/idle/outro only.
- VFX and audio: reuse Siphon activation VFX, Siphon loop, and a normal blast fire plus impact sound. Keep the loop short and per body.
- Requirement check: `GetMinimumInterruptPriority()` should allow death and Reanimate interruption. If interrupted before release, clear VFX and do not spend charges.

### 4.9 Open questions

- Blast shape: forward-offset sphere, sphere around Terminus, or frontal cone?
- Should the activation push stay or be removed to keep the cast light?
- Should a successful parry also shorten the cooldown or only add a charge?
- Should the blast heal (reuse `BlastHit`) or use a new marker with no heal?
- Does Siphon Blast still count as "Power Siphon absorbing attacks" for Apoptosis or other systems?
- What is the visual for the released energy: existing blast explosion, Siphon funnel collapse, or both?

## 5. Undying Oath: Alternate Utility

### 5.1 Pitch

Terminus plants himself and kneels for a short time, enduring attacks, then rises with a barrier, a Calamity Charge, and a pulse that grounds nearby enemies.

### 5.2 Animation source

`stunned` frames 0-84 are about 2.8s of kneeling. The clip is currently unused and not wired in the animator.

Options:
1. **Split clip in the asset builder.** Add a build-time range clip named `ability_kneel` from frames 0-84 and wire it as FullBody Override state `Kneel`. Cleanest timing and clean exit back to `Empty`.
2. **Timed state exit.** Wire the raw `stunned` clip and exit after the kneel duration. More fragile because the later part of the clip might show the stand or other motion.

Option 1 is recommended. It needs an asset bundle rebuild.

### 5.3 Controls and phases

Press Utility once. Terminus kneels in place. The ability finishes by itself.

| Phase | Time (starting value) | Animation | Rules |
| --- | --- | --- | --- |
| Kneel down | 0.15s | First part of kneel clip | Movement stops, velocity is zeroed, and the action lock blocks other skills. |
| Kneel | 1.65s | Kneel clip held or looped | Rooted. Cannot move or attack. Takes 50% less damage. Cannot be stunned or knocked back. |
| Rise | 0.20s | End of kneel clip or blend to idle | Triggers the barrier, charge, and pulse. |
| Recover | 0.15s | Idle | Return control. |

Total about 2.15s. If the clip is played at normal speed, the kneel portion is about 1.8s; the raw clip has 84 frames before the stand. Play at a suitable speed or trim in the asset builder.

### 5.4 Rules

- **Movement lock.** Same treatment as Reanimate: zero horizontal velocity, skip movement input in `TerminusMainState.HandleMovements`, keep camera aim if possible, and block skill use with `TerminusActionLock`.
- **Cannot be cancelled** by the player. Stun immunity while kneeling means the scripted duration ends normally.
- **Damage taken** is reduced by 50% while kneeling. Terminus is still targetable and can still die. Death cancels the reward.
- **On standing:**
  - Barrier of about 20% max health (starting value: `UndyingOathBarrierFraction = 0.2`). Use the RoR2 barrier on `HealthComponent` (verify the exact `AddBarrier` API in the current game version).
  - Gain 1 Calamity Charge through `TerminusCalamityCharge.AddCharge(1f)`.
  - Grounding pulse: enemies within 6m times size are pulled to the ground for 1.5s (reuse `TerminusFleeting.Apply` or the grounding helper). No damage unless a later pass says so.
- **Cooldown:** 10s starting value. One stock base. `resetCooldownTimerOnUse = false`, `mustKeyPress = true` like Shatterfall if stocks are possible.
- **Cost:** Utility skill stock. Seething Rage utility cost (`RageCostUtility`, 1.2) applies if this is treated like other abilities when raging. Decide during implementation.
- **Requires grounded?** The kneel should probably only start while grounded. If used in the air, either start after landing or reject the input.
- **Fall damage** is not affected.
- **Charge cap:** if already at max charges, the 1 charge becomes partial progress as normal.

### 5.5 Starting tuning values

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `UndyingOathCooldown` | 10s | Recharge. |
| `UndyingOathKneelDuration` | 1.8s | Kneeling time. |
| `UndyingOathDamageReduction` | 0.5 | 50% less damage taken while kneeling. |
| `UndyingOathBarrierFraction` | 0.2 | 20% max health barrier on rise. |
| `UndyingOathChargeGain` | 1 | Whole Calamity Charge on rise. |
| `UndyingOathPulseRadius` | 6m | Grounding pulse radius before size. |
| `UndyingOathPulseGroundDuration` | 1.5s | Grounding duration. |

### 5.6 Talents and interactions

| Source | Interaction |
| --- | --- |
| Crush | **Design conflict.** Crush currently rewrites Shatterfall only. With Undying Oath equipped, Crush would do nothing. Options: (a) Crush also upgrades Oath (for example, the pulse stuns instead of grounds, or adds a damaging shockwave), (b) disable or warn on Crush when Oath is equipped, or (c) accept that Crush is inactive with this Utility. Decide before shipping. |
| Undying | Barrier, armor from held charges, and the new charge from Oath all stack. Undying is a strong pairing. |
| Seething Rage | Size scales the pulse radius. Rage health cost applies to the cast like Shatterfall. Apoptosis hit gain does not apply because Oath deals no damage. |
| Decimation | No effect. |
| Fleeting | No effect. |
| Transcendence | Barrier is added on top of health, shield, and existing barrier. Effective health helpers in `TerminusHealth` already count barrier. |

### 5.7 Variants using the same `stunned` kneel clip

These are alternate versions of the same Utility, not separate skills.

**Dark Pact.** A faster, cheaper kneel that turns health into resources.
- Kneel about 1.2s, rooted, no player cancel.
- Pay 10% current health when the kneel starts. The payment cannot kill Terminus (clamp to 1 health).
- On rise: fully refill Abyssal Energy and gain 1 Calamity Charge.
- No barrier and no pulse.
- Cooldown about 8s.
- Fits players who want Power Siphon or Siphon Blast back faster without waiting for the refill timer.
- Risk: health cost plus being rooted. Does not trigger Reanimate if the cost is clamped.

**Penance.** A risky, hit-fed kneel.
- Kneel about 1.5s, rooted. Takes normal damage (or slightly reduced) during the kneel.
- Each enemy hit taken while kneeling stores 1 stack, up to a cap (starting cap 5).
- On rise, the next Massacre Axe hit within 5s deals +20% damage per stored stack, or each stack converts to partial charge progress (pick one).
- Higher risk and higher payoff than Undying Oath. Needs a clear HUD indicator for stored stacks.

### 5.8 Implementation notes

- Asset builder: split `stunned` 0-84 as a FullBody Override state, rebuild `terminusassetbundle`, and verify loop and exit.
- State: new `SkillStates/UndyingOath : BaseSkillState`. Register with `Modules.Content.AddEntityState`. Add `UndyingOathDef` to the Utility skill family with `AddUtilitySkills(bodyPrefab, ShatterfallDef, UndyingOathDef)`.
- Movement lock: reuse the Reanimate freeze pattern from `TerminusMainState` and `TerminusCameraFacing`, or add a small `TerminusMovementLock` helper. Zero velocity each fixed frame while kneeling.
- Damage reduction: server-authoritative multiplier on incoming damage while kneeling. Check how `TerminusHealth`, R2API `RecalculateStatsAPI`, or the damage hook can apply a temporary reduction. Verify the final damage path before implementing.
- Stun and knockback immunity while kneeling: hook or buff (`HiddenInvincibility` is too strong because it blocks all damage). A custom status flag checked in `TerminusStunHandler` or the game's stun handling is safer.
- Pulse: server-authoritative BlastAttack or grounding call; visuals through `NetVfxSpawn`.
- Barrier: only add once at rise, server-side, then let it decay normally.
- If a new persistent resource is added later (for example Penance stacks), save it on `TerminusPersistentState` and sync it in `NetPersistentSnapshot`.

### 5.9 Open questions

- Should Oath grant a barrier, a flat heal, or temporary invulnerability after rising?
- Should the pulse deal damage or only ground and slow?
- How does Crush work with Oath equipped?
- Should Oath cost Rage health like Shatterfall?
- Does the kneel use the complete 0-84 frames, and is the stand-up within frame 84 or after it? Verify in the editor or Blender first.

## 6. Three-hit combo with slam finisher: Alternate Primary

### 6.1 Pitch

A new alternate Primary, separate from the default Massacre Axe. The default Massacre Axe stays a two-hit combo. This alternate uses the same first two swings, then adds a third combo hit: a short hop that ends in a ground slam.

Working name ideas: **Massacre Combo**, **Earthfall**, **Threefold**. Name is not final.

### 6.2 Why it fits

- It reuses `fire_01`, `fire_02`, and the already wired Shatterfall FullBody clips. No new animation clip is needed.
- It gives the Primary slot a finisher that rewards committing to a full combo.
- It spends no new resources and reuses the existing charge and heal systems.
- It gives Terminus a way to end a combo with AoE control.

### 6.3 Combo flow and timings

| Hit | Animation | Duration (starting value) | Hit timing | Notes |
| --- | --- | --- | --- | --- |
| Swing 1 | Gesture / `Shoot` (`fire_01`) | Same as current Massacre Axe swing 1: 1.1s / attack speed | Hit at 35% of swing time | Identical to default swing 1. |
| Swing 2 | Gesture / `Shoot2` (`fire_02`) | Same as current finisher: 0.8x duration + 0.5x grace | Hit at 35% of swing time | Identical to default swing 2. |
| Slam windup | FullBody / `PreJump` | 0.12s | None | Clear gesture layer. Movement stops. |
| Hop and fall | FullBody / `Roll`, then `Apex`, then `Slam` | About 0.45-0.6s total | None | Movement locked. Fixed short hop picked by aim. |
| Landing | FullBody / `FallLand` | 0.4s total including recovery | Damage lands on the first frame of ground contact | Hit on landing. Recovery plays from `FallLand`. |

- After a swing 1 hit or miss, pressing Primary again within the combo grace starts swing 2, same as the current Massacre Axe.
- After swing 2, pressing Primary again within the grace starts the slam instead of looping back to swing 1.
- If the player does not press again, the combo returns to swing 1 and resets after the grace, same as today.
- Once the slam hop starts, the player cannot cancel it. After landing, the combo resets to swing 1.

### 6.4 Movement and aim during the slam

- On starting the slam, zero horizontal movement input and `TerminusActionLock` blocks other skills. The player cannot move by walking.
- Camera aim still works. Aim selects the landing direction and a short fixed hop distance, starting at about 3.5m. The player cannot steer in the air.
- Cap the hop distance with a ground/world ray so Terminus does not hop off a cliff or into a wall. If the landing point is blocked, land at the last safe point.
- Reuse the Shatterfall fall handling: extra gravity, no floatiness, and cancel fall damage during the slam.
- Only start the slam while grounded. If airborne, either reject the third press or wait until grounded (decide in implementation).
- Landing snaps to the ground height and plays `FallLand`.

### 6.5 Slam hit rules

- Shape: sphere around the landing position, or front hemisphere like the axe. Starting proposal is a sphere centered on Terminus of `AxeSlamRadius` (4.5m times size).
- Damage coefficient starting value: 4.5 (450%).
- Proc coefficient: 1.0.
- No falloff. `BlastAttack.FalloffModel.None`.
- Grounds enemies for 1.5s and slows them 50% for 2s. No stun unless a talent adds it.
- No fault line. Fault lines stay with Shatterfall.
- Heals 1.5% max health per unique enemy hit, capped at 4 hits, reusing Axe heal numbers.
- Builds 0.2 of a Calamity Charge per unique enemy hit, capped at 4 hits per slam, reusing Axe charge numbers. Decide whether the slam shares or uses its own cap.
- Applies the Fleeting grounding pull like other Axe hits? Starting proposal: yes, reuse the normal Axe hit helper so slam hits also trigger Fleeting.
- Uses the existing modded damage types (`AxeHit`, and optionally `AxeComboHit`) so the server applies hit side effects through `TerminusDamageTypes.OnServerDamageDealt`. If the tracker's 0.15s swing window causes the slam to merge with swing 2, add a dedicated marker like `AxeSlamHit`.
- Rage and size multipliers apply as normal. Fleeting converts external attack speed into damage. Real attack speed from Seething Rage and Undying can shorten swings 1 and 2. The slam timing should stay mostly fixed so the hop does not become uncontrollable; let only the windup scale slightly if needed.

### 6.6 Starting tuning values

| Proposed field | Starting value | Meaning |
| --- | --- | --- |
| `AxeSlamRadius` | 4.5m | Slam hit radius before size. |
| `AxeSlamDamageCoefficient` | 4.5 | 450% slam damage. |
| `AxeSlamProcCoefficient` | 1.0 | Proc coefficient. |
| `AxeSlamHopDistance` | 3.5m | Fixed forward hop along aim, capped by ray. |
| `AxeSlamWindupDuration` | 0.12s | `PreJump` crouch. |
| `AxeSlamAirDuration` | 0.5s | Target hop and fall time. |
| `AxeSlamRecoveryDuration` | 0.25s | Recovery after landing. |
| `AxeSlamSlowDuration` | 2s | Slow after landing. |
| `AxeSlamGroundDuration` | 1.5s | Grounding after landing. |
| `AxeSlamChargeFractionPerHit` | 0.2 | Charge per enemy hit. |
| `AxeSlamChargeHitsCap` | 4 | Charge hit cap per slam. |

### 6.7 Animation and layer details

- Gesture layer: after swing 2 ends, clear `Gesture, Override` to `Empty` before the FullBody clip plays, so the upper-body pose does not fight the body.
- FullBody layer: `PreJump` then `Roll`, then `Apex` briefly, then `Slam` while falling, then `FallLand` on contact.
- Unlike Shatterfall, there is no fault line and no need to linger in the air. Keep the sequence short.
- Observers: serialize the combo step and let observer states play the same clips, or use the existing `RefreshAnimation` pattern. The state change to the slam should be networked by the Primary entity state machine.
- On death, stun, or Reanimate during the hop, clear FullBody Override and do not deal the slam hit.
- Check `TerminusModelAnimator`, `TerminusCameraFacing`, and `TerminusMainState` so the movement lock during the hop does not fight camera-facing correction.
- The default Massacre Axe and the combo Primary are separate SkillDefs, both using the `Weapon` state machine.

### 6.8 Talents and interactions

| Source | Interaction |
| --- | --- |
| Undying | Held charges and armor unchanged. Slam hits build Apoptosis with Seething Rage only; Undying has no special slam effect. |
| Crush | Crush is Utility only and should not change the slam, unless a later pass wants a talent link. |
| Decimation | Secondary only. No effect. |
| Seething Rage | Size scales slam radius; Rage health cost applies to Primary casts as normal; Rage damage applies to the slam hit. |
| Fleeting | External attack speed converts to damage, not swing speed. Grounding applies to slam hits if the shared Axe hit helper is reused. |

### 6.9 Open questions

- Does the slam replace Whirlwind/Axeblade Spin as the planned alternate Primary, or can both exist? It competes with Axeblade Spin and Heavy Cleave.
- Should the hop be optional or always happen on the third press?
- Should the slam share the normal Massacre Axe heal/charge caps per swing, or have its own caps?
- Should the slam consume combo time differently under high attack speed?
- Does the combo reset after landing, or is there a short combo grace after recovery?

## 7. Other animation-backed skill ideas

These are lower priority than Siphon Blast, Undying Oath, and the three-hit combo. They are recorded so the animation reuse options stay in one place.

### 7.1 Axeblade Spin: Alternate Primary

- **Clip:** `axeblades_spin` (28 frames, 0.933s). Unused today and not wired in the controller. Needs splitting or wiring as a Gesture or FullBody Override state called `Spin`.
- **Pitch:** a 360-degree spinning axe attack around Terminus.
- **Rules:** Slightly slower than one axe swing (starting duration 1.2s before attack speed). Hits all enemies around Terminus in a 5m times size radius. Forward momentum applies while spinning. Damage 320% total, either one hit or two 160% hits (decide). Grants a small push or grounding. Builds charges and heals per enemy hit with the usual per-swing caps.
- **Why it fits:** covers enemies at the sides and behind, which the frontal hemisphere axe cannot hit.
- **Cost:** needs an animator state and bundle rebuild, plus a new skill state.

### 7.2 Aftershock: Alternate Utility

- **Clips:** `ability_f_prejump` then `ability_f_land` (already wired as `PreJump` and `FallLand`). No leap clips.
- **Pitch:** an instant ground slam without the jump.
- **Rules:** 0.1s crouch, then land. Radius 4m times size. Flat 500% damage and no speed scaling (or use current fall speed if the player is falling). Sends the normal fault line with 5 to 12 segments, using the same radius rules as Shatterfall. Heals and charges per enemy hit like Shatterfall. Cooldown 8s, faster than Shatterfall because it has no leap and a smaller base radius.
- **Why it fits:** cheap to build, gives a fast control option when you do not want to leap.
- **Conflict:** overlaps with the three-hit combo slam finisher. Pick one as the slam identity.
- **Tuning fields:** `AftershockRadius`, `AftershockDamageCoefficient`, `AftershockCooldown`, plus a flag for flat versus fall-speed damage.

### 7.3 Calamity Spread: Alternate Secondary

- **Clips:** `ability_rmb_fire` and `ability_rmb_return` (already wired and shared by both current Secondaries).
- **Pitch:** a close-range cone of small projectiles.
- **Rules:** Fires 5 small orbs in a 30 to 40 degree cone. Each orb deals 45% damage with 0.3 proc coefficient and has a short 0.35s lifetime (about 15m). One extra orb per spent Calamity Charge, up to the charge cap, for 9 orbs at 4 charges (405% total). Spends charges like Calamity Blast spends them per shot, or spends all charges at once (decide). Orbs explode or fizzle on impact. Heals and refunds meter per projectile hit with a throttle. 2.5s cooldown.
- **Prefab:** new small orb prefab cloned from the existing Decimation orb, shorter lifetime, smaller explosion radius (1.5m), or reuses small `ProjectileImpactExplosion`.
- **Decimation interaction:** decide whether Decimation changes Spread orbs too, or whether Decimation stays tied to Blast and Supernova only.
- **Cost:** new projectile prefabs, tuning terms, icon reuse.

### 7.4 Heavy Cleave: Alternate Primary

- **Clip:** `fire_02` alone (already wired as `Shoot2`).
- **Pitch:** a single slow, heavy overhead swing with no combo.
- **Rules:** 1.5s swing interval, 450% damage in a wider front hemisphere (7m times size), 1.0 proc, stronger force and grounding. Each hit builds 0.4 of a charge (capped) and heals 2.5%. No second swing and no third hit.
- **Why it fits:** no animation or bundle work at all because `fire_02` is already wired.
- **Conflict:** competes with the three-hit combo Primary and Axeblade Spin.

### 7.5 Calamity Ward: Alternate Special

- **Clips:** `ability_q_intro`, `ability_q_idle`, `ability_q_outro` (already wired).
- **Pitch:** a short brace that blocks the next hit and turns it into a charge, instead of a full channel.
- **Rules:** Press Special: brace for 1.2s. The first hit that would land is blocked. Gain 1 Calamity Charge and a short barrier (about 10% max health). Costs 20 Abyssal Energy. 8s cooldown. Does not block area damage that is already under Terminus, or blocks it with reduced effect (decide).
- **Why it fits:** reuses Special-layer clips and gives a pure defensive option.
- **Competes with:** Power Siphon and Siphon Blast, so it is the lowest priority of the three Specials.

## 8. Talent ideas

Talents do not need new animation. They modify existing skills. These are secondary to alternate skills.

### 8.1 Overcharge

- **Effect:** Spending Calamity Charges grants a short barrier: 1% max health per charge spent, lasting 4s.
- **Who triggers it:** Calamity Blast charges spent per shot, Calamity Supernova charges spent, and Siphon Blast charges spent. Spending charges with no barrier gain does nothing.
- **Why it fits:** makes spending charges feel rewarding beyond damage. It rewards filling the bar and then using a big spender.
- **Implementation:** server-side hook in the charge-spend path (`TerminusCalamityCharge.ConsumeOne` and `SpendAll`) when the talent is active. Add the barrier with `HealthComponent.AddBarrier` (verify the exact API). Do not give barrier for partial progress.
- **Numbers:** `OverchargeBarrierPerCharge = 0.01`, `OverchargeBarrierDuration` is not needed if using the standard barrier decay.

### 8.2 Bulwark

- **Effect:** A successful Power Siphon block grants 20% damage reduction for 2s. Re-blocking refreshes the timer.
- **Why it fits:** makes blocked hits feel useful beyond the charge gain. Fits Power Siphon and Siphon Blast.
- **Implementation:** needs a damage-reduction hook or status component because normal armor is not percentage damage reduction. Keep it server-authoritative and per body. Decide whether it stacks (starting proposal: no, refresh only).

### 8.3 Rampage

- **Effect:** Axe hits build swing speed and a small damage boost, up to 5 stacks. Each stack gives +4% swing speed and +3% axe damage. Stacks expire after 4s without an axe hit.
- **Why it fits:** rewards staying in melee and chaining combos. The stack speed is real attack speed from the talent, not item attack speed, so Fleeting does not convert it.
- **Implementation:** stack component on the body, tracked on server, synced as a buff count or small state. Massacre Axe reads stacks for duration and damage. The combo Primary slam should only gain damage stacks, not hop speed.
- **Risk:** stacking duration and attack speed with Seething Rage and Undying could get too strong. Use low per-stack values and test.

### 8.4 Titan's Wake

- **Effect:** Shatterfall leaves a quake zone at the impact point for 3s. The zone slows enemies and deals a small hit every 0.5s (separate `BlastAttack` ticks, not a damage-over-time debuff).
- **Why it fits:** extends Shatterfall's space control and gives a reason to hold an area. No damage-over-time status.
- **Implementation:** server-spawned world object or component that stores position and radius, pulses on a timer with `BlastAttack` (low damage, no falloff, small proc), and destroys itself after 3s. Synced via `NetVfxSpawn` or a networked prefab. Blocks Crush if Crush removes the fault line; decide interaction.
- **Numbers:** `TitanWakeDuration = 3s`, `TitanWakeInterval = 0.5s`, `TitanWakeRadius = Shatterfall slam radius`, `TitanWakeDamageCoefficient = 0.5` per tick, `TitanWakeSlow = Slow50` for 1s refreshed.

### 8.5 Defiance

- **Effect:** Taking damage reduces Shatterfall and Power Siphon cooldowns by 0.3s. Has a 0.25s internal cooldown per body so rapid hits do not erase cooldowns.
- **Why it fits:** rewards staying in the fight and getting hit while using the tank kit.
- **Implementation:** server-side damage hook. Find the Utility and Special `GenericSkill`s and add to `rechargeStopwatch`, clamped to the recharge interval. Does not affect charge-based skills on cooldown if they use different timers; only the normal recharge timers.

## 9. Cross-cutting implementation guidance

### 9.1 Adding an alternate skill

1. Add a `SkillDef` field on `TerminusSurvivor` and create it in `InitializeSkills()` with `CreateSkill(...)`. Use the correct activation state machine (`Weapon`, `Secondary`, `Utility`, `Special`).
2. Add it to the main slot family: `AddPrimarySkills`, `AddSecondarySkills`, `AddUtilitySkills`, or `AddSpecialSkills`. The first skill is the default.
3. Set `((TerminusSkillDef)def).slot` to the matching `SkillSlot`.
4. Give it keyword tokens and an icon. Icons are embedded resources from `Assets/Icons/*.png` loaded with `TerminusIcons.LoadEmbeddedSprite`. Reusing an existing icon is fine when no new art exists.
5. Register any new `EntityState` with `Modules.Content.AddEntityState(...)`.
6. Add tuning values as public static fields on `TerminusTuning`. `TerminusConfig` binds them automatically. If changing an existing default, add the old value to `HistoricTuningDefaults`.
7. Update `README.md`, `CHANGELOG.md`, and `manifest.json` / `TerminusSurvivorPlugin.cs` version when shipping.

### 9.2 Animation wiring

- Existing wired states can be reused from code without a bundle rebuild: `Shoot`, `Shoot2`, `BlastEnter`, `Blast`, `BlastReturn`, `PreJump`, `Roll`, `Apex`, `Slam`, `FallLand`, `UltAssemble`, `UltCharge`, `UltExplode`, `QIntro`, `QIdle`, `QOutro`, `Death`.
- New states (`Spin` for `axeblades_spin`, `Kneel` for `stunned` 0-84) need edits in `TerminusSurvivorUnityProject/Assets/Editor/TerminusAssetBuilder.cs`, then a bundle rebuild.
- Asset bundle rebuild command: `Unity.exe -batchmode -nographics -quit -projectPath C:\Personal\projects\TerminusSurvivor\TerminusSurvivorUnityProject -executeMethod TerminusAssetBuilder.BuildAssetBundle -logFile ...` (see README/tools).
- After a bundle rebuild, copy the new bundle to `test` and `test2` only, never to `Aryax`.

### 9.3 Multiplayer and side effects

- Damage hit effects belong on the vanilla damage packet through R2API modded damage types, handled in `TerminusDamageTypes.OnServerDamageDealt`. Existing types: `AxeHit`, `AxeComboHit`, `BlastHit`, `DecimationHit`.
- New server-side self rewards (barrier, new charges, cooldown refunds) run from the damage event or from server-authoritative state calls. Do not add a client-to-server message per hit.
- Positional or VFX-only events use `NetVfxSpawn`. Client-to-server state actions use `NetServerActions`. Charge spend uses `NetServerActions.SendConsumeCharge(characterBody, count)`.
- State animation on observers must be refreshed through the state's serialized fields and `RefreshAnimation`, or use the existing networked skill state machine sync.
- Movement freezes (Reanimate, Oath, combo hop) must zero movement on observers too if they simulate it, or the owner must serialize the lock state.

### 9.4 UI and HUD

- Calamity Charges and the Abyssal Energy meter already have a custom HUD. New skills that spend these resources need no new HUD.
- Any new stack resource (Rampage stacks, Penance stacks) needs either a buff icon count or a small HUD addition. Prefer a buff icon to avoid new UI work.
- Cooldown display comes from the vanilla skill slot automatically.

### 9.5 Saving and stage transitions

- Calamity Charge progress, Abyssal Energy, Apoptosis, Undying stacks, and the revival counter already persist through `TerminusPersistentState` on the character master, with `NetPersistentSnapshot` for joining clients.
- New skills built on these resources inherit persistence for free.
- Add new saved fields only when the idea truly needs a new resource.

### 9.6 Testing checklist for each new skill

- Build Release and Dev with 0 warnings and 0 errors.
- Copy to `test` and `test2` only. Never touch `Aryax`.
- Host and client-owner: charges spend once, HUD pips update, no double spend, no negative charges.
- Observers: animation and VFX play once, no stuck FullBody/Gesture/Special layer.
- Interrupts: stun, death, Reanimate, stage change, and leaving the game mid-cast.
- Size scaling with Seething Rage 0% and 100%, both skins (default and Abominable), and Rage colour variants.
- Config: new values appear in the tuning config and reload with defaults.
- No regressions to the default skills in the same slot.

## 10. Suggested build order

1. **Siphon Blast** (alternate Special). Reuses wired Special clips. Refactor shared Power Siphon absorb logic. Tests charge spend and parry timing.
2. **Three-hit combo with slam finisher** (alternate Primary). Reuses wired FullBody slam clips. Tests layer clearing, movement lock, and combo state changes.
3. **Undying Oath** (alternate Utility). Needs the `stunned` 0-84 split in the asset builder and a movement/damage lock. Resolve the Crush interaction first.
4. **Overcharge** talent. Small, pure code, no animation.
5. **Axeblade Spin** (alternate Primary). Needs a new animator state and bundle rebuild.
6. **Calamity Spread** (alternate Secondary). New small-orb prefab and tuning.
7. **Aftershock**, **Heavy Cleave**, **Calamity Ward**, and remaining talents as later options.

## 11. Open decisions summary

- Final names: Siphon Blast (confirmed working name), Undying Oath (working name), three-hit combo (working name open).
- Siphon Blast blast shape, heal marker, activation push, and whether parry adds cooldown refund.
- Whether Crush upgrades or is disabled with Undying Oath.
- Whether the three-hit slam shares the normal axe caps and whether it replaces Aftershock.
- Whether alternate skills should all be unlocked by default (current talents and skills are available once Terminus is unlocked). If new unlock conditions are wanted, add them in `TerminusUnlockables` and language tokens.
- Tuning pass after first playtest.
