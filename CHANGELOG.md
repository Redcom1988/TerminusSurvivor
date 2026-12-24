# Changelog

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

## 0.13.33 - Fix runtime transform field access exceptions

- Version 0.13.33.
- `TerminusSupernovaProjectile.Update` now uses `((Component)projectileController.ghost).transform` instead of the private `new Transform transform` field on `ProjectileGhostController`. This removes the per-frame `FieldAccessException` and stutter while a Calamity Blast orb is alive.
- `TerminusSiphonMeter.GrantParryBonus` now uses `((Component)body).transform` instead of the private `new Transform transform` field on `CharacterBody`. This fixes the exception on successful parry/absorb and lets the parry sync message send.

## 0.13.32 - Remove camera IL hooks so other camera mods and revive overrides work

- Version 0.13.32.
- Removed `Modules/TerminusCamera.cs` and its `IL.RoR2.CameraModes.CameraModePlayerBasic.UpdateInternal` and `CalculateTargetPivotPosition` hooks.
- Removed the Reanimate `CinematicBoost` camera zoom that conflicted with other camera mods during revive.
- `TerminusSeethingRage` now scales the per-body `CameraTargetParams.cameraParams.data` values (`idealLocalCameraPos` and `pivotVerticalOffset`) directly with Seething Rage size, and restores them when the talent is not active. Camera mods that use `CameraTargetParams` overrides or their own camera mode are no longer patched or multiplied by Terminus.

## 0.13.31 - Fix Seething Rage interaction at large sizes

- Version 0.13.31.
- Hooked `InteractionDriver.FindBestInteractableObject`. The vanilla check runs first. If it finds nothing while Seething Rage is active at large scale, a ground-level overlap around the feet, scaled with body size, finds nearby pickups and low interactables again.
- This covers the high aim-origin overlap issue from the enlarged model without changing interaction for other characters or normal-size checks.

## 0.13.30 - Fix Undying stage conversion timing

- Version 0.13.30.
- Fixed a stage-transition timing gap where Undying Vitality stage stacks could miss the roll if the new body spawned outside the global stage-start hook.
- `TerminusPersistentState` now stores a stage key (`scene:stageClearCount`). `BeginStage` rolls once per stage, and `TerminusUndying.Start`/`OnStageStart` call `EnsureStage` as a fallback.
- Removed the duplicate `RollStageStacks()` call from `TerminusUndying.OnStageStart`. The roll now consumes `undyingStageStacks`, converts 75% to `undyingPermanentStacks`, syncs the buff to the new body, and marks stats dirty so the permanent max health applies.
- Added debug logs for stage roll and new-body restore.

## 0.13.29 - Siphon Parry release bigger, longer, and more visible

- Version 0.13.29.
- Siphon Parry base radius raised from 3.5m to **4.5m**, radius per energy above 20 raised from 0.02m to **0.025m**, and forward offset raised from 1.5m to **2.5m** (all still scale with body size).
- Release VFX now adds a second, smaller blast 0.5x radius in front of the main blast to show the forward reach. Shake radius also scales with the real blast radius.
- At 20 energy the blast extends 7m beyond Terminus before size scaling (about 9.1m at default 1.3x size). At 100 energy with a successful block it reaches about 13m beyond Terminus at default size.

## 0.13.28 - Seismic Cleave heals on every hit; Shatterfall Heavy scaling halved

- Version 0.13.28.
- Seismic Cleave swings now heal **0.5% max health** per enemy hit (capped at 4 hits per swing), less than half of Massacre Axe's 1.5% base heal. Its slam hit heals **3% max health** (capped at 4 hits), double the previous 1.5% slam heal.
- Added `SeismicCleaveSwingHealFractionPerHit = 0.005` and `AxeSlamHealFractionPerHit = 0.03`. `TerminusDamageTypes` now picks the heal by hit type: slam, Seismic Cleave swing, Massacre Axe finisher, or normal axe.
- Halved Shatterfall Heavy scaling: `ShatterfallSpeedDamageCoefficient` 0.3 to **0.15** (+15% damage per m/s of fall speed), and `ShatterfallRadiusPerSpeed` 0.015 to **0.0075** (+0.75% radius per m/s). The 2.5x radius cap now needs 200 m/s of fall speed. Base 500% damage and 4m radius are unchanged.

## 0.13.27 - Secondary renamed to Calamity Bullet and Calamity Blast

- Version 0.13.27.
- Renamed the default Secondary from **Calamity Blast** to **Calamity Bullet**, so players do not expect area damage from a single-target shot.
- Renamed the alternate Secondary from **Calamity Supernova** to **Calamity Blast**, matching its real area explosion.
- Updated the character description, Decimation description, manifest, and README with the new names. Internal class names are unchanged.

## 0.13.26 - Tooltip rewrites, Calamity Blast single-target fix, Shatterfall defaults

- Version 0.13.26.
- Rewrote ability and talent descriptions for clarity: Decimation, Crush, Seething Rage, Undying, Massacre Axe, Seismic Cleave, Calamity Blast, Calamity Supernova, Shatterfall, and Undying Oath. Removed cooldown lines from tooltips.
- Grounding keyword now reads: drags enemies toward the ground for 5s; bosses are pulled down more slowly.
- Removed the Calamity Charges keyword. The phrase now appears directly in ability descriptions.
- Calamity Blast is now truly single-target. `BulletAttack` hit callback returned `true`, which overrode the stopper result and let every shot pierce all enemies and walls. It now stops at the first enemy or world hit. AoE remains only on Calamity Supernova and Decimation's Calamity Blast projectiles.
- Removed Agile from Shatterfall: removed the keyword and `cancelSprintingOnActivation` is now true. Removed `ShatterfallSprintMultiplier`; the old 1.6x sprint bonus is replaced by a default +30% distance (`ShatterfallForwardFactor` 0.845) and +30% height (`ShatterfallHeightFactor` 1.3).

## 0.13.25 - Siphon Parry reworked to Abyssal Energy scaling and charge rewards

- Version 0.13.25.
- Siphon Parry window is now fixed 0.35s; extra Abyssal Energy no longer lengthens it.
- Siphon Parry no longer spends Calamity Charges. Its blast damage and radius scale with Abyssal Energy spent: 150% in 3.5m at 20 energy, +2% damage and +0.02m radius per energy above 20.
- A successful block adds +30% damage and +25% radius to the release. `NetVfxSpawn` kind 8 plus `SiphonParry.NotifyParried()` sync the parry flag to the owner client.
- Life steal was dropped. Instead, a successful parry blast converts damage dealt into Calamity Charges (0.5 charge per 10% level max health damage, capped at +2 per cast). Failed parry gets no bonus and no charge gain from the blast. Absorbed hits still build charges at 2.5x during the window, so the Special feeds Secondary.

## 0.13.24 - Seismic Cleave heals only on slam; Supernova double-cast and size fixes

- Version 0.13.24.
- Seismic Cleave swings 1 and 2 no longer heal. Swing hits carry a new `SeismicSwingHit` marker so `AxeHit` still builds Calamity Charges and Apoptosis but skips healing. Only the slam hit heals 1.5% max health per unique enemy hit (cap 4). This keeps Seismic Cleave from being a direct heal upgrade over Massacre Axe.
- Calamity Supernova now suppresses stock sync during the 0.18s windup and sets Secondary stock to 0 when spending all charges. This fixes two consecutive casts without Decimation.
- Supernova flying orb visual grows +8% per spent charge (`SupernovaChargeGhostScalePerCharge = 0.08`, max 4x). Explosion VFX explicitly keeps `preserveExplosionScale = false` so it scales with blast radius. High charge counts still recover true charges from the damage coefficient for radius.

## 0.13.23 - Slam nerf, Crush damage bonus removed, Supernova spend and scaling fixes

- Version 0.13.23.
- Seismic Cleave slam base damage lowered from 600% to **420%** (`AxeSlamDamageCoefficient = 4.2`). Loaded Heavy fall-speed scaling still applies.
- Removed Crush's +20% damage bonus (`CrushDamageMultiplier` 1.2 to 1.0). Crush keeps its stun/Weaken, pull, launch, and two shockwaves.
- Calamity Supernova now spends all server charges with `SendSpendAllCharges` instead of `SendConsumeCharge`, which clamped at `MaxCharges + 8`. High charge stacks no longer leave leftover charges or allow an immediate second cast. Without Decimation it still fires exactly one orb.
- Supernova projectile recovers the true charge count from its damage coefficient when `comboNumber`'s 5 charge bits are insufficient, so blast radius scales even on very high charge stacks. Impact damage already comes from the same coefficient.

## 0.13.22 - Slam AoE fires on landing

- Version 0.13.22.
- Seismic Cleave slam no longer fires its AoE at the apex. The shared downward impulse still starts at the apex, but the AoE, impact effect, and sound now fire in `Land()` on ground contact, or via the time fail-safe if terrain blocks the descent. Landing detection no longer depends on the hit having fired.

## 0.13.21 - Oath stack effects inactive while kneeling

- Version 0.13.21.
- Oath stack +8% damage and +5% damage reduction per stack no longer apply while Terminus is kneeling in Undying Oath. They activate after rising and last for the buff duration. This prevents the lingering stacks from offsetting the shrinking channel damage reduction.

## 0.13.20 - Oath channel protection drops per threshold

- Version 0.13.20.
- Undying Oath kneeling damage reduction now starts at 50% and drops 8% per Oath stack reached during the channel, down to a minimum of 10%. Going for higher stacks is riskier.

