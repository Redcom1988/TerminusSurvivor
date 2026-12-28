# Changelog

> Older releases (0.1.0 to 0.13.33) are in [CHANGELOG_ARCHIVE.md](CHANGELOG_ARCHIVE.md).

## 0.16.30 - Fault-line VFX lifetime 1s

- Version 0.16.30.
- Shatterfall fault-line VFX `DestroyOnTimer` lowered from 1.5s to **1s** (`FaultLineVfxLifetime = 1`).

## 0.16.29 - Decimation item stock increase multiplier explicit

- Version 0.16.29.
- Decimation now uses a separate `DecimationStockIncreaseMultiplier = 2` for item-granted Secondary stock: each Backup Magazine or other +1 Secondary stock adds +2 to the doubled Calamity Charge cap (4*2 + 2*N). Base cap remains 8.

## 0.16.28 - Shorter Shatterfall fault-line VFX

- Version 0.16.28.
- Shatterfall fault-line VFX (`TitanFistEffect` clone) now has a `DestroyOnTimer` of `FaultLineVfxLifetime = 1.5s`, so it no longer lingers.

## 0.16.27 - Decimation reworked to doubled charges/stocks; better Decimation orb aim

- Version 0.16.27.
- Decimation no longer fires double projectiles/orbs. Calamity Bullet and Calamity Blast fire one projectile per shot/cast again.
- Decimation now doubles Calamity Charge cap (`DecimationChargeCapacityMultiplier = 2`, 4 -> 8 base) and doubles charge gain (`DecimationChargeGainMultiplier = 2`, flat), and gives the Secondary 2 base stocks (`DecimationBaseStockCount = 2`). Item stock bonuses are doubled with the cap as well.
- Decimation Calamity Bullet uses normal 200% damage / 0.7 proc / 1.2% heal per projectile, with the existing 4m homing AoE orb behavior.
- Decimation orb aim: spawns on the camera aim ray at 0.8m x size in front of Terminus and flies along the crosshair ray. Homing only targets enemies in front of the orb. This removes the need to aim low and prevents close shots from flying steeply upward.

## 0.16.26 - Shorter, clearer ability descriptions and keywords

- Version 0.16.26.
- Rewrote in-game descriptions and keywords to be shorter and easier to scan. Removed repeated or overly detailed mechanics from ability text where keywords already cover them.
- Passive, Massacre Axe, Seismic Cleave, Calamity Blast, Shatterfall, Abyssal Ritual, Abyssal Overcharge, Abyssal Empowering, Ritual Boons, Abyssal Rupture, all Abyssal override descriptions, Crush, Undying and Seething Rage text shortened.
- Kept damage, radius, duration and threshold numbers and color conventions.

## 0.16.25 - Ritual Boons lower empowered Abyssal Energy drain

- Version 0.16.25.
- Ritual Boons now also reduce Abyssal Energy drain while empowered: 0% at the 25% threshold, scaling linearly to 30% lower drain at 100% (`AbyssalRitualOverchargeMaxDrainReduction = 0.3`). At full bar, drain is 7/s -> 4.9/s.
- Dismissal remains time-empowered scaling only (no Overcharge burst bonus).
- Updated the Ritual Boons keyword and README.

## 0.16.24 - Abyssal Energy keyword shortened

- Version 0.16.24.
- Abyssal Energy keyword now only says: "Resource used for Power Siphon and Abyssal Ritual Empowered State." Removed the drain rate and refund details from the keyword.

## 0.16.23 - Passive Abyssal keywords, cleaner keyword text, Rift Step grounding and description

- Version 0.16.23.
- Reanimate passive now uses `PassiveSkill.keywordToken` with a combined **Abyssal Overcharge + Abyssal Empowering** keyword (`KEYWORD_ABYSSAL_PASSIVE`), so players see how the purple bar and empowered state work without using Abyssal Ritual. The passive description also states that a full bar triggers Abyssal Empowering and that Abyssal Ritual spends it for Ritual Boons.
- Removed the Abyssal Overcharge keyword from Abyssal Ritual and Power Siphon skill keyword lists; it now lives on the Reanimate passive. Abyssal Ritual keeps Abyssal Empowering, Ritual Boons and Abyssal Energy.
- Removed "With Power Siphon equipped" and "With Abyssal Ritual equipped" wording from the Abyssal keywords, and removed the stacking sentence from Ritual Boons.
- Abyssal Energy keyword now says energy is drained at 7/s while Abyssal Empowering is active.
- Rift Step description rewritten: "Mark a ground node within 60m. Disassemble into nature and reassemble at the marked area, dealing 400% damage in an 8m area. Enemies hit are grounded and slowed for 3s."
- Rift Step arrival and empowered departure rupture now ground enemies for 3s (same 3s slow duration). Added the Grounding keyword to Rift Step and Abyssal Rift Step.

## 0.16.22 - Dismissal no extra damage, linear Ritual Boons from 25%, base empowered speed, Ritual Boons keyword

