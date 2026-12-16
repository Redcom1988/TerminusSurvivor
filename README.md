# Terminus Survivor

A work-in-progress fan port of Terminus from Paladins to Risk of Rain 2. It adds Massacre Axe, Calamity Blast, Shatterfall, Power Siphon, Calamity Charges, Reanimate, four talents, the Abominable skin, and Paladins audio.

Terminus is a heavy undead bruiser. His axe builds charges, Calamity Blast spends them, Shatterfall controls space with a fault line, and Power Siphon absorbs ranged damage. Reanimate turns lethal damage into a collapse and eruption when Apoptosis is full.

Third-party asset notices and license information are in `THIRD_PARTY_NOTICES.md`.

## Preview

![Terminus preview 1](https://i.imgur.com/kUOipaG.png)
![Terminus preview 2](https://i.imgur.com/89GspMa.png)

## Requirements

- Risk of Rain 2
- BepInEx
- R2API Core
- R2API Prefab
- R2API Language
- R2API RecalculateStats
- R2API Networking
- R2API Sound

All players in a network session must use the same mod version.

## Current content

- **Version 0.6.1.**
- **Skins.** Default Terminus and Abominable. Abominable has its own model, materials, and loadout preview.
- **Unlocks.** Terminus unlocks for any survivor by charging the Teleporter on stage 3 or later. The Abominable skin unlocks by completing a run as Terminus on Monsoon or higher, Inferno, or any Eclipse tier. All four talents are available once Terminus is unlocked.
- **Base kit.** 160 health (+48 per level), 1 health regen (+0.2), 20 armor, 12 damage (+2.4), 7 m/s move speed, 1 jump.
- **Calamity Charges.** Up to 4 charges by default, more from bonus Secondary stock. Each charge grants 6 armor (8 with Undying). Armor from spent charges lingers for 4 seconds after spending. The active charge armor is shown as a white shield buff stack. Charges past the cap have diminishing returns. Undying also gives 7% move speed and 4% attack speed per charge.
- **Reanimate.** Kills build 4 Apoptosis for normal enemies, 12 for elites, and 45 for bosses. With Seething Rage, hits also build 1.5 Apoptosis. At 100% the next lethal hit is delayed by 2 seconds, then Terminus collapses for 1.8 seconds, charges for 0.7 seconds, erupts for 1500% damage in 15m, heals to 50% health, and gains 2 seconds of invulnerability. Each revival per stage makes later gains slower. It carries between stages. With Seething Rage, enemies hit by the eruption seed the new bar for 0.5 Apoptosis per enemy; normal Apoptosis gain is still locked for 2 seconds after the eruption.
- **Massacre Axe (Primary).** 320% damage in a 5.5m aimable front arc every 1.1 seconds. The hit area follows full 3D aim, so aiming up hits flying targets. The combo finisher is faster. Each swing heals 1.5% max health per unique enemy hit (2.5% on the finisher, capped per swing), builds Calamity Charges, and applies Grounding. 0.1 second feedback delay on the first swing only.
- **Grounding.** Every swing forces flying enemies within 14m (scaled by size) toward the ground. Normal enemies get 1600 downward force plus a 45 m/s downward velocity; bosses get 800 plus 22 m/s. Shatterfall grounds at least 14m times size, or its slam radius if larger. Method inspired by HIFUComms-EscanorPaladinSkills.
- **Fleeting.** Attack speed bonuses from items, buffs, and other mods do not make Terminus swing faster. They convert into damage at 66% effectiveness (`FleetingAttackSpeedToDamageFraction`). Undying's charge attack speed and Seething Rage's attack speed bonus/penalty remain real attack speed. Massacre Axe timing scales with real attack speed, so item attack speed no longer inflates healing frequency.
- **Calamity Blast (Secondary).** True hitscan blast from his left finger with a forgiving 0.9m sphere-cast hitbox. Fires one base shot plus one per stored Calamity Charge, one at a time every 0.105 seconds. 200% damage and 0.7 proc coefficient per shot; Decimation fires 2 weaker 130% blasts with 0.5 proc and 4m splash. 2.5 second cooldown. Direct enemy hits heal 1.2% max health (0.6% with Decimation), restore 8 Abyssal Energy, and charge Apoptosis with Seething Rage. Ground hits only spawn impact VFX. Tracer, muzzle flash, and impact use skin and Rage colour variants and scale with Seething Rage size.
- **Shatterfall (Utility).** Leap along the player's aim direction and slam. Base damage is 500% times (1 + vertical momentum bonus up to 100%), with a body radius of 4m to 6m times size. It slows for 3 seconds, cancels fall damage, has 0.25 seconds of recovery, and has a 10 second cooldown. It heals 2% max health per enemy hit across the slam and fault line, capped at 4 hits per cast. A fault line extends forward with 5 to 8 segments at 3.5m times size spacing. Fault line radius is (4.5m + up to 2m momentum) times size. Fault line damage is 250% to 500% per enemy, applied once per enemy across the whole line, with 3 seconds of slow. Visual segments are `ClayShockwaveEffect` scaled 1.8x times size.
- **Power Siphon (Special).** A meter-driven funnel that absorbs attacks from a frontal cone. Absorb radius is 6m times size and cone half-angle is 50 degrees. Ranged attacks inside the cone are blocked and feed Siphon charge. Melee and point-blank hits still land on Terminus, but if they hit from the front they also feed Siphon charge. On activation it pushes nearby enemies within 3.5m times size away with 900 times size force. VFX layers spawn every 0.25 seconds and last 2.2 seconds. The meter holds 100, drains 20 per second, refills at 7.5 per second, needs 20 to raise, and is locked in for 0.5 seconds. Extra Special stock adds 25 max meter and 25% refill speed per stock. Absorbed damage builds Calamity Charges. Reviving refills it.
- **Talents.** All four options are in one Talent row: Undying, Crush, Decimation, Seething Rage.
- **Undying.** Calamity Charges grant 8 armor each instead of 6. Each charge also grants 7% move speed and 4% attack speed.
- **Crush.** Shatterfall becomes a 12m slam with no fault line. It pulls enemies inward, launches them upward with 900 force, and stuns for 1.5 seconds. Stun-immune enemies get vanilla Weaken for 6 seconds instead. Each hit reduces Shatterfall cooldown by 0.2 seconds; each kill adds another 0.75 seconds. Two `LoaderGroundSlam` shockwaves follow at 0.8x and 0.55x radius, dealing 35% and 20% of the slam damage. The cooldown refund is not shown on the loadout card.
- **Decimation.** Calamity Blast fires 2 weaker blasts per shot at 130% each, staggered by 0.04 seconds, with 4m splash and charge gain multiplied by 1.5.
- **Seething Rage.** Apoptosis grows Terminus up to 3.2x at 100%. Armor and damage increase with Apoptosis while move and attack speed decrease. Ability areas, fault line, Siphon range, tracer and impact VFX scale with size. Overcharge goes up to 150%; overcharged abilities pay health to gain Rage damage.
- **Rage.** The health sacrificed by overcharged abilities adds temporary bonus damage for 2 seconds. Costs are 1% on Primary, 0.6% on Secondary, and 1.2% on Utility, plus extra self-damage up to 4% at 150% overcharge, all multiplied by 2.5. Sacrifice damage is true damage: it ignores armor, block, friendly-fire scaling, damage reduction, and one-shot protection.
- Animated Paladins Terminus model with 69 animation clips and the baked axe.
- Paladins body, head, crystal, and weapon textures.
- All Terminus effects use a Wwise soundbank built from the Paladins banks. Heavy armor footsteps are layered over walking at reduced volume.
- The Siphon meter and Calamity Charges have a custom HUD with a curved bar and filling pips; `UI -> UseHudElement` switches back to buff icons. Apoptosis is shown as a percentage buff.
- Always-face-aim movement with pelvis correction, camera pivot lift for his size, and networked attached VFX through R2API Networking.

## Controls

- Primary: swing the axe.
- Secondary: Calamity Blast.
- Utility: Shatterfall.
- Hold Special: raise Power Siphon while the meter lasts.

## Unlocks

None yet.

## Test commands

No Terminus test commands yet.

## Config defaults

### UI

| Setting | Default |
| --- | --- |
| UseHudElement | true |
| HudOffsetX | 0 |
| HudOffsetY | 0 |
| HudPipOffsetX | 0 |
| HudPipOffsetY | 0 |
| HudTextOffsetX | 0 |
| HudTextOffsetY | 0 |

### Debug

`Debug -> Enabled` is the master switch. Each tag can be turned on separately. In dev builds (`-p:Dev=true`), the master switch and all tags default to true. In normal builds they default to false.

| Setting | Default |
| --- | --- |
| Enabled | false |
| Abilities | false |
| Passive | false |
| Talents | false |
| Anim | false |
| Audio | false |
| Buffs | false |
| Skins | false |
| Model | false |
| General | false |
| SiphonDebugOverlay | false |

`SiphonDebugOverlay` is true by default in dev builds. It draws a solid yellow sphere for the real Siphon absorb area and cone lines for direction.

All tuning values below are in the `[Tuning]` config section. Changes apply on restart. The config also stores `[Meta] ConfigVersion` and a `[TuningDefaults]` baseline. On upgrade, an untouched key takes a changed default, an edited key keeps its value, unchanged defaults stay as they are, and removed keys are cleaned from the file.

### Body and movement

| Setting | Default |
| --- | --- |
| BaseHealth | 160 |
| HealthPerLevel | 48 |
| BaseRegen | 1 |
| RegenPerLevel | 0.2 |
| BaseArmor | 20 |
| BaseDamage | 12 |
| DamagePerLevel | 2.4 |
| BaseMoveSpeed | 7 |
| ModelGroundOffset | -0.2 |
| FootstepContactHeight | 0.15 |
| CameraPivotLift | 0.9 |

### Calamity Charges and Massacre Axe

| Setting | Default |
| --- | --- |
| MaxCharges | 4 |
| ArmorPerCharge | 6 |
| UndyingArmorPerCharge | 8 |
| ChargeLingerDuration | 4s |
| ChargeBeyondCapFactor | 0.4 |
| MoveSpeedPerCharge | 0.07 (7%) |
| AttackSpeedPerCharge | 0.04 (4%) |
| AxeDamageCoefficient | 3.2 (320%) |
| AxeDuration | 1.1s |
| AxeGrace | 0.1s |
| AxeFeedbackDelay | 0.1s |
| ComboFinisherDurationMultiplier | 0.8 |
| ComboFinisherGraceMultiplier | 0.5 |
| SwingVfxRoll | 0 |
| TorsoAimMultiplier | 1 |
| AxeCancelWindow | 0.35s |
| AxeSwingFraction | 0.6 |
| AxeProcCoefficient | 1 |
| AxeRadius | 5.5m (aimable front arc) |
| FleetingRadius | 14m (grounding radius; scales with size) |
| FleetingAttackSpeedToDamageFraction | 0.66 (external attack speed bonus to damage) |
| AxeChargeFractionPerHit | 0.2 (20% of a charge) |
| AxeChargeHitsPerSwingCap | 4 |
| AxeHealFractionPerHit | 0.015 (1.5%) |
| ComboHealFractionPerHit | 0.025 (2.5%) |
| AxeHealHitsPerSwingCap | 4 |

### Calamity Blast

| Setting | Default |
| --- | --- |
| BlastDamageCoefficient | 2.0 (200%) |
| BlastProcCoefficient | 0.7 |
| BlastCooldown | 2.5s |
| BlastSpeed | 400 |
| BlastShakeAmplitude | 0.25 |
| BlastTracerSpeed | 2000 |
| BlastHitRadius | 0.9 (forgiving hitscan sphere) |
| BlastShotInterval | 0.105s (+40% barrage duration) |
| BlastBaseTracers | 1 |
| BlastHealFraction | 0.012 (1.2%) |
| BlastMeterRefundPoints | 8 (meter points) |
| BlastRadius | 2m |
| DecimationTracersPerShot | 2 |
| DecimationTracerProcCoefficient | 0.5 |
| DecimationBlastDamageCoefficient | 1.3 (130%) |
| DecimationBlastHealFraction | 0.006 (0.6%) |
| DecimationBlastRadius | 4m |
| DecimationStagger | 0.04s |
| DecimationChargeGainMultiplier | 1.5 |

### Shatterfall and Crush

| Setting | Default |
| --- | --- |
| ShatterfallDamageCoefficient | 5 (500%) |
| ShatterfallImpactRadius | 4m |
| ShatterfallRecovery | 0.25s |
| ShatterfallForwardFactor | 0.65 |
| ShatterfallSprintMultiplier | 1.6 |
| ShatterfallMomentumCarry | 0.25 |
| ShatterfallMaxHorizontalSpeed | 40 |
| ShatterfallCooldown | 10s |
| ShatterfallLeapDuration | 0.45s |
| ShatterfallHealFractionPerHit | 0.02 (2% max health) |
| ShatterfallHealHitCap | 4 |
| CrushRadius | 12m |
| CrushStun | 1.5s |
| CrushShockwaveProcCoefficient | 0.7 |
| CrushCooldownPerKill | 0.75s |
| CrushCooldownPerHit | 0.2s |
| CrushLaunchForce | 900 |
| CrushWeakenDuration | 6s |

### Power Siphon

| Setting | Default |
| --- | --- |
| SiphonMaxPoints | 100 |
| SiphonDrainPerSecond | 20/s |
| SiphonRefillPerSecond | 7.5/s |
| SiphonRefillMultiplierPerStock | 0.25 (+25% of base refill per extra stock) |
| SiphonRefillDelay | 0s |
| SiphonMinToRaisePoints | 20 (20% of max) |
| SiphonAbsorbRadius | 6m |
| SiphonConeHalfAngle | 50 degrees |
| SiphonActivationPushRadius | 3.5m |
| SiphonActivationPushForce | 900 |
| SiphonChargeThresholdFraction | 0.2 |
| SiphonChargeGainMultiplier | 0.25 (0.25 charge per threshold) |
| SiphonGrantInterval | 0.5s |
| SiphonVfxScaleMultiplier | 2.25 |
| SiphonVfxReferenceScale | 3.2 |
| SiphonVfxForwardOffset | 2m |
| SiphonVfxSideOffset | 0.8m |
| SiphonVfxVerticalOffset | -0.9m |

### Reanimate, Apoptosis, Seething Rage and Rage

| Setting | Default |
| --- | --- |
| ApoptosisPerNormalKill | 4 |
| ApoptosisPerEliteKill | 12 |
| ApoptosisPerBossKill | 45 |
| ApoptosisLevelGainFalloff | 0.05 |
| ApoptosisGainMultiplier | 0.5 |
| PostEruptionGainIgnore | 2s |
| ReanimateDelay | 2s |
| ReanimateAssembleDuration | 1.8s |
| ReanimateChargeDuration | 0.7s |
| ReanimateFadeDuration | 0.3s |
| ReanimateBuryDepth | 2m |
| EruptionDamageCoefficient | 15 (1500%) |
| EruptionRadius | 15m |
| EruptionHealFraction | 0.5 (50%) |
| EruptionApoptosisGainPerHit | 0.5 (Apoptosis points per enemy hit with Seething Rage) |
| EruptionInvulnerability | 2s |
| EruptionOverchargeDamageBonusFraction | 0.5 (+50% at full overcharge) |
| EruptionOverchargeRadiusBonusFraction | 0.5 (+50% radius at full overcharge) |
| SeethingRageScalePerPercent | 0.022 (+2.2 scale, 3.2x at 100%) |
| SeethingRageOverchargeMax | 150 |
| SeethingRageOverchargeDelay | 4s |
| SeethingRageOverchargeDecay | 2.6/s |
| SeethingRageLowMoveSpeedBonusFraction | 0.15 (+15% at 0% Apoptosis) |
| SeethingRageLowAttackSpeedBonusFraction | 0.10 (+10% at 0% Apoptosis) |
| SeethingRageMoveSpeedPerPercent | -0.004 (-0.4% per percent; -25% at 100% with low bonus) |
| SeethingRageAttackSpeedPerPercent | -0.0045 (-0.45% per percent; -35% at 100% with low bonus) |
| SeethingRageArmorPerPercent | 0.25 (+25 armor at 100% Apoptosis) |
| SeethingRageDamagePerPercent | 0.005 (+0.5% damage per percent, +50% at 100%) |
| SeethingRageHitGain | 1.5 |
| OverchargeSelfDamageFraction | 0.01 (1%) |
| OverchargeSelfDamageExtraFraction | 0.04 (4%) |
| OverchargeSelfDamageMultiplier | 2.5 (2.5x all abilities) |
| RageCostPrimary | 1 |
| RageCostSecondary | 0.6 |
| RageCostUtility | 1.2 |
| RageDamageBonusPerFullHealthFraction | 12 (bonus fraction per full-health fraction sacrificed) |
| RageDuration | 2s |
| RageMaxDamageBonusFraction | 2 (+200% cap) |
| TerminusScaleRtpcMin | 100 |
| TerminusScaleRtpcMax | 400 |

## Work in progress

- AI playtest as an ally, enemy master, and doppelganger.
- Two-profile multiplayer verification on the latest build.
- Balance playtest with the 0.5.1 tuning values.
- Better aim-aligned swing and blast gesture animations.
- Alternate skills (Cleaver Combo, Calamity Lance, Grave March, Grave Ward).
- More Paladins value verification.
- In-game verification of the 0.5.2 config metadata migration.

## Known issues

- Swing and blast gesture animations use fixed upper-body clips; aim pitch/yaw correction is not applied.
- Multiplayer networking passes code checks, but still needs a full two-profile playtest on the latest build.
- Unlock achievements and AI drivers compile and register, but have not had an in-game verification pass yet.

## Asset folders

- `Converted/Default/`: default skin blends and previews.
- `Converted/Abominable/`: Abominable skin and weapon blends.
- `Converted/textures/`: extracted Paladins textures.
- `Converted/extract/`: raw UE Viewer exports.
- `TerminusSurvivorUnityProject/`: Unity project and the built `terminusassetbundle`.
- `TerminusSurvivorWWISE/`: Wwise project for the soundbank.
- `Assets/Audio/`: rendered OGG clips and `TerminusSoundbank.bnk`.

## License

The source code in this repository is licensed under the MIT License. See `LICENSE`.

The MIT License covers the source code only. Paladins and all related game assets belong to Hi-Rez Studios. They are used here for personal development only. See `THIRD_PARTY_NOTICES.md`.

## Credits

- Fleeting method adapted from HIFUComms-EscanorPaladinSkills by HIFUComms.
- Camera adjustment pattern adapted from Camera Orbit Adjuster by Turtle.
- Native sizing approach adapted from SizeScaler by Bloonjitsu7 and ZetSizeController by TPDespair.
- Terminus and Paladins assets belong to Hi-Rez Studios.
- Terminus audio was extracted from the Paladins Wwise banks.

This is an unofficial fan project.