## 0.13.19 - Shared apex downward impulse, airborne slam hit

- Version 0.13.19.
- Added shared `AxeSlamDownImpulse = 8` m/s downward velocity kick applied once at the apex. Both Shatterfall and Seismic Cleave use it. It is a small kick, not a huge downward snap.
- Seismic Cleave slam now triggers its AoE while airborne at the apex downward impulse, projected to the ground point below by raycast. It no longer waits for ground contact, so ledges and edges cannot swallow the hit. `DoSlamHit` is guarded to fire once.
- Slam animation plays Apex before the apex and Slam at the apex; after the air hit, 60 fall gravity brings Terminus down and landing starts the 0.45s recovery. Existing time fail-safes still end the state.

## 0.13.18 - Oath stacks refresh duration and use skill icon; slam landing log

- Version 0.13.18.
- Each new Oath stack now calls `SetTimedBuffDurationIfPresent(Oath, duration, true)` after `AddTimedBuff`, refreshing all existing stacks to the new full duration.
- Oath kill extension now uses `SetTimedBuffDurationIfPresent` instead of `AddTimedBuff`, so kills extend duration without adding extra stacks.
- Oath buff icon explicitly copies the Undying Oath skill icon (Shatterfall sprite) after skill setup.
- Seismic Cleave logs `movedXZ`, `deltaY`, and `maxFall` at landing so the jump distance and Heavy fall speed can be verified in the log.

## 0.13.17 - Oath kneel keeps gravity

- Version 0.13.17.
- Undying Oath root in `TerminusMainState.HandleMovements` now zeroes only horizontal X/Z velocity instead of all velocity. Vertical velocity and gravity still apply while kneeling, so casting Oath in midair falls normally. Existing horizontal momentum is still stopped by design because the kneel roots him in place and blocks knockback.

## 0.13.16 - Slam hop re-applies velocity and ForceUnground every step

- Version 0.13.16.
- Seismic Cleave slam hop now stores its launch horizontal/vertical velocity and re-applies it every FixedUpdate, calling `Motor.ForceUnground()` every rising step. This prevents CharacterMotor ground stick or air control from cancelling the short arc. Gravity is integrated manually (30 rising, 60 falling) and landing waits 0.15s before accepting ground contact, with time fail-safes.
- Heavy impact still uses max fall speed with launch vertical speed as the floor. Check the slam debug log for `impact`, `coefficient`, and `radiusScale`.

## 0.13.15 - Heavy keyword wording and slam scaling fallback

- Version 0.13.15.
- Heavy keyword now reads: "The skill deals more damage and has a bigger radius based on vertical speed."
- Seismic Cleave slam Heavy scaling: impact speed uses the larger of measured max fall speed and launch vertical speed, so the slam always scales with vertical speed even if the arc is cut short. Slam log prints impact, coefficient, and radiusScale.

## 0.13.14 - Sprint is blocked during blast volleys

- Version 0.13.14.
- While Calamity Blast or Calamity Supernova is firing, `TerminusMainState.HandleMovements` clears `isSprinting` after `GenericCharacterMain.HandleMovements` every FixedUpdate. Held sprint input can no longer re-enable sprint mid-volley or interrupt the payload.

## 0.13.13 - Custom Heavy keyword

- Version 0.13.13.
- Added custom `KEYWORD_HEAVY` (Terminus namespace): "Deals more damage and has a bigger radius based on vertical speed." Replaces the vanilla Heavy keyword on Seismic Cleave, Shatterfall, and Crush so the description matches Terminus's own fall-speed scaling.

## 0.13.12 - Slam uses Shatterfall launch and Heavy scaling; axe descriptions

- Version 0.13.12.
- Seismic Cleave slam now uses the same velocity launch method as Shatterfall: set `characterMotor.velocity` upward and forward in BeginSlam, call `Motor.ForceUnground()`, add the extra 30 falling gravity, and land on ground contact. Removes the `SetPosition` parabola that bypassed collision and could push Terminus through the ground.
- Slam is now **Heavy**: base 600% damage plus 0.3 coefficient per m/s of fall speed (no cap), and blast radius grows 1.5% per m/s of fall speed up to 2.5x, then scales by size. Tracks max fall speed during the hop. Added `KEYWORD_HEAVY` to Seismic Cleave.
- Massacre Axe description now says "2 hit combo dealing 320% damage each; finisher is faster and heals more." Seismic Cleave description now lists 320%, 320%, then the leap slam for 600% plus fall-speed bonus in the 4.5m area.

## 0.13.11 - Oath duration scaling, damage buff, Crush threshold pulses and grounding ticks

- Version 0.13.11.
- Undying Oath buff duration now scales with channel length: 4s at 1 segment up to 10s at 5 segments (`UndyingOathMinBuffDuration` / `UndyingOathMaxBuffDuration`). Kills while Oath is active extend duration by 1s, capped at 10s (`UndyingOathKillBuffExtension`).
- Oath stacks now grant +8% damage instead of attack speed, plus 5% damage reduction. Damage bonus is in `damageMultAdd`; the old Fleeting attack-speed exemption was removed.
- Oath stack icon changed from the Undying talent icon to the Shatterfall skill icon (`Ability_Shatterfall.png`).
- Every non-Crush Oath threshold now also grounds enemies within 6m (scaled) for 1.5s.
- With Crush, every Oath threshold triggers an Oath Crush pulse (6m scaled): BlastAttack, two `TerminusShockwaveSequence` shockwaves, stun or Weaken on stun-immune enemies, and 3s slow. Damage scales from 360% at threshold 1 by +0.5x per threshold, max 3x at threshold 5. The rise still triggers the 12m Crush slam.
- Crush description now mentions that stun-immune enemies are Weakened instead.

## 0.13.10 - Longer slam recovery lockout

- Version 0.13.10.
- Seismic Cleave slam recovery lockout raised from 0.18s to **0.45s** (`AxeSlamRecoveryDuration`). The combo resets to swing 1 only after this recovery, so fire_01 cannot start immediately after landing.

## 0.13.9 - Turn animation toggle

- Version 0.13.9.
- Added config toggle `Anim -> TurnAnimations` (default **false**) to control the in-place `turn_com_l90` / `turn_com_r90` turn clips. When false, TurnLeft and TurnRight animator bools stay off. Turn animations are off by default.

## 0.13.8 - Slam hop driven directly through the kinematic motor

- Version 0.13.8.
- Slam hop is now driven by `KinematicCharacterMotor.SetPosition` along a fixed parabola every FixedUpdate, so CharacterMotor air control and ground stick cannot cancel or shrink it.
- Hop distance raised 50% from 3m to **4.5m** (times size, about 5.85m at default size 1.3). New `AxeSlamHopHeight = 2.75m` (times size) gives a clearly visible rise. Air time stays 0.48s.
- Landing snaps to the planned target position, resets velocity and clears the air-control flag. Slam recovery before the combo resets to swing 1 stays 0.18s.

## 0.13.7 - Short descriptions and slam hop physics v2

- Version 0.13.7.
- Trimmed all in-game descriptions (passive, seven abilities, five talents, and keywords) to short Drogoz-style blurbs with only the key numbers. Character select description shortened too.
- Seismic Cleave slam hop now integrates its own arc every physics step: vertical launch at least 10.5 m/s, 30 rising gravity, 60 falling gravity, hang time about 0.6s, and horizontal speed set to cover the full ~3m times size hop over that hang time.
- Hop velocity and `disableAirControlUntilCollision` are re-asserted every FixedUpdate while airborne, so CharacterMotor air control or ground contact cannot kill the jump. Landing happens at hang-time end or after 0.12s if grounded while falling.

## 0.13.6 - Grounding keyword

- Version 0.13.6.
- Added a custom **Grounding** keyword (`KEYWORD_GROUNDING`). It explains the downward pull, 5s Axe/Shatterfall duration, 1.5s Undying Oath pulse duration, 20m x 36m vs 6m areas, 45 m/s normal and 22 m/s boss pull speeds, and size scaling.
- Added Grounding to keyword tokens for Massacre Axe, Seismic Cleave, Shatterfall, Undying Oath, and Crush.
- Removed the repeated grounding explanation from Massacre Axe, Seismic Cleave, Shatterfall, and Fleeting descriptions; the keyword now holds that info. Undying Oath keeps its pulse sentence but also carries the keyword.

## 0.13.5 - Undying Oath 5 segments, lingering Oath buff, distorted Siphon audio

- Version 0.13.5.
- Undying Oath channel extended from 3s to **5s in 5 one-second segments**. Each threshold tick still heals 10% max health and grants 50% of a Calamity Charge immediately; full hold is 50% heal and 250% charge progress.
- Each completed Oath segment also grants one **Oath** stack for 6s. Each stack gives **+8% real attack speed** (exempt from Fleeting conversion, max +40% at 5 stacks) and **5% damage reduction** (max 25%). Oath stacks show as a stacking buff icon.
- Oath audio now uses the Siphon channel activate, loop, and end sounds pitched down 700 cents through a new `OathDistort` Wwise game parameter and RTPC. The axe impact hit sound at rise is removed.
- Rebuilt `TerminusSoundbank.bnk` via WwiseConsole with `OathDistort`; copied to `Assets/Audio`.
- `TerminusHooks` Fleeting conversion now excludes the Oath attack speed bonus (like Seething Rage), and `OnTakeDamage` applies the lingering Oath damage reduction.

## 0.13.4 - Slam hop physics and Oath threshold rewards