- Version 0.16.22.
- Dismissal channel no longer increases damage taken; removed `AbyssalDismissalDamageTakenMultiplier` and updated its description.
- Base +20% move speed restored to **Abyssal Empowering** itself, so it applies when empowered by the purple bar or by Abyssal Ritual.
- Abyssal Ritual Overcharge bonus threshold lowered to **25%** and changed to linear scaling: 25% gives **+10% move speed and +8% damage**; 100% gives **+40% move speed and +32% damage**. The whole bar is consumed at 25%+. These bonuses stack with the base +20% empowered move speed. Dismissal explosion does not get the damage bonus.
- Added a new **Ritual Boons** keyword for the Abyssal Overcharge ritual bonus. It is shown on Abyssal Ritual and Abyssal Dismissal. Abyssal Overcharge and Abyssal Empowering keywords no longer hold the bonus numbers.
- Empowered Abyssal beam now explicitly guarantees at least 2 overlap targets (pierces at least 1 enemy); FMJ already pierces all enemies along its path.
- Stored ritual bonus as a 0-100 percent buff count instead of 0-2 tiers.
- HUD: added gold threshold markers. The Abyssal Energy bar shows the Power Siphon 20-energy minimum when Power Siphon is equipped. The purple Overcharge bar shows the 25% Ritual Boons mark when Abyssal Ritual is equipped.

## 0.16.21 - Abyssal Ritual protection, rise push, Crush Rift range, keyword and override text

- Version 0.16.21.
- Abyssal Ritual kneel damage reduction increased from 50% to **70%** (`AbyssalRitualDamageReduction = 0.7`).
- Post-kneel protection now lingers for **2s** after the ritual completes and fades linearly to 0 (`AbyssalRitualLingerDuration = 2`).
- Finishing Abyssal Ritual (starting empowerment) now pushes nearby enemies back: 8m radius scaled by size, 1400 outward force plus 400 upward force. Dismissal does not push.
- **Crush** now increases Rift Step range to **90m** (`AbyssalRiftCrushRangeMultiplier = 1.5`); the Crush description states it.
- Moved the Abyssal bonus effect energy/charge refund text out of the Abyssal Empowering keyword and into each empowered override skill description that has a bonus effect (beams, Burst, Rupture, aftershocks, Rift departure rupture).
- Added a separate **Abyssal Overcharge** keyword with the full purple bar rules. It is shown on both Abyssal Ritual and Power Siphon; the Abyssal Empowering keyword now states that Overcharge cannot fill while empowered and that Abyssal Ritual uses the bar for extra bonuses instead of auto-triggering.
- Reanimate passive description now mentions the Abyssal Overcharge bar.

## 0.16.20 - Reanimate ignores healing reduction; Undying Vitality base-health scaling to 9999 stacks

- Version 0.16.20.
- Reanimate revival now restores exactly 50% health while ignoring healing multipliers and reductions (Eclipse 5, LowerHealing, Lunar ruin, SojournHealing, etc.) and the HealingDisabled debuff. Abyssal Empowering's ability-healing seal still blocks it.
- Undying Vitality now adds **flat base health** via `baseHealthAdd` instead of a health% bonus: `+0.025%` of base health per stack (`UndyingHealthFractionPerKillStack = 0.00025`), so health multipliers scale it.
- Stack cap raised from 500 to **9,999** (about +250% base health at cap).
- Stage conversion keep fraction lowered from 75% to **50%** (`UndyingStageStackKeepFraction = 0.5`).
- Updated Reanimate, Undying and Undying Vitality descriptions.

## 0.16.19 - Abyssal Ritual exclusive trigger and Overcharge ritual bonus

- Version 0.16.19.
- With Abyssal Ritual equipped, a full purple bar no longer auto-triggers Abyssal Empowering. The bar stays full until used. With Power Siphon equipped, the automatic full-bar trigger still works.
- Abyssal Ritual now spends 50%+ Abyssal Overcharge when it grants empowerment: 50%-99% gives +10% damage and +10% move speed while empowered; 100% gives +20% damage and +20% move speed. Below 50% the bar is kept with no bonus.
- The ritual bonus tier is synced through a hidden buff (`TerminusRitualOvercharge`), saved on the master, and cleared when empowerment ends. Move speed stacks with the base +20% empowered move speed.
- Dismissal explosion does not take the ritual damage bonus; it keeps its own time-based scaling.
- Updated the Abyssal Empowering keyword to explain the Power Siphon vs Abyssal Ritual Overcharge behavior.

## 0.16.18 - Rift Step uses Power Siphon channel loop and land sound

- Version 0.16.18.
- Rift Step no longer uses the Reanimate/ultimate sound events.
- Channel audio is now the Power Siphon loop (`Play_lazarus_sp_powersiphon_loop_play`) from disassembly through the hidden travel, stopped at arrival.
- Arrival plays `Play_lazarus_mvt_land_play` when reassembly starts.

## 0.16.17 - Abyssal bonus effects refund energy and charge; shorter Abyssal Ritual description

- Version 0.16.17.
- Abyssal Empowering bonus effects now restore energy and Calamity Charge per enemy hit, stacking with direct hits: Abyssal beams, Calamity Bullet burst, Calamity Blast Abyssal Rupture, Seismic Cleave/Shatterfall/Crush delayed echoes, and Rift Step departure echo.
- Energy refund is half of the normal hit refund (`AbyssalEmpoweredExtraRefundMultiplier = 0.5`, 1% per hit), so an empowered Massacre Axe hit (2%) plus beam (1%) restores 3% before the empowered +50% gain bonus.
- Charge gain is half of the axe-hit charge gain (`AbyssalEmpoweredExtraChargeMultiplier = 0.5`, 0.1 per hit), capped at `AbyssalEmpoweredExtraChargeHitCap = 4` hits per bonus effect burst.
- Abyssal Ritual description rewritten to be shorter: no cooldown or energy-requirement text. It now describes the kneel, protection, empowering drain/health cost, and reactivation explosion.
- Abyssal Empowering keyword updated to mention the bonus effect refunds.

## 0.16.16 - Abyssal Armor uses shield body overlay; rocks reserved for Rift Step

- Version 0.16.16.
- Abyssal Armor no longer spawns orbiting rocks. It now applies the vanilla shield body overlay: purple void shield material (`RoR2/DLC1/MissileVoid/matEnergyShieldVoid.mat`) for default, blue Personal Shield Generator material (`RoR2/Base/Common/matEnergyShield.mat`) for Abominable. The overlay stays while held charges grant armor and clears at 0 charges.
- Rift Step keeps the orbiting `TitanRechargeRocksEffect` rock layers for dismantle, hidden travel and reassembly, now named `AbyssalRiftRocksFor`.

## 0.16.15 - Restore Calamity aim; beam hit-point aim; smooth rift camera travel with rock vanish

- Version 0.16.15.
- Restored Calamity Bullet, Decimation and Calamity Blast/Supernova to their previous hand-to-aim-point method. The 0.16.14 change to those skills is reverted.
- Abyssal beams now use that same Calamity method: aim at the first camera-ray hit point and fire from a point 0.8m x size in front of Terminus, not from a weapon bone.
- Rift Step no longer hard-teleports. Orbiting Abyssal Armor rock layers appear when `UltExplodeReverse` starts, so Terminus looks dismantled to rocks. At the end of the reverse animation renderers hide, the rocks travel with the invisible body to the node over 0.28s with ease-in/out via `Motor.SetPosition` (ignores terrain), and stay around him during reassembly. The camera follows the quick move instead of cutting. Rocks clear when reassembly ends.

## 0.16.14 - Aim on the camera ray, empowered speed and drain, smoother ritual and teleport

- Version 0.16.14.
- Calamity Bullet, Decimation projectiles, Calamity Blast/Supernova orbs and Abyssal axe beams now use the Paladin-style aim: they travel straight along the camera aim ray instead of converging from the hand toward a raycast hit point. Muzzle flash and sound stay at the hand.
- Abyssal beams spawn on the aim ray at a point in front of Terminus (`AbyssalBeamForwardOffset = 0.8` x size), not at a weapon bone.
- Abyssal Empowering now grants **+20% move speed** (`AbyssalEmpoweringMoveSpeedBonus = 0.2`).
- Abyssal Empowering energy drain lowered from **10/s to 7/s** (`AbyssalEmpoweringDrainPerSecond = 7`).
- Abyssal Dismissal explosion radius and VFX now scale with body size/Seething Rage (damage unchanged).
- Rift Step: added tinted `ShrineUseEffect` rift pulses and Ultimate Forming/Activation sounds at disassemble, teleport and reassembly. When the target ground is hidden above a ceiling or wall, the preview indicator now draws on the visible first hit.
- Abyssal Ritual: can now turn slowly toward the aim direction (240 deg/s) while kneeling, with softer animation blends. Updated descriptions.

## 0.16.13 - Abyssal Ritual removes HereticSpawnEffect PP child

- Version 0.16.13.
- Abyssal Ritual effect clones (default and Abominable) now remove the `PP` post-processing child inherited from `HereticSpawnEffect`.

## 0.16.12 - Overcharge Dismissal text

- Version 0.16.12.
- Updated the Abyssal Ritual description: casting Special while empowered (including from Abyssal Overcharge) starts Abyssal Dismissal, a channel that ends empowerment with a blast. Dismissal remains a channel, not instant.

## 0.16.11 - Abyssal Overcharge bar and automatic temporary empowerment

- Version 0.16.11.
- Added **Abyssal Overcharge**: a smaller purple curved bar left of the Abyssal Energy bar, cloned at runtime from the same arc sprite (0.7x size).
- Overcharge charges only from active energy gains (ability hits/refunds) made while Abyssal Energy is already full and not empowered, at 25% of the overflow gain. Passive refill and drains do not charge it. Saved on the master.
- At full overcharge, Terminus automatically gains temporary, non-persistent Abyssal Empowering for about 8.33s while the bar drains at 12%/s. When the bar (or Abyssal Energy) reaches 0, empowerment ends normally with no ritual explosion. Abyssal Ritual remains the direct way to enter Abyssal Empowering.
- Updated the Abyssal Empowering keyword text to explain overcharge.

## 0.16.10 - Rift Step 400%, Calamity Blast energy fix, Reanimate normal revive

- Version 0.16.10.
- Rift Step base arrival damage raised to **400%**, proc coefficient to **1.0**, and Crush arrival to **500%**, so it can trigger 400% damage-threshold items.
- Rift Step descriptions now use standard colors (`cIsHealth` for slowed), no cooldown text, and ground targeting searches for valid ground above ceiling/wall hits for better verticality.
- Calamity Blast now restores **3% max Abyssal Energy per enemy hit** (`BlastSupernovaMeterRefundFraction`) instead of the 8% Calamity Bullet burst refund; added to its description.
- Reanimate no longer grants temporary Abyssal Empowering; it is a normal revive again. Removed related passive/keyword text.