- Version 0.13.4.
- Fixed Seismic Cleave slam barely moving. The short hop was being decelerated by CharacterMotor air control toward the live move input. The slam now locks movement input through `TerminusMainState.HandleMovements` while `SeismicCleave.LockMovement` is true and sets `characterMotor.disableAirControlUntilCollision = true` during the hop. Vertical launch is now at least 8.5 m/s and air time is 0.48s, so the ~3m times size hop is visible. Landing and exit reset the air-control flag and velocity.
- Fixed the slam animation getting stuck uphill. Ground contact is only accepted after 0.12s of air time, with a 1.6x air-time fail-safe landing. Recovery always runs and exits to main.
- Undying Oath heal and charge now apply at each completed second while kneeling, not only at the end. New `NetServerActions` kind 8 `OathTick` applies +10% max health and +50% of a Calamity Charge per threshold tick. The rise message (kind 6) now only handles the grounding pulse or Crush slam. The charge bar tick marks match the real reward moments.

## 0.13.3 - Oath rotation lock and faster Seismic Cleave

- Version 0.13.3.
- Undying Oath now locks body rotation while kneeling (`TerminusMainState.HandleMovements` and `TerminusCameraFacing` freeze facing and movement like Reanimate). Camera aim still works, but the body stays fixed until rising.
- Seismic Cleave swing 1 and swing 2 are 15% faster (`SeismicCleaveSwingDurationMultiplier = 0.85`).
- Seismic Cleave slam timings sped up: windup 0.12s to 0.10s, air time 0.5s to 0.40s, recovery 0.25s to 0.18s.
- Test2 log check: the session loaded 0.13.1 and showed only the `CharacterBody.transform` `FieldAccessException` from `NetServerActions.Apply` that 0.13.2 fixed. No other Terminus exceptions appeared. Relaunch the game to load 0.13.2 or newer.

## 0.13.2 - Network apply fix, Oath charge bar, slam hop and sprint fixes

- Version 0.13.2.
- Fixed `NetServerActions.Apply` throwing `FieldAccessException` on `CharacterBody.transform`. This broke every server action in 0.13.1: charge spending for Calamity Blast and Supernova, Undying Oath heal and charge rewards and pulse, Siphon Parry energy spend, and Siphon Parry charge spend. The pulse now reads `body.gameObject.transform.position`.
- Seismic Cleave slam hop distance raised from 2m to 3m (times size, capped by walls and ledges).
- Undying Oath now shows a Drogoz-style charge bar while kneeling, with tick marks at each reward second. The cooldown now starts after the kneel ends (`beginSkillCooldownOnSkillEnd`) instead of on activation.
- Calamity Blast and Calamity Supernova explicitly have `canceledFromSprinting = false` and keep sprint off during the cast, so sprinting cannot cancel a volley or leftover projectiles.
- Oath charge gain remains percentage-based: 50% of a Calamity Charge per completed second knelt.

## 0.13.1 - Siphon Parry energy window and Undying Oath channel

- Version 0.13.1.
- Renamed **Siphon Blast** to **Siphon Parry** (display name, tokens, state class, and tuning keys).
- Siphon Parry now spends all Abyssal Energy on cast (needs 20 meter). The parry window is 0.35s plus 0.005s for each energy point above 20 (0.75s at 100 energy, longer with bonus Special stock), replacing the fixed 0.55s window and the 20-point cost.
- Attacks absorbed during the parry window build Calamity Charges at 2.5x Power Siphon's rate. Each blocked hit adds +30% of a Calamity Charge (`SiphonParryBonusChargeFraction = 0.3`), replacing the one-time +1 charge, so multiple blocked attacks scale.
- Undying still helps Siphon Parry: its +50% Siphon charge gain applies on top of the parry multiplier, and its +10% refill per held charge (plus Special stock refill) shortens the wait to refill energy for the next parry.

- **Undying Oath** reworked into a hold channel. Hold Utility to kneel between 0.5s and 3s; release early to rise, or hold to auto-rise at 3s. Every completed second knelt heals 10% max health and grants 50% of a Calamity Charge on rising (max 3 ticks, 30% heal and 150% charge), using `IsKeyDownAuthority()` for the hold check like Drogoz Salvo. Damage reduction, stun and knockback immunity, grounding pulse, and the Crush upgrade are unchanged. The `ability_kneel` clip now loops while kneeling and the bundle was rebuilt.

## 0.13.0 - Seismic Cleave, Siphon Blast and Undying Oath alternate skills

- Version 0.13.0.
- **Seismic Cleave** alternate Primary: three-hit combo. Same first two swings as Massacre Axe (`fire_01`, `fire_02`). Third press always hops about 2m forward and slams for 600% in a 4.5m radius (scaled by size), no falloff, slows 2s, grounds. Movement is locked during the windup and hop; walls and ledges cap the hop. Reuses the existing Shatterfall `PreJump`/`Roll`/`Apex`/`Slam`/`FallLand` full-body states. Slam hits use `AxeHit` plus new `AxeSlamHit` marker for the slow. Combo resets after landing; no cancel once the hop starts. Same Fleeting rule as Massacre Axe.
- **Siphon Blast** alternate Special: pays 20 Abyssal Energy, raises the funnel for a 0.55s parry window with no drain, blocks frontal ranged attacks and builds charges as normal. A blocked hit adds +1 charge once per cast. At window end, releases a forward-offset sphere blast spending all charges: 150% base in 3.5m, +75% damage and +1m radius per charge, scaled by size, 0.7 proc, `BlastHit` rewards. 7s cooldown. Added meter support for parry windows, drain suppression, and `NetServerActions` kinds 5 (spend meter) and 6 (Oath rise).
- **Undying Oath** alternate Utility: kneel 1.8s (new `ability_kneel` clip split from `stunned` frames 0-84 and wired as FullBody `Kneel`). Rooted, 50% less damage, cannot be stunned or knocked back. On rising: heal 20% max health, gain 1 Calamity Charge, and ground enemies in 6m (scaled) for 1.5s. 10s cooldown. With Crush, the rise becomes a 12m (scaled) damaging slam for 360%, stuns 1.5s (stun-immune get Weaken), slows, and sends two Crush shockwaves.
- AI utility and special drivers no longer require the default skills, so they can use the alternates.
- Rebuilt `terminusassetbundle` with the new kneel clip and animator state.

## 0.12.1 - Decimation double Supernova and viability buff

- Version 0.12.1.
- Decimation now makes Calamity Supernova fire 2 projectiles per cast at 85% damage each, staggered by 0.04 seconds. Replaces the flat +25% damage and +25% radius bonus. Both orbs share the same spent charge count and full charge-scaled radius.
- Decimation Calamity Blast projectiles raised from 85% to 100% damage each (200% total per shot), proc coefficient from 0.3 to 0.4, and blast heal from 0.5% to 0.8%. No DoT added.
- Calamity Supernova uses the same icon asset as Calamity Blast.

## 0.12.0 - Calamity Supernova alternate Secondary, Decimation changes, axe hit shape

- Version 0.12.0.
- New alternate Secondary: **Calamity Supernova**. One big plasma projectile that explodes on enemy or terrain impact. It spends all stored Calamity Charges. Each spent charge adds +90% damage and +1.2m blast radius (base 180% in 3.5m), and the radius also scales with body size. Enemy hits heal 1.2% max health and restore 8 Abyssal Energy once per explosion. 2.5s cooldown, `TerminusSupernovaProjectile` handles radius and colour.
- Decimation no longer applies Blight. The `DecimationBlight` damage marker was renamed `DecimationHit` and only marks the smaller heal fraction. Removed the unused `NetServerActions` Blight case and tuning fields.
- Decimation now also boosts Calamity Supernova: +25% damage and +25% blast radius. Charge gain multiplier still applies to both Secondaries.
- AI secondary driver no longer requires Calamity Blast, so it can use Supernova too.
- Massacre Axe hit area is a 6m front hemisphere around the aim origin (sphere of `AxeRadius`, cut to the front by the aim direction). This replaces the older forward-shifted sphere plus reach multiplier. The rounded shape keeps nearby targets and targets above or under the aim easy to hit, following full 3D aim. Enemies behind the aim direction are not hit.
- Fixed the Seething keyword showing `+0 scale` per Apoptosis percent. Number formatting now uses two decimals, so +0.01 scale displays correctly.

## 0.11.3 - Axe reach, Decimation visual lifetime and Shatterfall scaling

- Version 0.11.3.
- Massacre Axe range raised slightly from 5.5m to 6m so enemies sitting under the outer edge of the Loader swing VFX are hit.
- Decimation projectile uses the Mage plasma-bolt ghost now (no extra Nullifier side particles). All of its particle systems use the full 2.5s projectile lifetime, and the projectile object outlives the explosion timer by 0.25s so the explosion always fires at max range.
- Decimation projectile homing turn rate lowered 33% from 45 to 30.
- Shatterfall leap reach now scales with move speed and leap height scales with jump power, both relative to Terminus base stats and capped at 2x. Aiming at nearby ground still shortens the leap. Size-only jump power is excluded so size is not counted twice.

## 0.11.2 - Decimation speed/colours and podless spawn

- Version 0.11.2.
- Decimation projectile speed raised 80% from 100 m/s to 180 m/s. Gravity, drag, oscillation and homing are disabled so it flies straight. The visible drop was the slow projectile and homing turn, not falling damage.
- Decimation explosion keeps the skin/rage colour: the firing shot stores skin/rage flags in `ProjectileController.combo` and the projectile picks the default purple, white/light-blue Abominable, red Rage, or Abominable Rage explosion.
- Removed the spawn capsule: `preferredPodPrefab` is null and the body uses a short podless `TerminusSpawnState` with hidden invincibility.