## 0.16.9 - Crush, Reanimate and Apoptosis descriptions

- Version 0.16.9.
- Removed stale Oathbound Counter text from the Crush talent description and clarified the Rift Step Crush slam (12m, 400% damage, pull/stun/launch, two slowing shockwaves; departure rupture unchanged).
- Passive Reanimate and Apoptosis keyword now state that revive grants 8s temporary Abyssal Empowering, ending early at 0 Abyssal Energy.

## 0.16.8 - Seismic Cleave beam 220%; distinct Abyssal Calamity Blast rupture

- Version 0.16.8.
- Abyssal Seismic Cleave beam damage lowered to **220%** (`AbyssalSeismicCleaveBeamDamageCoefficient = 2.2`), separate from Massacre Axe's 250%. Seismic Cleave beam now spawns from the axe hand and aims at the crosshair point.
- Abyssal Calamity Blast no longer uses the Calamity Bullet 4m burst. Its explosion instead collapses into an **Abyssal Rupture**: 60% of the blast damage in a 1.35x radius, pulling enemies toward the center and slowing for 3s. Scales with the condensed charge damage. Added `SupernovaHit` modded type and `KEYWORD_ABYSSAL_RUPTURE`.
- Rift Step Abyssal: departure rupture now triggers at teleport, deals 150% in 8m, slows and pulls (500 force), and uses tinted `ImpBossGroundSlam`.

## 0.16.7 - Abyssal Ritual cooldown and no energy requirement

- Version 0.16.7.
- Abyssal Ritual no longer requires full Abyssal Energy to start.
- Abyssal Ritual now has an **8s cooldown** starting after the channel ends. This makes 8s the minimum time in Abyssal Empowering before Dismissal is available, and leaves Abyssal Ritual on cooldown for 8s after revoking Abyssal Empowering.
- Updated Abyssal Ritual and Abyssal Energy descriptions.

## 0.16.6 - Stronger Abyssal Rift Step departure rupture

- Version 0.16.6.
- Abyssal Rift Step now triggers its departure rupture at the teleport moment, followed by the arrival explosion after the hidden gap.
- Departure rupture damage raised from 125% to **150%** in 8m (`AbyssalRiftEmpoweredEchoFraction = 0.6`).
- Departure rupture now slows enemies for 3s and pulls them toward its center (`AbyssalRiftEchoPullForce = 500`), and uses the tinted `ImpBossGroundSlam` explosion instead of the plain ring.

## 0.16.5 - Rift Step cooldown timing; armor VFX cleanup and solid tint

- Version 0.16.5.
- Rift Step cooldown now begins when the skill state ends (after disassemble, teleport, and reassembly), not on initial press. `beginSkillCooldownOnSkillEnd = true`.
- Abyssal Armor VFX clone removes `Point light`, `Distortion`, and `Sparks,Wiggly` children.
- `3DDebris` and `Sparks, Trail` now receive a forced solid skin tint (purple default, white/light blue Abominable), including particle start colours, lifetime colours, trails, and material colours.

## 0.16.4 - Abyssal Armor size, Rift Step ground config and teleport fixes

- Version 0.16.4.
- Abyssal Armor rock VFX is 50% smaller (size base 0.425 + 0.025 per charge; layer step 0.04). It is skin-tinted: purple for default, white/light blue for Abominable.
- Added config `[Tuning] RiftStepAirTeleport` (default `false`). When false, Rift Step nodes only snap to valid ground surfaces; air targets are rejected/kept at the last valid point. Set true to allow air targets.
- Rift Step now locks rotation while disassembling/reassembling (placement still allows aim rotation).
- Gravity now works during the teleport channel; only horizontal velocity is locked.
- Teleport places the body with 0.35m ground clearance (`AbyssalRiftGroundClearance`) and rejects non-ground/steep surfaces by default to reduce falling through the floor.

## 0.16.3 - ShrineUseEffect for Rift Step mark preview

- Version 0.16.3.
- Rift Step mark preview and release node now use `RoR2/Base/Common/VFX/ShrineUseEffect.prefab` instead of `VagrantNovaAreaIndicator`. Clones have `ShakeEmitter` and audio removed, are skin-tinted, and the held preview loops.

## 0.16.2 - Rift Step hold-to-aim, longer channel, bigger AoE and slow

- Version 0.16.2.
- Rift Step now holds to place a visible indicator node at the 3D aim point (world surfaces and air/above points up to 60m), and releases to cast. Auto-casts after 5s hold.
- Rift Step radius increased from 5m to **8m**. Disassemble 0.9s, hidden transition gap 0.2s, reassemble 1.1s (about 2.2s total).
- Rift Step arrival explosion is now centered on Terminus's body core instead of the ground. Damage still triggers at reassembly after the teleport, not at node placement.
- Rift Step arrival now slows enemies for 3s. Crush shockwaves also slow via `AxeSlamHit`.
- Crush details moved from Rift Step's base description into the Crush talent description.
- Fixed compile by adding `R2API` using for `AddModdedDamageType` in `TerminusShockwaveSequence`.

## 0.16.1 - Reanimate temporary Abyssal Empowering; dismissal explosion scales with empowered time

- Version 0.16.1.
- Reanimate now grants **8s of temporary Abyssal Empowering** after refilling Abyssal Energy. It is not saved to the master permanently, ends at 8s or when Abyssal Energy reaches 0 (earlier if drained), and does not overwrite an already active permanent Abyssal Empowering.
- Ending Abyssal Empowering explosion now scales with time spent empowered: base 500% damage / 7m radius, up to **+50%** (750% / 10.5m) after 30s. Effect scale matches radius growth.

## 0.16.0 - Rift Step replaces Boulder Roll; aura, armor, energy and fault-line tuning

- Version 0.16.0.
- Replaced Boulder Roll with **Rift Step**: marks a ground node where the player aims, plays reversed `UltExplode` (`UltExplodeReverse`) to disassemble, teleports to the node, then plays forward `UltExplode` and deals 250% damage in 5m (scaled). With Crush, arrival becomes a 12m Crush slam with pull, stun, and two shockwaves. While empowered, leaves a 125% departure echo in a 5m area. The asset bundle now includes the `UltExplodeReverse` animator state.
- Removed Boulder Roll state and its utility loadout entry.
- Abyssal Empowering energy gain raised from +25% to +50%.
- Abyssal Empowering aura now refreshes every 0.9s at 0.55x size and follows the body.
- Fault line sound is truly cleared before `EffectDef` creation (`spawnSoundEventName`); its effect key now uses `TitanFistEffect`.
- Ending Abyssal Empowering no longer spawns Heretic pulses; only the final tinted `ImpBossGroundSlam` explosion plays.

## 0.15.12 - New abyssal VFX, variant descriptions and keyword fixes

- Version 0.15.12.
- Shatterfall fault-line segments now use `RoR2/Base/Titan/TitanFistEffect.prefab` (shakes and sound stripped, scaled 0.6x) instead of `ClayShockwaveEffect`.
- Abyssal Armor now shows attached `RoR2/Base/Titan/TitanRechargeRocksEffect.prefab` layers while Undying holds Calamity Charges. Higher charge stacks add more layers (1 to 4) and slightly larger rings; skin-tinted and stripped of shakes/auto-detach.
- Ending Abyssal Empowering explosion now uses `RoR2/Base/ImpBoss/ImpBossGroundSlam.prefab` (skin-tinted, sound cleared, 0.7x).
- Abyssal Empowering aura now uses a clone of `RoR2/DLC1/ExtraLifeVoid/VoidRezEffect.prefab` with `Sphere`, `TextCamScaler`, `WingEffect`, and `Goo, Medium` children removed and all `ShakeEmitter` components removed; skin-tinted and spawned every 2.2s.
- Fixed transformed skill keyword tokens: they now use the localized `TokenPrefix` instead of bare `KEYWORD_*` strings, fixing raw token text such as `KEYWORD_ABYSSAL_EMPOWERING` and `KEYWORD_SIPHON`.
- `KEYWORD_ABYSSAL_EMPOWERING` now appears only on the base Abyssal Ritual skill, not on every Abyssal skill variant. Variant descriptions now state only what the variant adds or changes.
- Abyssal Massacre Axe keeps localized Fleeting and Grounding keywords; Abyssal Energy keyword description no longer mentions Oathbound Counter; fixed +25% energy gain text.

## 0.15.11 - Fix effect addressable keys

- Version 0.15.11.
- Corrected effect keys to match the 1.5.0 prefab paths: `RoR2/Base/Heretic/HereticSpawnEffect.prefab` for the ritual, `RoR2/Base/Common/VoidFogMildEffect.prefab` for the aura, `RoR2/Base/ImpBoss/ImpVoidspikeExplosion.prefab` for the Secondary burst, and `RoR2/Base/Common/VoidDeathBombExplosion.prefab` as the ritual fallback.

## 0.15.10 - Heretic spawn effect for Abyssal Ritual

- Version 0.15.10.
- Abyssal Ritual pulse VFX now uses `RoR2/Base/Characters/Heretic/HereticSpawnEffect.prefab` (fallback `VoidDeathBombExplosion`) instead of the loader slam effect.

## 0.15.9 - Abyssal Ritual risk/explosion, tinted VFX, walking anim and aim fixes

- Version 0.15.9.
- Abyssal Ritual pulses no longer deal damage. The pulse VFX now uses tinted `VoidDeathBombExplosion` (purple default, white/light blue Abominable) instead of `LoaderGroundSlam`.
- Ending Abyssal Empowering now uses `HookedPull` for the channel and `UltExplode` for the finish. Added a new `HookedPull` animator state to the asset bundle.
- Ending Abyssal Empowering now carries risk: Terminus takes 50% more damage during the ending channel, then erupts in an abyssal explosion for 500% damage in 7m (smaller and weaker than Reanimate).
- Empowered Shatterfall slam and aftershock `LoaderGroundSlam` VFX are tinted purple for default skin and white/light blue for Abominable. Melee axe impact VFX are also skin-tinted.
- Empowered axe beam now spawns from the axe hand (`SwingRight`, fallback `r_hand`) instead of above the body core. Beam ghost root/Base offsets are zeroed so the visual starts at the projectile origin.
- Walking blend fix: `MoveX`/`MoveY` are now driven directly by `TerminusMainState` instead of relying only on `TerminusCameraFacing.LateUpdate`. Logs showed `MoveX=0 moveY=0` while `inputMove` was nonzero.
- Shatterfall snaps body facing to aim during landing recovery so the end view direction lines up with aim.