## 0.11.1 - Baked model scale, camera, dot crosshair and fitted physical capsule

- Version 0.11.1.
- Rebuilt `mdlTerminus` and `mdlTerminusAbominable` with the final model scale baked in (0.01 Paladins-to-meters × 2.99) instead of multiplying by `ModelScale` at runtime. Display preview scale adjusted to keep its old size.
- ModelBase moved to the body root and the model is centered on the root. The hurtbox fit now reads the main hurtbox from the model's `HurtBoxGroup` (the prefab `CharacterBody.mainHurtBox` is null before Awake).
- The physical `KinematicCharacterMotor` capsule is fitted to the model bounds (height 5.3m, radius 1.3m at default scale, centered on the root) instead of scaling the short Commando capsule by 1.3. `footPosition`, `corePosition`, and the collision capsule now line up with the visible model. `TerminusSizeController` scales the fitted capsule by live `body.currentScale`.
- Camera pivot lift raised from 1.17 to 1.6; pivot scaling now uses `currentScale` only because the model and capsule are centered. The crosshair now sits above the head instead of on his head. `ModelGroundOffset` default is now 0.
- Crosshair changed to the vanilla `Prefabs/Crosshair/SimpleDotCrosshair` dot.
- Rebuilt `terminusassetbundle`.

## 0.11.0 - Decimation projectile AoE and Transcendence support

- Version 0.11.0.
- Decimation Calamity Blast now fires two networked projectiles per shot, built from `MageLightningboltBasic` with `ProjectileImpactExplosion`, like Artificer's Plasma Bolt. Each projectile explodes on enemy or terrain hits, applies `BlastHit` + `DecimationBlight` through its `ProjectileDamage`, and uses a 4m base radius scaled by body size (5.2m at default size, up to 10.4m at max Seething Rage). Projectile speed is 100 m/s and lifetime is 2.5s.
- Fixed Decimation heal using the normal 1.2% Blast fraction from the shared `BlastHit` handler; it now uses 0.5% (`DecimationBlastHealFraction`).
- Decimation charge gain lowered from +100% at 0 charges to +50% at 0 charges, still fading to normal at full charge.
- Transcendence support: when max health is 1 and shields hold the rest of the pool, heals and Rage costs use health + shield as the effective pool. Heals fill health first, then recharge shield. Reanimate heals to 50% of that pool.
- Server-originated Calamity Blast impact sound relay now plays on the owner client as well as observers.

## 0.10.2 - Shatterfall and Crush AoE radius visuals

- Version 0.10.2.
- Shatterfall and Crush now pass the actual slam radius in meters to `LoaderGroundSlam`'s `EffectData.scale` instead of a small size multiplier, so the shockwave ring matches the real AoE. Crush also keeps its close `BrotherSlamImpact` burst.
- Crush delayed shockwaves now spawn the raw `LoaderGroundSlam` prefab at their real wave radius; the old 2x prefab scale and ratio scale made the ring much smaller than the damage area.

## 0.10.1 - Reanimate guard, snapshot sync and meter precision fixes

- Version 0.10.1.
- During Reanimate, the server now rejects outgoing damage from the reanimating player, and `NetServerActions`/`NetVfxSpawn` ignore their messages. This closes the one-way latency gap where an authority client could still land one attack before the Reanimate event arrived.
- `TerminusMainState.OnEnter` no longer calls `RestoreLayers` while Reanimate is active, so a stun ending during Reanimate cannot clear the collapse clip. `HandleMovements` is skipped while reanimating, which stops body turning and input movement during the freeze.
- Assist tracking ignores zero-damage events and dead attackers, and clears at stage start.
- Added `NetPersistentSnapshot`: the server sends the saved Apoptosis, Calamity Charge progress, and Siphon meter to clients when a new body spawns, so the fresh client body does not start with wrong values until the next buff sync.
- Siphon client mirroring keeps the local fractional meter instead of snapping to the integer buff stack.
- Pruned the per-body Calamity Blast audio throttle dictionaries and applied output volume for every local listener in split screen.

## 0.10.0 - Assists, Reanimate interruption/freeze, full persistence, per-body RTPCs

- Version 0.10.0.
- Apoptosis now counts assists: any Terminus that damaged the victim within `ApoptosisAssistWindow` (10s) gets the Apoptosis kill gain if another player or the environment gets the final blow. Undying stacks stay kill-only.
- Reanimate now interrupts active Weapon, Secondary, Utility, and Special states and clears the action lock on the server and on clients. During Reanimate the owner and observers zero movement velocity, and camera-facing/locomotion stop turning or walking the model.
- Persisted the per-stage Reanimate revival counter (`triggersThisStage`) on the character master so a mid-stage body respawn no longer resets it.
- Persisted Calamity Charge progress and the Abyssal Energy meter on the character master so they survive stage body respawns. The stage start roll also resets the Reanimate penalty on master state.
- Death protection now sets a `deathPlaying` flag in `PlayDeath` (cleared by `RestoreLayers`) so an observer whose Death state arrives before the health update cannot have Death overwritten by a late skill exit.
- All Wwise RTPCs (`TerminusScale`, `VerticalMomentum`, `ConsecutiveShot`) are now set on each sound source game object instead of globally. This stops two Terminus bodies on one machine from changing each other's pitch/volume. Fixed the Wwise game parameter typo `VerrticalMomentum` to `VerticalMomentum` and regenerated `TerminusSoundbank.bnk`.
- Calamity Blast fire/impact throttles are now per body, not machine-wide.
- `TerminusMainState.OnEnter` now replays the active skill's animation after `RestoreLayers`, so a skill that survives a stun no longer loses its animation.

## 0.9.0 - Persistent stacks across stages and Calamity Blast audio

- Version 0.9.0.
- Apoptosis and Undying Vitality stacks are now saved on a `TerminusPersistentState` component on the CharacterMaster. RoR2 respawns a new CharacterBody on every stage change, so body fields were lost before. New bodies restore Apoptosis and Undying buffers from the master, and the stage-start roll now reads master state.
- Undying keeps 75% of stage stacks as permanent at a new stage as before; plain permanent and current-stage stacks now survive stage transitions too.
- Calamity Blast fire and impact sounds now have a short per-machine throttle and lower output volume. This stops overlapping volley/Decimation samples from stacking into very loud hits.

## 0.8.6 - Fix doppelganger death pose during Shatterfall

- Version 0.8.6.
- `TerminusModelAnimator.Play` and `PlayAt` now ignore requests when the body is dead. This stops a late Shatterfall or Calamity Blast `OnExit` from clearing the `FullBody, Override` Death clip after a doppelganger dies mid-air. Before, the Utility machine's exit to Idle could override Death and expose the base layer's air state on the corpse.

## 0.8.5 - Fix Fleeting FieldAccessException

- Version 0.8.5.
- Fixed a `FieldAccessException` on `CharacterBody.transform` in `TerminusFleeting.Apply` that broke Shatterfall's landing logic after the 0.8.0 Grounding changes. The origin now uses `source.gameObject.transform.position`.

## 0.8.4 - Remote animation stuck fixes

- Version 0.8.4.
- `TerminusModelAnimator.RestoreLayers` now also clears the `FullBody, Override` layer. This fixes Death, Shatterfall, Reanimate, or stun poses staying on the model for observers after revival or recovery.
- Reanimate now uses `RestoreUpperLayers`, so `UltExplode` can finish through its exit transition instead of being cut off or left active.
- Observers now play Calamity Blast's `Blast` loop, Power Siphon's `QIdle` loop, and Shatterfall's `FallLand` clip. These used to play only on the owner.
- A client-only Reanimate timeline is cancelled if the body truly dies, so it cannot override the death clip.

## 0.8.3 - Debug logging follows config

- Version 0.8.3.
- Footstep debug and per-step log messages now use `Log.Debug("Anim", ...)` and `Log.Debug("Audio", ...)` instead of always-on `Log.Message`.
- The recurring blast origin, Siphon overlay, and scale debug messages now also follow the debug tag config.

## 0.8.2 - Fleeting keyword from EscanorPaladinSkills

- Version 0.8.2.
- Fleeting keyword description now matches HIFUComms-EscanorPaladinSkills: "Attack speed increases skill damage instead, at 66% effectiveness."
- Removed the 60% Torpor slow added in 0.8.1. The drag-to-ground effect stays, and skill descriptions now mention it directly.

## 0.8.1 - Crush damage, faster Calamity Blast, Fleeting keyword

- Version 0.8.1.
- Crush: slam and shockwaves now deal 20% more damage (`CrushDamageMultiplier = 1.2`).
- Calamity Blast: base shot interval lowered from `0.105s` to `0.08s`. The shot interval has a floor of `0.035s`, and effective attack speed for the interval has a floor of `0.75`. Decimation's second-shot stagger now scales down with the shot interval so fast shots cannot overwrite it.
- Renamed the Grounding keyword to Fleeting and merged its description with Fleeting's attack speed-to-damage conversion. Fleeting now also applies Paladin Torpor's 60% attack and movement speed slow for 5s, matching its new description.

## 0.8.0 - Decimation, Shatterfall speed scaling, Grounding and balance pass