## 0.15.8 - Ritual pulse damage, ending animation, better beam aim, aftershock echo

- Version 0.15.8.
- Abyssal Ritual now deals damage with each AOE pulse: 40% damage in a 4.5m scaled radius, 0.3 proc, every 0.55s.
- Ending Abyssal Empowering now uses a different animation: `UltAssemble` for the first 1.8s, then `UltExplode` for the finish, instead of `Kneel`.
- Fixed ritual rejection cleanup: pressing the ritual without full Abyssal Energy no longer plays the siphon-end sound or clears the animation. `IsChanneling` now requires a valid start. Added an interruption log and capped upward velocity during the channel so cast/jump momentum cannot lift Terminus.
- Empowered axe beam now aims from its own spawn point to the same crosshair hit point as the melee swing, instead of reusing a direction calculated from a different origin.
- Replaced the empowered Shatterfall delayed line repeat with a radial abyssal aftershock shockwave (1.15x slam radius, 50% damage). Base Shatterfall still has its normal forward fault line.

## 0.15.7 - Abyssal Ritual pulses AOE VFX instead of a ground decal

- Version 0.15.7.
- Abyssal Ritual no longer spawns a flat ground decal. It now pulses a purple-tinted `LoaderGroundSlam` AOE shockwave around Terminus every 0.55s while channeling.

## 0.15.6 - Lower Abyssal beam to 250% damage

- Version 0.15.6.
- Abyssal axe beam damage lowered from 300% to **250%** (`AbyssalAxeBeamDamageCoefficient = 2.5`). The empowered axe swing still hits with both the melee swipe and the beam projectile.

## 0.15.5 - Expose Abyssal skill transforms to SubSkillsDisplay

- Version 0.15.5.
- Added `primarySkillOverrides`, `secondarySkillOverrides`, `utilitySkillOverrides`, and `specialSkillOverrides` fields on `TerminusAbyssalEmpowering` and populated them with the transformed SkillDefs. `SubSkillsDisplay` reads these body-component fields and now lists the Abyssal transformed skills in its character-select Extra Skills tab and pause-menu Abilities panel.

## 0.15.4 - Skill transforms, beam grounding, visible Secondary burst and fault-line echo

- Version 0.15.4.
- Added Abyssal skill transforms: while Abyssal Empowering is active, each slot shows an empowered skill name, description, and keyword set (`Abyssal Massacre Axe`, `Abyssal Seismic Cleave`, `Abyssal Calamity Bullet`, `Abyssal Calamity Blast`, `Abyssal Shatterfall`, `Abyssal Boulder Roll`, and `Abyssal Dismissal`). Stock and recharge progress are preserved across the transform.
- Added the `Abyssal Burst` keyword.
- Abyssal beam hits now apply Grounding, so empowered Primary still grounds enemies at beam range.
- Replaced the missing DLC1 void effects with base-game prefabs: `VoidFogMildEffect` tinted purple for the Abyssal aura, `VagrantNovaAreaIndicator` (fallback `BrotherRing`) tinted purple for the ritual ground circle, `ImpVoidspikeExplosion` tinted purple for a distinct Secondary burst, and tinted `ClayShockwaveEffect` for the delayed fault-line echo.
- Secondary burst now launches from the hit position with a distinct purple void explosion and logs its radius and hit count.
- Delayed fault-line echoes now spawn visible fault-line segments along the whole line and log hits.
- Abyssal Ritual no longer cancels from movement or sprinting (`canceledFromSprinting = false`), and clears sprinting while channeling.
- Stopping Abyssal Empowering reuses the same `Kneel` animation.

## 0.15.3 - Use Paladin Evis beam ghost, longer dark ritual with void decal/aura

- Version 0.15.3.
- Abyssal beam now uses the same ghost setup as Paladin: `RoR2/Base/Merc/EvisProjectileGhost.prefab` clone, `matLunarWispBombTrail`, and `Base` scale `(2, 1, 4)`, keeping the FMJ-based projectile body and `(6, 3, 2)` root scale.
- Abyssal Ritual duration raised from 1.5s to **2.5s**.
- Ritual now spawns a dark void ground decal (`VoidJailerAreaIndicator`, fallback `RaidVoidDecal`) scaled 2.5x size during the channel.
- Abyssal Empowering aura no longer uses the Siphon/LunarGolem shield charge. It uses the void elite `VoidAffixEffect` tinted purple (fallback `VoidSurvivorCorruptionDamageEffect`).

## 0.15.2 - Fix Abyssal beam and echo crashes; add aura; Secondary burst

- Version 0.15.2.
- Fixed `CharacterBody.transform` field access in `Projectiles.FireAbyssalBeam` and `TerminusDelayedBlast.FixedUpdate`. Massacre Axe beam projectiles and Seismic Cleave/Shatterfall echo hits now spawn without spamming `FieldAccessException`.
- Added a purple abyssal aura around Terminus while Abyssal Empowering is active.
- Replaced the Secondary pull with an abyssal burst: empowered Calamity Bullet/Blast hits explode for 150% damage in a 4m scaled radius (`AbyssalSecondaryBurstRadius`, `AbyssalSecondaryBurstDamageCoefficient`, `AbyssalSecondaryBurstProcCoefficient`).
- Removed `AbyssalSecondaryPullRadius` and `AbyssalSecondaryPullForce`.

## 0.15.1 - Fix Abyssal beam startup crash

- Version 0.15.1.
- Replaced `DamageTypeCombo.GenericPrimary` with an explicit `new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Primary)` in `Projectiles.Init`. The publicized static field threw `FieldAccessException` at plugin startup.

## 0.15.0 - Abyssal Ritual and Abyssal Empowering replace Oathbound Counter

- Version 0.15.0.
- Replaced Oathbound Counter (alternate Special) with **Abyssal Ritual**. It is one selectable skill, like PaladinMod's buff-driven blessed state; no hidden skill swap.
- At full Abyssal Energy, pressing Special starts a fixed 1.5s kneeling channel: immobile, no turning or attacks, 50% damage reduction, no stun or knockback, and no cancel except death. On completion, grants **Abyssal Empowering**.
- Pressing Special while empowered runs the same 1.5s ritual and ends Abyssal Empowering. No cooldown. The state is saved on the master as `abyssalEmpowering`.
- Abyssal Empowering seals all ability healing through `TerminusHealth.HealAmount`.
- Ability hit energy gain is +25% while empowered.
- Axe swings (Massacre Axe and Seismic Cleave) fire a Paladin-style FMJ beam projectile at 300% damage and 160 m/s.
- Calamity Bullet/Blast hits pull nearby enemies toward the hit point (6m × size, 500 force).
- Seismic Cleave slam echoes after 0.35s for 50% damage and a second shockwave.
- Shatterfall fault line repeats after 0.45s at 50% damage; Crush slam echoes at 50% damage with stun/pull.
- While empowered, Abyssal Energy drains 10/s. At 0 energy, ramping true damage starts at 2% effective max health/s and grows by 1.5%/s each second, ticking every 0.5s. It hits shields before health, including Transcendence shields.
- New `TerminusAbyssalEmpowering`, `AbyssalRitual`, and `TerminusDelayedBlast` components. Added `NetServerActions` kind 11 for delayed echoes and kind 10 for toggling the buff from clients.
- New `AbyssalEmpowering` buff and keyword. Old Oathbound Counter state and tuning remain dormant; its skill def is no longer registered.

## 0.14.7 - Shatterfall no longer heals on hit; Abyssal Energy naming; skill-def helpers

- Version 0.14.7.
- Removed Shatterfall slam and fault-line healing from `NetServerActions`.
- Deleted `ShatterfallHealFractionPerHit` and `ShatterfallHealHitCap`.
- Shatterfall hits still restore Apoptosis and the 2% Abyssal Energy hit refund, but heal nothing.
- Renamed the energy meter component to `TerminusAbyssalEnergyMeter` and the saved meter field to `abyssalEnergy`. There is no meter named "eruption meter"; eruption hits only refund Abyssal Energy through the normal hit rule.
- Added skill-def helpers in `TerminusSurvivor`: `CreatePrimarySkill`, `CreateSecondarySkill`, `CreateUtilitySkill`, `CreateSpecialSkill`, `CreateTalentSkill`, `Keywords`, `KeywordsWithBuiltIns`, and `RegisterSkills`.
- `InitializeSkills` now sets common sprint, cooldown, stock, keyword, slot, and skill-family rules in one place per skill type.

## 0.14.6 - Ability hits refund percentage-based Abyssal Energy; refill delay; Shatterfall charges removed

- Version 0.14.6.
- Every ability hit now restores a percentage of max Abyssal Energy. Added `AbyssalEnergyHitRefundFraction = 0.02` (2% of max energy per hit).
- Calamity Bullet direct hits now restore `BlastMeterRefundFraction = 0.08` of max energy instead of flat 8 points, plus the 2% hit refund. Bonus Special stock now scales both refunds.
- Oathbound Counter and Boulder Roll hits restore energy through the same hit refund. Shatterfall slam, fault-line, Oath counter, Oath Crush pulses, Reanimate eruption, and Boulder Roll hits also refund energy.
- Added shared helper `TerminusAbyssalEnergyMeter.RefundHitEnergy(body, hits, extraFraction)` for all hit refunds (renamed from Siphon meter in 0.14.7).
- Passive Abyssal Energy refill now waits `SiphonRefillDelay = 0.5s` after Power Siphon or Oathbound Counter stops draining.
- Removed Calamity Charge gain from Shatterfall slam and fault-line hits. Deleted `ShatterfallChargeFractionPerHit` and `ShatterfallChargeHitsPerCastCap`.
- Updated ability and passive tooltips, keywords, and README.

## 0.14.5 - Undying strengthens Abyssal Energy skills; clearer wording