- Version 0.8.0.
- Decimation: Calamity Charge gain is doubled (+100%) at 0 charges and fades linearly to normal at full charges. Decimation's blast now resolves its impact point directly and fires a `BlastAttack` there, so the 4m AoE reliably hits nearby enemies and applies Blight.
- Shatterfall: added the vanilla `Heavy` keyword. Damage now scales with fall speed with no cap (`500% + 30% per m/s`, like Loader's Heavy attack scaling). Slam radius grows with fall speed up to 2.5x for both normal and Crush, and Crush shockwaves use the scaled radius. Fault line segments and radius also grow with speed.
- Shatterfall now builds Calamity Charges on enemy hits, capped at 4 hits per cast. Grounding uses a taller capsule area instead of a sphere.
- Grounding reworked to Paladin-style drag: enemies in a 20m wide, 36m tall area (scaled by size) are pulled toward the ground for 5s. Normal enemies fall up to 45 m/s; bosses up to 22 m/s. Description updated.
- Seething Rage armor raised from 0.2 to 0.3 per Apoptosis percent (30 armor at 100%).
- Undying Vitality keeps 75% of stage stacks as permanent at the next stage (was 50%).
- Base kit: jump power now scales with level (`+0.3` per level). Health per level lowered from 48 to 44 and damage per level from 2.4 to 2.2.
- Reanimate Apoptosis stacks persist between stages; description now says so explicitly.

## 0.7.1 - Maintenance

- Version 0.7.1.
- README requirements list now includes R2API DamageType.
- Removed internal deployment notes from older changelog entries.

## 0.7.0 - Hit side effects over vanilla damage packets

- Version 0.7.0.
- Refactored axe, Calamity Blast, and Decimation Blight side effects to R2API modded damage types carried on the vanilla damage packet, the same pattern Cloudburst uses. Removed `NetServerActions` messages for `AxeHit`, `BlastHit`, and `Blight`, so those effects no longer add a separate client-to-server round trip.
- Axe charge, heal, Apoptosis, and Fleeting effects now run server-side from `GlobalEventManager.onServerDamageDealt` with per-swing hit caps. Blast heal, meter refund, and Apoptosis run from the same event. Decimation applies Blight from the damage event per victim.
- Added R2API_DamageType dependency.

## 0.6.20 - Size collision, jump, Seething debuff and networking cleanup

- Version 0.6.20.
- Physical player capsule now scales with `RangeScaleFactor` through `KinematicCharacterMotor.SetCapsuleDimensions` (new `TerminusSizeController`). Terminus can no longer squeeze into gaps narrower than his model.
- Jump power now rises with size: `JumpPowerScalePerSize = 0.25` (+7.5% jump power at base 1.3 size, +40% at max Seething size).
- Lowered Seething Rage speed penalties because max scale is lower: move speed `-0.2%/percent` to `-0.15%/percent` (-15% at 100%), attack speed `-0.25%/percent` to `-0.2%/percent` (-20% at 100%).
- Compacted `NetServerActions` wire format: each message now writes only the fields its kind uses instead of all 10 fields.
- Reanimate already rejects and clears `ExecuteLowHealth` (old guillotine-style execution) in 0.6.19, not just `VoidDeath`.

## 0.6.19 - Reanimate instant-kill fix and teammate safety

- Version 0.6.19.
- Reanimate now also intercepts `VoidDeath` hits. `HealthComponent.TakeDamageProcess` kills on the `VoidDeath` flag even when damage is zero, which bypassed the old revive after the hook zeroed the hit. Intercepted hits now set `rejected` and clear `VoidDeath`, `ExecuteLowHealth`, `Suffocate`, and `Recycled` from the damage type. The invulnerability window during Reanimate rejects hits the same way.
- `TerminusFleeting` now skips bodies on the same team as the source and dead bodies. This stops Shatterfall grounding from pushing teammates down.
- Massacre Axe, Shatterfall, Decimation blast, and the server-side slam/fault-line loops use the explicit `teamComponent` team and skip same-team bodies before friendly-fire checks.

## 0.6.18 - Fix Wwise attenuation on actor-mixer wrapped sounds

- Version 0.6.18.
- Removed the 0.6.17 C# distance fallback. Drogoz, RocketSurvivor, and the rest of the game rely on Wwise attenuation; C# distance scaling is not needed.
- Root cause: five Wwise `TerminusAudioController` actor mixers (`AxeSwing`, `AxeImpact`, `Footsteps`, `Jump`, `Land`) had positioning override enabled but no attenuation reference. Their child sounds had attenuation references, but the parent override discarded them in the generated bank. `ShatterfallImpact` also had no attenuation reference.
- Added the matching attenuation reference to all five actor mixers and to `ShatterfallImpact`, then regenerated `TerminusSoundbank.bnk` with WwiseConsole. Verified the bank now has attenuation IDs on all 5 actor mixers and all sounds.
- C# `TerminusSounds` now only sets output bus volume for config/layered volume and relies on Wwise for range.

## 0.6.17 - Fleeting, Rage cost and client audio fixes

- Version 0.6.17.
- Rage health sacrifice now exits unless the active talent is Seething Rage. Before, any talent at 100% Apoptosis paid health on Primary, Secondary, or Utility.
- Fleeting now writes the `CharacterBody` attack speed and damage backing fields directly and logs the converted values (`[Talents] Fleeting converted...`). This avoids a private property setter silently doing nothing. Fleeting conversion runs after every `RecalculateStats`.
- Added a C# listener-distance volume fallback for every Terminus Wwise one-shot and the Siphon loop. Remote clients that ignore the Wwise attenuation share now still reduce volume to zero at the event max distance (18m to 80m, matching the Wwise project).

## 0.6.16 - Revert pelvis lock target to 0.6.14

- Version 0.6.16.
- Reverted the pelvis lock target back to the 0.6.14 bind-pose forward orientation. The idle-stance target made the player look about 25 degrees right.
- Known side effect in 0.6.14 behavior: `fire_02` and `ability_rmb` turn the head about 40 degrees left. The attack clips authored torso, neck, and head local rotations against the idle stance pelvis, so locking the pelvis to bind forward shifts that upper-body chain left. Fixing it needs matching attack clips authored for bind-forward pelvis or an explicit head/neck aim, not pelvis counter rotation.

## 0.6.15 - Pelvis lock uses idle stance yaw

- Version 0.6.15.
- The pelvis lock now targets the idle stance orientation (model yaw plus the captured idle pelvis offset), not the straight-ahead bind pose. Attack clips were authored relative to the idle stance, so binding the pelvis to zero yaw shifted the torso and head about 45 degrees left in `fire_02` and `ability_rmb`.
- Pelvis lock still runs only while the Gesture layer is active and still has no counter rotation.

## 0.6.14 - Fix pelvis lock rest pose offset

- Version 0.6.14.
- The pelvis lock read the live pelvis rotation in `Awake`, which could already include an animated yaw offset. That made the attack lock aim about 25 degrees to the right.
- The pelvis rest relative rotation is now read from the skinned mesh bind pose, so the lock points at the model forward exactly.

## 0.6.13 - Pelvis lock during attacks

- Version 0.6.13.
- Added a pelvis yaw lock while the Gesture layer is playing an attack. If the player swings while strafing, the pelvis turns to the aim line instead of the sideways locomotion direction. The lock fades in and out and is off during pure locomotion, so strafe clips keep their authored pose.
- No Aim-layer counter rotation is used anywhere.

## 0.6.12 - Restore weapon mount bones in the gesture mask

- Version 0.6.12.
- Restored automatic `WaitLoop -> Return` after the wait loop. The wait-loop hold change was not the cause of the shaft gap.
- Fixed the Gesture upper-body mask to include the full upper-body subtree: `prop1`, `prop2`, `r_wep_*`, axe blur, muzzle, face, and hair bones. The keyword-only mask dropped `prop1` and `prop2`, so the hands animated but the weapon mount and shaft offset did not follow during the swing. Mask now has 139 unique paths.
- Rebuilt the asset bundle. Kept the combo reset when starting Calamity Blast, Power Siphon, or Shatterfall.

## 0.6.11 - Fix axe combo wait loop

- Version 0.6.11.
- `fire_01_waitloop` no longer auto-transitions to `fire_01_return`. The first swing holds the wait pose until the next swing starts `fire_02` or the combo window expires. This keeps the left hand on the upper handle for the `fire_02` start.
- When the combo window expires with no next swing, `TerminusModelAnimator` plays `Return` and resets the combo to `fire_01`.
- Starting Calamity Blast, Power Siphon, or Shatterfall now resets the axe combo to `fire_01`, same as a cancelled swing. Rebuilt the asset bundle.

## 0.6.10 - Restore full swing animation, smoother strafe, fix head tilt

- Version 0.6.10.
- Restored full `fire_01`, `fire_02`, and `ability_rmb` clips on the Gesture layer. The stripped aim variants removed the spine wind-up and broke `fire_02`. The Aim layer now turns off during attacks so the full swing owns the torso and arms.
- Body root now uses `CharacterDirection.forward = flatAim` every `LateUpdate`, snapping to the camera aim even during attack states.
- Smoothed forward/strafe input with a fast exponential blend (rate 14) and smoothed the Aim layer weight instead of toggling it, so quick A/D/S/W taps do not swing through old directions or pop the torso.
- Removed `neck` from the Aim torso mask (now 3 paths: spine, spine1, spine2). The neutral aim pose bent the neck and made the head look left while walking. Rebuilt the asset bundle.
- Removed generated aim-variant clips. Updated `ROR2Resources/playerlook-anim.md`.

## 0.6.9 - Fix torso mask hiding attack animation

- Version 0.6.9.
- Fixed the Aim layer torso mask. `AvatarMask.AddTransformPath(bone, true)` was recursive, so the torso mask included 533 paths with both arms, hands, fingers, and the weapon under spine2. The Aim layer was overriding the whole upper body and hiding Primary and Secondary animations.
- Torso mask now has only 4 paths: spine, spine1, spine2, neck. Upper body mask is built non-recursively with 64 paths. Rebuilt the asset bundle.
- Updated `ROR2Resources/playerlook-anim.md` with the AvatarMask trap and a `transformCount` check.

## 0.6.8 - Aim-relative attack animations

- Version 0.6.8.
- Added aim-relative attack clips: `fire_01_swing_aim`, `fire_01_waitloop_aim`, `fire_01_return_aim`, `fire_02_aim`, `ability_rmb_fire_aim`, and `ability_rmb_return_aim`. Each keeps only shoulder, arm, hand, finger, and weapon curves. Spine, neck, head, hips, and legs are removed so they come from the base and Aim layers.
- The Gesture layer now uses the aim-relative clips. The Aim layer can stay active during Primary and Secondary without hiding the swing: the arms play the attack clip while the chest faces the crosshair. Rebuilt the asset bundle.
- Updated `ROR2Resources/playerlook-anim.md` with the aim-relative clip builder pattern.

## 0.6.7 - Attack facing, cancel window, Siphon taunt and regen pass

- Version 0.6.7.
- Moved facing, MoveX/MoveY, AimX/AimY, and Aim layer weights into a persistent `TerminusCameraFacing` driver. They now update in every state, including Primary, Secondary, Special, and Utility.
- Body root stays on the flat camera aim every frame. During attacks the Aim layer stays on so the chest faces the crosshair while shoulders and arms swing. During pure strafing it stays off so the authored strafe clips play. Aim-layer yaw counters sideways movement only while attacking.
- Massacre Axe cancel moved from a fixed `0.35s` window to `AxeCancelWindowFraction = 0.75` of the current swing duration. Secondary and Special can only cancel late in the swing. A cancelled swing resets the combo to `fire_01`.
- Base regen lowered to `1.5 + 0.25/level` (was `2.5 + 0.5/level`). Vanilla survivors are mostly `1 + 0.2`; only Croco and Loader use `2.5 + 0.5`.
- Power Siphon now taunts nearby enemies in front while raised: 20m radius times size, 75 degree half-angle, refreshed every 0.25s. `BaseAI.ManagedFixedUpdate` now copies the taunt target into `currentEnemy` like TauntAggroFix. Taunted enemies attack Terminus and feed the Siphon.
- Added `ROR2Resources/playerlook-anim.md` with the full body-facing, strafe blend, Aim layer, and gesture exit pattern.

## 0.6.6 - Siphon charge fix, strafe cleanup and loadout scale

- Version 0.6.6.
- Power Siphon charge gain raised about 8x: `SiphonChargeGainMultiplier` from `0.25` to `1`, and `SiphonChargeThresholdFraction` from `0.2` to `0.1`. A hit worth 10% of level max health now gives one charge (1.5 with Undying), instead of one charge per four thresholds.
- Removed the artificial opposite aim twist. Sideways and diagonal strafing now fades out the Aim layer so the authored run clips play as made, with chest and head forward. The body root still faces aim every frame.
- Fixed `Shoot2` having no exit transition in the animator controller. It could hold the gesture layer after the second swing and keep the Aim layer disabled. Rebuilt the asset bundle.
- Apoptosis uses the Reanimate passive/ability icon (`Ability_Reanimate.png`) with no colour tint.
- Loadout select model is 30% smaller than the previous preview scale (2.3 to 1.61).

## 0.6.5 - Strafe aim compensation

- Version 0.6.5.
- The Aim layer now twists the chest and head opposite the sideways run input. Left, right, and diagonal runs keep the upper body on the crosshair while the legs and hips use the authored strafe poses.
- The body root still faces the camera aim, and Shatterfall keeps its 0.6.4 facing fix.

## 0.6.4 - Strafe animation and Shatterfall facing fix

- Version 0.6.4.
- Removed the forced pelvis yaw correction. The bundled Terminus clips already turn hips and legs toward movement while chest and head aim forward. The old correction erased the left, right, and diagonal run poses and twisted the Shatterfall poses.
- Left, right, and diagonal run blends now use the authored strafe poses. The MoveX/MoveY log fields stay in dev builds for checking.

## 0.6.3 - Facing fix, Undying keywords and final balance pass

- Version 0.6.3.
- Shatterfall now faces the leap direction at once and keeps facing the camera aim during the leap and recovery. Sideways or backward movement input no longer makes the model face left.
- Movement now measures strafing from the flat aim direction instead of the turning model base. The model log now shows input move, MoveX, and MoveY for checking left/right run blends.
- Undying uses two keywords: **Abyssal Armor** (held-charge armor and Siphon synergy) and **Undying Vitality** (kill stacks and permanent max health).
- Undying Vitality stack cap raised from 200 (+50% max health) to 500 (+125% max health).
- Final balance pass: no other tuning values changed. Charges, Siphon, Seething Rage, Decimation, Crush, and base stats stay at their 0.6.2 values.

## 0.6.2 - Size, regen, icons and config migration fix

- Version 0.6.2.

- Crush: removed the +20% damage taken effect on Crushed enemies and removed the Crushed debuff. Cooldown refunds still work but are no longer listed on the loadout card.
- Added Fleeting attack speed conversion: attack speed bonuses from items, buffs, and other mods no longer speed up Terminus. They convert into damage at 66% (`FleetingAttackSpeedToDamageFraction`). Seething Rage's attack speed curve stays real attack speed.
- Massacre Axe swing timing now divides by real attack speed. Item attack speed no longer increases swing frequency or healing frequency.
- Base kit: removed armor per Calamity Charge and removed lingering spent-charge armor. Calamity Charges now only fuel Calamity Blast shots.
- Undying rework: held charges grant 8 armor each with beyond-cap diminishing returns. Kills grant Undying stacks (1 normal, 4 elite, 12 boss) worth +0.25% base max health each. At stage start, half of the stage's stacks become permanent run stacks. Stacks persist through Reanimate. Removed move and attack speed per charge.
- Undying Siphon synergy: +50% Siphon charge gain, -20% Siphon drain, and +10% Siphon refill per effective held charge. No Abyssal Energy gain on hits.
- Undying stacks use the vanilla Medkit heal icon; charge armor uses the vanilla white shield icon.
- Decimation rework: 2 hits per shot at 85% each, 0.3 proc, 4m splash, 0.5% heal per hit, +10% charge gain. Each blast applies vanilla Blight for 4s at 0.5 damage multiplier, up to 5 stacks from Terminus. Blight is applied server-side through `NetServerActions`.
- Seething Rage rework: removed Overcharge and low-charge bonuses. Apoptosis 0-100% now gives up to 2.0x body size (on the 30% larger base model), 20 armor, +40% damage, -20% move speed, and -25% attack speed. Rage only triggers at 100% Apoptosis with fixed true self-damage costs (Primary 2.5%, Secondary 1.5%, Utility 3% max health) and does not reduce Apoptosis. Same Reanimate for all talents.
- Updated loadout descriptions, keywords, README content, and config table for the rework.
- Default body size raised 30% (`ModelScale` 2.3 to 2.99). New `RangeScaleFactor` applies the same 1.3x base scale to Axe, Grounding, Shatterfall, Siphon, VFX, footsteps, and camera distance/pivot.
- Seething Rage max body scale lowered from 2.6x to 2.0x so the physical max size with the larger base model stays the same as before. Loadout select preview stays at the original 2.3 scale.
- Melee regen bonus restored: base regen 1.0/0.2 to 2.5/0.5. Base move speed lowered 7 to 6.5.
- Hit area now uses the camera crosshair ray hit point (falls back to aim direction) and full 3D aim. Axe radius stays 5.5m.
- Vanilla icon sprites now load through Addressables at `RoR2Application.onLoad`: `RoR2/Base/Common/texBuffGenericShield.tif` for charge armor and `RoR2/Base/Medkit/texBuffMedkitHealIcon.tif` for Undying health stacks. Added `ROR2Resources/iconref-guide.md`.
- Config metadata fix: upgrades now recognize old defaults from all earlier releases (0.1.0 to 0.6.1), including configs first migrated by 0.6.1. Untouched old defaults move to new values; edited values stay. Unknown old keys still get cleaned. Startup log now shows the previous version, updated count, kept count, and removed key count.

## 0.6.1 - Description and keyword cleanup

- Version 0.6.1.
- Refreshed all loadout descriptions and keywords to match current values: axe aim arc and caps, lingering charge armor, fault-line damage and Shatterfall heal, Blast cooldown/meter refund, Siphon description, Crush radius/no fault line, Decimation charge speed, Reanimate eruption Apoptosis seeding, and Inferno on the Abominable unlock.
- Seething Rage description now starts with `Overcharge. Rage.` and uses three short keywords: Overcharge, Rage, and Seething. Seething holds the per-percent stat scaling. Rage describes sacrificing health for extra ability damage, with higher Overcharge costing more; the sacrifice ignores armor and damage reduction and cannot kill you. Rage Costs and Apoptosis Thresholds are not shown.
- Power Siphon now also feeds on melee and point-blank hits from the front. Those hits still land on Terminus, so Siphon can drain melee damage without blocking it. Ranged attacks in the cone are still blocked.

## 0.6.0 - Unlocks, AI and feel pass

- Version 0.6.0.
- Added unlock conditions: Terminus unlocks for any survivor by charging the Teleporter on stage 3 or later. The Abominable skin unlocks by completing a run as Terminus on Monsoon or higher, Inferno, or any Eclipse tier.
- Added the survivor and Abominable `UnlockableDef` entries, achievement classes, and language tokens.
- AI pass: primary is now melee range (`0-6.5m`), Shatterfall range is `5-22m`, Calamity Blast starts at `5m`, and Power Siphon is a defensive hold when Terminus is below 80% health at `4-25m`.
- Fixed death animation being partly overridden by the Aim, Gesture, or Special layers. Added `TerminusDeathState` so real deaths play the full-body `Death` clip, and death/Reanimate now mute the upper layers until the sequence ends.
- Shatterfall now leaps along the player's aim direction. Fixed the left-side offset caused by using the camera ray origin instead of the player-to-aim-point direction.
- Massacre Axe hit area is now 5.5m and follows full 3D aim, so aiming up hits flying targets. The hit sphere is shifted forward and filtered to the front hemisphere. Swing animation is still horizontal.
- Calamity Charge armor from spent charges now lingers for `ChargeLingerDuration` (4s) after Calamity Blast spends them, and new charges do not reduce lingering armor. Active charge armor shows as a white-shield buff stack using the vanilla `ArmorBoost` icon.
- Added `EruptionApoptosisGainPerHit = 0.5`: with Seething Rage, enemies hit by Reanimate's eruption seed the new Apoptosis bar at a lower rate. The normal post-eruption gain lock still applies.
- Calamity Blast hitbox is now a 0.9m sphere cast (`BlastHitRadius`) with smart collision.
- Grounding radius is now 14m times size for axe hits and at least the same for Shatterfall. Grounded enemies also get a direct downward velocity (45 m/s normal, 22 m/s boss) so they actually drop to the ground.
- Power Siphon: aim direction falls back safely when input aim is zero, minimum absorb range is a flat 3m instead of scaling with body size, and the source check prefers inflictor when attacker is missing.
- Overcharge self-damage multiplier reduced from `3x` to `2.5x`.
- Shatterfall now heals 2% max health per enemy hit across the slam and fault line, capped at 4 hits per cast (`ShatterfallHealFractionPerHit`, `ShatterfallHealHitCap`). Updated the ability description.
- Calamity Blast barrage interval raised from `0.075s` to `0.105s` (+40% between shots, so a full volley takes longer).
- Reanimate delay lowered from `2.5s` to `2s`.
- README: documented unlock conditions and refreshed work-in-progress and known-issues lists.

## 0.5.2 - Config metadata

- Added config metadata (`[Meta] ConfigVersion` and `[TuningDefaults]`). On upgrade, an untouched tuning key takes a changed default, user-edited keys keep their values, unchanged defaults stay as they are, and removed keys are cleaned from the file.
- Configs from 0.5.1 and older migrate once. Keys left at a known 0.5.0 default move to the new default; edited keys and existing 0.5.1 values stay as they are.

## 0.5.1 - Balance and tuning pass

Compared against vanilla survivor kits and RocketSurvivor. Terminus had stacked top-tier health, regen, and armor, an 8m melee hit sphere behind a much smaller swing visual, and talents that paid too much for their cost.

- Base stats: health `180/54` to `160/48` (Loader/Acrid health), regen `2.5/0.5` to `1.0/0.2` (standard survivor regen), armor stays `20`.
- Massacre Axe: hit radius `8m` to `4.5m` to match the swing visual; heal `2%/3%` to `1.5%/2.5%` per hit. Grounding radius for axe hits `12m` to `6.5m`. Shatterfall Grounding now uses the actual slam radius.
- Calamity Blast: cooldown `2s` to `2.5s`; heal `1.5%` to `1.2%` (`0.75%` to `0.6%` with Decimation); Decimation blast damage `150%` to `130%` per hit.
- Shatterfall: cooldown `12s` to `10s`. Removed the unused `ShatterfallStun` config key; only Crush stuns.
- Crush: radius `14m` to `12m`; shockwave damage `50%/35%` to `35%/20%` of slam damage; cooldown refund `0.25s/1s` to `0.2s/0.75s`; damage bonus `25%` to `20%`.
- Power Siphon: drain `22.5/s` to `20/s`; refill `6.25/s` to `7.5/s`.
- Apoptosis: kill gain `3/10/35` to `4/12/45` for normal/elite/boss kills. The global `0.5` gain multiplier and level falloff stay.
- Rage sacrifice is now true self-damage. It bypasses armor, block, friendly-fire scaling, damage reduction, and one-shot protection, and still cannot kill Terminus. The Rage bonus now matches the health actually paid.
- Updated README base kit, ability text, and config defaults.

## 0.5.0 - Multiplayer, balance and feel pass

- Multiplayer damage sync: Massacre Axe and Shatterfall fault line now use `BlastAttack`, so client damage reaches the server.
- Added `NetServerActions` for server-authoritative axe hits, Calamity Blast hits, Shatterfall/Crush effects, and fault line slows: heals, charges, Apoptosis, stun, Weaken, slow, pull, and cooldown reduction.
- Scale sync: clients mirror Apoptosis from the synced buff stack; overcharge decay runs on the server only. Remote body size, ability areas, and VFX scale stay in sync.
- Shatterfall clears `FullBody, Override` on exit, so remote clients cannot stay stuck in the leap/slam pose.
- One-shot VFX now show on the host as well as clients via `TerminusEffects.SpawnNetworked`.
- Audio proximity now uses the Wwise attenuation curves on every event (weapon 55m, ability 55m, Siphon 30m, ultimate 80m, footsteps 18m). Removed the extra code-side listener fade so one-shots and the Siphon loop scale consistently.
- Client Calamity Charge spends now reach the server (`NetServerActions` kind 4); clients mirror charges and Abyssal Energy meter from the synced buff stacks after their optimistic grace window.
- Crush follow-up shockwaves are now server-spawned from `NetServerActions` for client-owned players.
- Clients now run the visual Reanimate timeline (death, bury, assemble, charge, explode) started by a server event.
- Fixed duplicated VFX and sound relays on host and remote state copies. Owner-originated VFX and sounds relay once; server-originated events such as Reanimate and Siphon charge also run on the owner client.
- Remote axe impact, Shatterfall impact, Calamity Blast fire and impact, and Siphon charge sounds are now relayed.
- Reduced all screen-shake amplitudes to 40%.
- Disabled hidden Commando `AimAnimator` components to remove unwanted bobbing.
- Seething Rage tuning is now fully per Apoptosis percent: `SeethingRageArmorPerPercent = 0.25`, `SeethingRageDamagePerPercent = 0.005`, `SeethingRageMoveSpeedPerPercent = -0.004`, `SeethingRageAttackSpeedPerPercent = -0.0045`, `SeethingRageScalePerPercent = 0.022`. At 100% this is +25 armor, +50% damage, -25% move speed, -35% attack speed, and 3.2x size.
- Normalized tuning key names: `...Fraction` for 0-1 values, `...Multiplier` for multiplicative factors, `...PerPercent` for Apoptosis scaling, and `...Points` for Abyssal Energy meter values. Removed eight unused legacy keys. Custom values for renamed keys must be re-entered under the new names.
- Overcharge self-damage now uses a global `OverchargeSelfDamageMultiplier` (default `3x`) for every ability; base fractions remain `0.01` + `0.04`. Rage damage per health is `12`.
- Added `Networking` debug tag and host/client/authority networking logs.
- Updated README config defaults.

## 0.4.4

- Version 0.4.4.
- Kept the 0.4.3 NetVfxSpawn relay-loop fix.
- Lowered the heavy armor footstep sound volume in Wwise and rebuilt `TerminusSoundbank.bnk`; removed the temporary code-side volume multiplier.
- Expanded README to match the Drogoz convention: preview images, full current content, config defaults tables, known issues, license.
- Added repository URL to `manifest.json`.
- Added LICENSE and tightened `.gitignore` for general build, Unity, Wwise, and tool outputs.
- Updated README version and known issues.

## 0.4.3 - Networking fix

- Fixed `NetVfxSpawn` infinite relay loop on the host that caused lag on swing/blast/Siphon and crashes on blast.
- Updated README and removed the stale fixed issues from Known Issues.

## 0.4.2 - Networked VFX and reliability pass

- Added `R2API.Networking` (`NetVfxSpawn`) to replicate axe swing VFX, Calamity Blast muzzle flash and Power Siphon VFX layers to other clients.
- Fixed direct VFX / audio loss on Primary: removed `CharacterBody.transform` shadow-field accesses.
- Fixed always-face-aim: pelvis correction now uses the real Terminus Animator, not the disabled Commando placeholder Animator.
- Crush follow-up shockwave uses `LoaderGroundSlam` at 2x scale; Titan clap prefab needed a missing `EffectComponent`.
- Restored `IgnoresAccessChecksToAttribute` while keeping the build at 0 warnings.
- Manifest and plugin version updated to 0.4.2 with the R2API Networking dependency.

## 0.4.1 - Crush, Siphon and blast VFX polish

- Crush applies vanilla Weaken for 6s to stun-immune enemies and adds the `KEYWORD_WEAK` keyword.
- Crush knocks enemies upward, reduces Shatterfall cooldown by 0.25s per hit and 1s per kill, and has updated descriptions.
- Power Siphon absorb radius changed to 6m and cone half-angle to 50°.
- Power Siphon spawns layered VFX every 0.25s, anchors to the absorb origin with forward/left/down visual offsets, and pushes nearby enemies back once on activation.
- Added a solid yellow Siphon debug orb overlay in `[Debug]` (on by default only in dev builds).
- Blast tracer set to Bandit pistol base, width 2.4, length 9, speed 1600, with width/length scaling from Seething Rage size.
- Blast impact VFX scales near-linearly with Seething Rage size and uses matching skin/Rage colours.
- Reanimate eruption uses tinted default/Abominable and Rage variants.
- Camera pivot now lifts `pivotVerticalOffset` correctly; movement no longer faces sideways input.

## 0.4.0 - Combat, VFX, camera and stability pass

- Added always-face-aim component (`TerminusCameraFacing`) with `alwaysAim` and pelvis yaw correction.
- Reworked Calamity Blast tracer: unique `TerminusBlastMuzzle` ChildLocator entry on `l_finger1`, bullet prefab tracer starting at the finger, bullet ground/collider hits, and impact VFX.
- Blast ground hits no longer grant heal, Apoptosis or Siphon meter.
- Added tinted colour variants for axe swing, blast tracer, blast impact and Siphon: purple default, white/light-blue Abominable, purplish red default + Rage, light red Abominable + Rage.
- Added runtime tint handling for Cloud Remap prefabs, preserving alpha and keeping axe swing shader transparency intact.
- Fixed Shatterfall fault line: denser segments, size and momentum scaling, one damage instance per enemy, larger slow area, stronger visuals, and size-scaled Grounding.
- Fixed camera pivot lift for Terminus's larger model; raised reticle above his body.
- Fixed all compiler warnings.

## 0.3.8 - Tooling, packaging and docs

- Thunderstore zip built automatically on Release (`dist/`), a `-dev` variant with all debug tags on, and `tools/build_all.sh` for both.
- Full BepInEx config for tuning, debug tags, UI and scaling.
- Documentation: README, CHANGELOG, `docs/plan.md`, `docs/PORTING_STATUS.md`, `docs/ANIMATION_BINDINGS.md`.
- Credits for SizeScaler, ZetSizeController and Camera Orbit Adjuster.

## 0.3.7 - VFX and visual polish

- Swing VFX on registered swing bones, plus skin colours: purple default, white Abominable, purplish red and light red with Rage.
- Hand muzzle flash and hand-anchored LineRenderer tracer for the blast, purple or white by skin.
- Shatterfall fault line, Crush slam, Siphon funnel (purple or icy blue), red overcharge aura, footstep dust on contact only, and the landing burst.

## 0.3.6 - Audio

- Wwise project `TerminusSurvivorWWISE`, rendered Paladins clips, and `TerminusSoundbank.bnk` (BKHD v150).
- Sound wiring for axe swings and impacts, blast fire and impact, Siphon raise and loop, Shatterfall, ultimate, jump, land and footsteps.
- Three RTPCs driven from code: `TerminusScale` (pitch by size), `VerticalMomentum` (land and impact volume), `ConsecutiveShot` (blast fire, impact and tail).
- Heavy armor footsteps layered over the walk at larger sizes.

## 0.3.5 - Scaling, camera and hurtboxes

- Seething Rage size through `CharacterBody.desiredScale`/`currentScale`, up to 3.2x at 100% Apoptosis. Overcharge does not grow him.
- Camera via IL patches on `CameraModePlayerBasic` (distance and pivot height), so other camera mods keep working.
- Size-driven `TerminusScale` RTPC (100-400) for Wwise.
- Hurtbox capsules and the main hurtbox follow his size.
- Full item display rule set remapped from Commando's rules.

## 0.3.4 - HUD

- Custom HUD element: curved vertical Siphon bar with a dark background, filling diamond pips drawn bottom to top, a second pip column for high charge caps, and pips that shrink at very high counts.
- Percentage text removed; the pips are the display.
- `UI -> UseHudElement` switches back to buff indicators, and Apoptosis stays a buff either way.
- Config offsets for the whole element, the pips and the text.

## 0.3.3 - Apoptosis and Reanimate

- One buff stack per percent, displayed as a percentage like Hex of Leaping.
- Kill values 3/10/35 (normal/elite/boss), and hits also charge it with Seething Rage.
- Repeatable per stage: each revival divides later gains by `1 + triggers`.
- Level-based falloff and a global gain multiplier (0.5 by default).
- Overcharge up to 150%: eruption damage and radius, Rage damage from sacrificed health, 2.6%/s decay after 4 s without damage.
- Reanimate: 2.5 s death animation, bury, then assemble and charge matched to the clip lengths, then the eruption. It refills Abyssal Energy, ignores its own damage, and blocks movement and abilities while it runs.

## 0.3.2 - Abilities and timing

- Cooldowns: Calamity Blast 2 s, Siphon 1 s after it drops, Shatterfall 12 s.
- Only Shatterfall keeps the Agile keyword; the others cancel sprinting. Sprinting also cancels the Siphon channel (like Drogoz's Salvo).
- One exclusive action at a time: Primary, Secondary and Special block each other. Shatterfall interrupts everything, except the revival. Primary can be cancelled into Secondary or Special after 0.35 s.
- Primary: 1.1 s cadence (the wiki value), 4-hit caps (80% charge, 8% heal, 12% on the finisher), barrier removed, heal in the base kit.
- Secondary: true hitscan from the hand, no inaccuracy, 0.075 s grace, one base shot plus one per charge, 0.125 s between charges, 0.04 s Decimation stagger, 1.5% heal per hit (0.75% with Decimation), 4 m Decimation splash.
- Siphon: 22.5/s drain, 6.25/s refill with no delay, 20% minimum to raise, 0.5 s minimum hold, proportional charge from absorbed damage, absorbs hitscan and explosions from the front, no barrier.
- Shatterfall: fault line by default, big AoE plus two Stone Golem shockwaves with Crush, 3 s slow (Crush adds a stun), fall damage and knockback cancelled, 15% knockback taken normally, 25% momentum carry, sprint bonus, height and AoE scaling with size and vertical momentum.

## 0.3.1 - Animator and combat feel

- Locomotion blend: idle plus all eight run directions, jump/fall/land states with grounded and vertical-speed transitions, turn-in-place states driven by yaw speed.
- Aim layer: nine one-frame aim poses on a torso-only mask (`spine`, `spine1`, `spine2`, `neck`), driven by `AimX`/`AimY`.
- Gesture layer: `fire_01` split at import into `fire_01_swing`, `fire_01_waitloop` and `fire_01_return`; `ability_rmb` split into `ability_rmb_fire` (looping shoot pose) and `ability_rmb_return`, played backwards as the enter.
- Axe combo: `fire_01` → `fire_02` → `fire_01`, with a 2.4 s combo window and a faster, harder-hitting finisher.
- Full-body layer: Shatterfall prejump, leap, apex, slam and land, ultimate assemble/charge/explode, and death.
- Special layer: Siphon intro, idle loop, outro, plus the run and jump set.
- Longer crossfades (`FadeMultiplier` 1.5, 0.1 s controller transitions).
- Footsteps triggered by foot-bone ground contact instead of guessed clip phases.

## 0.3.0

- Custom Siphon and charge HUD (curved bar with filling pips), with a config switch back to buff icons.
- Abominable skin selectable next to the default, with its own model, materials and loadout preview.
- Seething Rage talent: grows with Apoptosis up to 3.2x, trading speed for armor and damage. Stats buffed now that overcharge grants none: +120% damage, -20% move speed, -30% attack speed at 100%.
- Overcharge (up to 150%) only boosts the eruption and fuels Rage: overcharged abilities pay 1-5% max health, converted into a temporary damage bonus.
- Every tuning value is a BepInEx config entry.
- `-p:Dev=true` builds turn all debug logging tags on by default and package as `-dev.zip`.
- Reanimate: 2.5 s delay playing the death animation, then a bury, assemble, charge and explode sequence. Repeatable per stage with slower charging each time, and no abilities while it runs.
- Siphon (Abyssal Energy) absorbs hitscan and explosions from the front, not only projectiles, grants charges but no barrier, and refills without delay. Capacity and recharge scale with Special stock.
- Shatterfall: fault line by default, big AoE with Crush plus two Stone Golem shockwaves, 3 s slow, fall damage cancel, 0.25 s recovery, size-scaled leap height, momentum carry and sprint bonus.
- Calamity Blast: true hitscan, one shot plus one per charge, 0.075 s cadence, no inaccuracy, hand-anchored tracer, 1.5% heal per hit (0.75% with Decimation).
- Grounding keyword replaces Fleeting, and Calamity Charge, Abyssal Energy, Apoptosis, Overcharge and Rage keywords added.
- Credits for SizeScaler, ZetSizeController and Camera Orbit Adjuster.

Known issues: the visible blast tracer may still not start exactly at the muzzle. The bullet origin is logged at the hand, and the tracer is now drawn by us, so this is under investigation.

## 0.2.0

- Ported the Terminus model, full-resolution textures and 69 animation clips to an FBX (`Converted/terminus_unity.fbx`).
- Extracted the Lazarus/Terminus Wwise banks and rendered 35 OGG clips.
- Created the Wwise project `TerminusSurvivorWWISE` and generated `TerminusSoundbank.bnk` (BKHD v150).
- Added `Modules/TerminusSounds.cs` and wired axe, blast, siphon, shatterfall and Reanimate sounds.

## 0.1.0

- First graybox pass of the Terminus design document.
- Base stats, Calamity Charges, Reanimate.
- Massacre Axe, Calamity Blast, Shatterfall, Power Siphon.
- Undying, Crush and Decimation talents.
- Commando placeholder body, buff-icon HUD.