- Version 0.14.5.
- Renamed the Undying tuning keys to `UndyingAbyssalChargeGainMultiplier`, `UndyingAbyssalDrainMultiplier`, and `UndyingAbyssalRefillMultiplierPerCharge`.
- Undying now improves both Abyssal Energy skills, not only Power Siphon: Power Siphon absorbs and Oathbound Counter per-second ticks both get +50% Calamity Charge. Both Special skills get -20% Abyssal Energy drain, and refill gets +10% per effective held charge.
- Rewrote the Undying talent text, Abyssal Armor keyword, and README to say Abyssal Energy skills instead of only Siphon.

## 0.14.4 - Overhaul Apoptosis hit and kill tuning; base hit gain for all talents

- Version 0.14.4.
- Renamed hit tuning to `ApoptosisHitGain = 0.65` raw per hit. All talents now use this base passive hit gain.
- Seething Rage doubles hit gain with `SeethingRageHitGainMultiplier = 2` instead of a separate hit value.
- Overhauled kill tuning: `ApoptosisKillGain = 2` raw normal kill, `ApoptosisEliteKillMultiplier = 3` (6 raw), and `ApoptosisBossKillMultiplier = 10` (20 raw). Kills give less than before for every talent.
- Removed `SeethingRageHitGain`, `ApoptosisNonSeethingHitGainFraction`, `SeethingRageKillGainMultiplier`, and the old per-enemy kill tuning keys.
- Increased `ApoptosisLevelGainFalloff` from 0.05 to **0.1** so Apoptosis gain falls faster as level rises.
- Eruption hit seeding still uses the flat `EruptionApoptosisGainPerHit = 0.5` and does not double from the Seething hit multiplier.

## 0.14.3 - All talents gain Apoptosis from hits; balance hit and kill gain

- Version 0.14.3.
- `TerminusApoptosis.AddFromHit` no longer requires Seething Rage. Every talent builds Apoptosis from hits.
- Seething Rage hit gain stays `SeethingRageHitGain = 1.5` raw per hit. Other talents gain `ApoptosisNonSeethingHitGainFraction = 0.25` of that (`0.375` raw, `0.1875` effective at level 1 before level falloff).
- Seething Rage kill bonus is not removed. It keeps kills and assists at `SeethingRageKillGainMultiplier = 0.75` because hits also charge it. Other talents keep full kill gain.
- Eruption hit seeding remains Seething Rage only.
- Updated Apoptosis passive and keyword text.

## 0.14.2 - Shatterfall Apex timing at 75% of rising height

- Version 0.14.2.
- Shatterfall flow is now `PreJump` → `Roll` (`upstate`) → `Apex` → `Slam` (`downstate`) → `FallLand`.
- Apex starts at **75% of rising height** (vertical speed `v0 * sqrt(0.25) = 0.5 * v0`) and lasts to the peak. At vertical speed 0 or below, it switches to Slam for the fall.
- Replaced `ShatterfallApexEntrySpeed`/`ShatterfallApexSpinDuration` with `ShatterfallApexStartHeightFraction = 0.75`.
- Kept the short 0.03s Apex crossfade so the spin is visible.

## 0.14.1 - Shatterfall apex spin plays in full

- Version 0.14.1.
- Shatterfall now enters the `Apex` animation below 12 m/s upward speed and holds it for 0.5s instead of switching at the old narrow -3 to +3 m/s window.
- Shortened the Apex crossfade to 0.03s so the full 360-degree body spin is visible. The body still faces the aim normally; only the existing animation spins.
- Added `ShatterfallApexEntrySpeed` and `ShatterfallApexSpinDuration`.
## 0.14.0 - Siphon Parry removed; Oathbound Counter Special and Boulder Roll Utility

- Version 0.14.0.
- Removed **Siphon Parry** (state, skill def, description, keywords, tuning, parry sync kind 8, `SiphonParryHit` damage type). Power Siphon is the only funnel skill again.
- **Undying Oath** moved from alternate Utility to alternate **Special** and became **Oathbound Counter**. It uses Abyssal Energy instead of a cooldown: needs 20, drains 20/s, and no longer pays Rage health cost. Active Rage boosts counter and slam damage instead.
- Oathbound Counter keeps the 5s kneel, stun/knockback immunity, channel damage reduction, per-second heal, Calamity Charge, grounding pulse, and Oath buff. Each completed second also grants an 8% max-health barrier.
- Enemy hits while kneeling now trigger a **counter shockwave** around the attacker: 150% + 25% per Oath stack, 4m scaled radius, 0.5 proc, 500 force, 0.4s throttle. Each counter adds an Oath stack.
- **Oath stacks are capped at 5.** Extra ticks refresh duration and no longer add stacks, so reapplying Oath cannot exceed 5. At 5 stacks, rising sends an 8m 350% slam instead of only a grounding pulse. Crush still pulses on every threshold and turns the rise into a 12m Crush slam.
- Added **Boulder Roll** alternate Utility: turn into a tinted sphere boulder and roll for up to 2.5s, accelerating 12 to 28 m/s with slow steering. Contact hits each enemy once per roll for 250% + 12% per m/s of current speed with knockback. 8s cooldown.
- With **Crush**, ending Boulder Roll triggers a 12m Crush slam at 1.5x speed-scaled damage with pull, stun, launch, and shockwaves.
- `TerminusSiphonMeter` now supports Oath energy drain separately from Power Siphon's funnel, absorb, and taunt.
