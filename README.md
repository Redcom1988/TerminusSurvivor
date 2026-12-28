# Terminus Survivor

A work-in-progress fan port of Terminus from Paladins to Risk of Rain 2. It adds Massacre Axe, Calamity Bullet, Calamity Blast, Shatterfall, Power Siphon, Calamity Charges, Reanimate, four talents, the Abominable skin, and Paladins audio.

Terminus is a heavy undead bruiser. His axe builds charges, Calamity Bullet spends them, Shatterfall controls space with a fault line, and Power Siphon absorbs ranged damage. Reanimate turns lethal damage into a collapse and eruption when Apoptosis is full.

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
- R2API DamageType
- R2API Sound

All players in a network session must use the same mod version.

## Current content

- **Version 0.16.29.**
- **Skins.** Default Terminus and Abominable. Abominable has its own model, materials, and loadout preview.
- **Unlocks.** Terminus unlocks for any survivor by charging the Teleporter on stage 3 or later. The Abominable skin unlocks by completing a run as Terminus on Monsoon or higher, Inferno, or any Eclipse tier. All four talents are available once Terminus is unlocked.
- **Base kit.** 160 health (+44 per level), 1.5 health regen (+0.25), 20 armor, 12 damage (+2.2), 6.5 m/s move speed, 15 base jump power (+0.3 per level), 1 jump. Default model is 30% larger than the original 2.3 scale, and the 2.99x model scale is baked into the asset bundle. The physical collision capsule is fitted to the actual model bounds and the model is centered on the body root, so the model does not clip through terrain. Ability radii, Fleeting, Siphon, VFX, camera, physical capsule, and jump power follow size. Uses the vanilla `SimpleDotCrosshair` dot crosshair.
- **Calamity Charges.** Up to 4 charges by default, more from bonus Secondary stock. Each charge fuels one extra Calamity Bullet shot, or adds damage and blast radius to Calamity Blast. Base charges give no armor or other stat. Built by Axe hits and Power Siphon absorbs. Charge progress is saved on the character master and carries between stages and body respawns.
- **Abyssal Energy.** Shared meter for Power Siphon and Abyssal Ritual. Holds 100 (+25 max energy and +25% refill speed per extra Special stock). Once no skill is draining it, passive refill starts after a **0.5s delay**. Every ability hit restores **2% of max energy**; Calamity Bullet direct hits add **8% of max energy**. Saved on the character master and survives body respawns.
- **Abyssal Overcharge.** A smaller purple curved bar left of the Abyssal Energy bar (same arc, 0.7x size). It fills only from active energy gains (ability hits and refunds) made while Abyssal Energy is already full and Abyssal Empowering is not active; passive refill and drains never fill it. Overflow energy is converted by `AbyssalOverchargeGainMultiplier = 0.25`, so it takes a long stretch of active combat to fill. With **Power Siphon** equipped, a full bar (100) automatically grants a temporary, non-persistent **Abyssal Empowering** window of **8.33s** while draining the bar by **12%/s**; when the bar reaches 0 (or Abyssal Energy reaches 0), Terminus returns to normal with **no ritual explosion**. With **Abyssal Ritual** equipped, the bar does **not** auto-trigger: it holds until used. At ritual completion, **25%+ Overcharge is consumed** for that ritual-empowered window and grants **Ritual Boons**: at **25%** they give **+10% move speed and +8% damage**, scaling linearly to **+40% move speed and +32% damage at 100%**. Abyssal Energy drain reduction rises linearly from 0% at 25% to **30% lower drain at 100%** (7/s becomes 4.9/s). Below 25% the bar is kept and no bonus applies. The Dismissal explosion keeps its own time scaling and does not get the damage bonus. Partial overcharge is saved on the master. The Reanimate passive shows the combined **Abyssal Overcharge** and **Abyssal Empowering** keyword text. The bonus rules are in the Ritual Boons keyword on Abyssal Ritual. A gold tick on the purple bar marks the 25% Ritual Boons threshold when Abyssal Ritual is equipped. A gold tick on the Abyssal Energy bar marks the 20-energy Power Siphon minimum when Power Siphon is equipped.
- **Reanimate.** Apoptosis is filled by hits, kills, and assists. **Every ability hit builds Apoptosis:** base `ApoptosisHitGain = 0.65` raw per hit (`0.325` after the global 0.5 multiplier at level 1 before level falloff); Seething Rage doubles hit gain. Kills give `ApoptosisKillGain = 2` raw for normal enemies, ×3 for elites (6), and ×10 for bosses (20). Any Terminus who damaged a victim within 10 seconds gets the Apoptosis kill gain as an assist, even if another player or the environment gets the final blow. Each extra level adds **10% level falloff** to all Apoptosis gain, and each revival in the stage makes the next gain slower. At 100% the next lethal hit is delayed by 2 seconds, then Terminus collapses for 1.8 seconds, charges for 0.7 seconds, erupts for 1500% damage in 15m, heals to **50% health** (ignores healing reductions and the HealingDisabled debuff; Abyssal Empowering seal still blocks it), and gains 2 seconds of invulnerability. Apoptosis is saved on the character master and carries between stages and body respawns. Starting Reanimate interrupts active skills and freezes movement on the owner and observers. With Seething Rage, enemies hit by the eruption seed the new bar for 0.5 Apoptosis per enemy; normal Apoptosis gain is still locked for 2 seconds after the eruption.
- **Massacre Axe (Primary).** 320% damage every 1.1 seconds in a 6m front hemisphere around his aim. The rounded 6m reach is generous near the body and above/below, so close targets and targets above or under the aim are easy to hit. It follows the camera crosshair aim point and full 3D aim, so aiming up hits flying targets. Enemies behind the aim direction are not hit. The combo finisher is faster. Secondary or Special can cancel a swing only after 75% of its duration; a cancelled swing resets the combo to the first swing. Each swing heals 1.5% max health per unique enemy hit (2.5% on the finisher, capped per swing), builds Calamity Charges, and applies Fleeting. 0.1 second feedback delay on the first swing only.
- **Seismic Cleave (Alternate Primary).** Three-hit axe combo with the same first two swings and Fleeting rule as Massacre Axe. Swing 1 uses `fire_01`, swing 2 uses `fire_02`, and the third press instantly leaps forward and up using Shatterfall's velocity launch method. At the apex it takes the same downward impulse as Shatterfall (`AxeSlamDownImpulse`, 8 m/s), falls fast, and the slam AoE triggers on ground contact (or the fail-safe before recovery if terrain blocks). **Heavy**: the slam deals 420% damage plus 30% per m/s of fall speed, with no cap, and its 4.5m radius grows with fall speed up to 2.5x (all scaled by size). No falloff, slows 2s, and Grounds. Each enemy hit builds 20% of a Calamity Charge (capped at 4). Swing hits heal 0.5% max health each; slam hits heal 3% max health each (capped at 4 hits per swing). Movement input is locked while slamming. After landing, 0.45s recovery locks out fire_01, then the combo resets to swing 1. Uses the existing Shatterfall full-body clips. Cannot be cancelled once the hop starts.
- **Fleeting.** Attack speed increases skill damage instead, at 66% effectiveness (`FleetingAttackSpeedToDamageFraction`). Attack speed bonuses from items, buffs, and other mods convert into damage instead of making Terminus swing faster. Seething Rage's own attack speed curve remains real attack speed.
- **Heavy.** Custom keyword on Shatterfall, Crush, and Seismic Cleave: deals more damage and has a bigger radius based on vertical speed.
- **Grounding.** A keyword shown on Massacre Axe, Seismic Cleave, Shatterfall, and Crush. It drags enemies toward the ground. Axe hits and Shatterfall Ground for 5s in a tall 20m x 36m area. Normal enemies are pulled down quickly (up to 45 m/s); bosses more slowly (up to 22 m/s). Grounded enemies are unaffected unless they jump or fly. All areas scale with size.
- **Calamity Bullet (Secondary).** Single-target true hitscan bullet from his left finger with a forgiving 0.9m sphere-cast hitbox. The shot stops at the first enemy or wall hit; it never pierces or splashes. Fires one base shot plus one per stored Calamity Charge, one at a time every 0.08 seconds before attack speed. The shot interval is capped at 0.035 seconds, and effective attack speed for the interval cannot drop below 0.75. 200% damage and 0.7 proc coefficient per shot. With Decimation it fires 1 homing projectile per shot for 200% damage and 0.7 proc that explodes on enemies or terrain in a 4m base radius (5.2m at default 1.3x size, up to 10.4m at max Seething Rage). The Decimation orb spawns on the camera aim ray 0.8m x size in front of Terminus, so it flies straight through the crosshair; its homing only turns toward enemies in front. 2.5 second cooldown. Direct enemy hits heal 1.2% max health, restore 8% max Abyssal Energy (plus the 2% hit refund), and build Apoptosis (Seething Rage doubles hit gain). Normal Calamity Bullet ground hits only spawn impact VFX; Decimation projectiles also explode on ground hits. Tracer, muzzle flash, and impact use skin and Rage colour variants and scale with Seething Rage size.
- **Calamity Blast (Alternate Secondary).** Fire one big plasma orb that explodes on enemy or terrain impact. It spends all stored Calamity Charges on cast. Base explosion is 180% damage in a 3.5m radius, and each spent charge adds 90% damage and 1.2m explosion radius. The explosion radius also scales with body size. Enemy hits heal 1.2% max health and restore 8% max Abyssal Energy plus the hit refund (once per explosion burst). The orb uses the Mage plasma-bolt ghost and skin/Rage colour variants. 2.5 second cooldown.
- **Shatterfall (Utility).** **Heavy** and **Fleeting**. Leap along the player's aim direction and slam. Leap reach is 30% longer and leap height is 30% higher by default (half of the old 1.6x sprint bonus), with no Agile keyword and no sprint scaling; activating it cancels sprint. Leap reach also scales with move speed and leap height with jump power, relative to Terminus base stats (both capped at 2x; aim at nearby ground still shortens the leap). Damage scales with downward speed like Loader's Heavy attacks: `500% + 15% per m/s of fall speed`, with no damage cap. The slam radius starts at 4m times size and grows with fall speed up to 2.5x (the cap is reached at 200 m/s of fall speed), then scales by size. The animation flow is `PreJump` → `Roll` (`upstate`) → `Apex` for the last 25% of the rising height → `Slam` (`downstate`) → `FallLand`. The spin runs from 75% height to the peak, then the fall uses the Slam animation; body facing still follows aim separately. It slows for 3 seconds, cancels fall damage, has 0.25 seconds of recovery, and has a 10 second cooldown. Shatterfall hits restore Abyssal Energy through the base hit refund and do not heal. A fault line extends forward with 5 to 12 segments at 3.5m times size spacing. Fault line radius is (4.5m up to 9m) times size. Fault line damage is 250% to unlimited per enemy (half of the slam damage), applied once per enemy across the whole line, with 3 seconds of slow. Visual segments use `TitanFistEffect` scaled 0.6x times size, with its native sound cleared so the fault line is not loud.
- **Rift Step (Alternate Utility).** Hold Utility to place and track an indicator node within **60m** (**90m** with Crush). By default the node snaps to ground only (`RiftStepAirTeleport = false`); set `RiftStepAirTeleport = true` in the config to allow air targets. The preview uses a silent, looping, skin-tinted clone of `RoR2/Base/Common/VFX/ShrineUseEffect.prefab` (`AbyssalRiftIndicatorDefault` / `AbyssalRiftIndicatorAbominable`). If the target ground is above a ceiling or wall and hidden from view, the indicator is drawn on the visible first hit instead. A tinted `ShrineUseEffect` rift pulse plays during disassembly and when teleporting, and a fresh pulse plays on reassembly. The Power Siphon loop plays as channel audio from disassembly through the hidden travel, and `Play_lazarus_mvt_land_play` plays when Terminus lands and reassembly starts. Release to cast (or hold for 5s max). Disassemble in place using `UltExplodeReverse` for 0.9s. Orbiting `TitanRechargeRocksEffect` rock layers (the Abyssal Rift rocks) appear on Terminus as the reverse animation starts, so he looks dismantled to rocks. At the end of the reverse animation the body renderers hide, the rocks move with the invisible body quickly to the node over 0.28s (ignoring terrain) so the camera pans there instead of snapping, and the rocks stay around him while he reassembles using forward `UltExplode` for 1.1s. The rocks clear when reassembly ends. On reassembly it deals **400% damage in an 8m area** (scaled by size), **grounds and slows enemies for 3s**, has 1.0 proc coefficient so it can trigger high-damage items, and centers the explosion on Terminus's body core, not the ground. Rift Step has the **Grounding** keyword. The empowered departure rupture also grounds enemies for 3s. 8s cooldown starts after the reassembly ends, not on press. While Abyssal Empowering is active, also leaves an abyssal rupture at the departure point when teleporting: it deals **240% damage in an 8m area**, **slows** enemies, **pulls** them toward its center, and uses the tinted `ImpBossGroundSlam` explosion.
- **Power Siphon (Special).** A meter-driven funnel that absorbs attacks from a frontal cone. Absorb radius is 6m times size and cone half-angle is 50 degrees. Ranged attacks inside the cone are blocked and feed Siphon charge. Melee and point-blank hits still land on Terminus, but if they hit from the front they also feed Siphon charge. On activation it pushes nearby enemies within 3.5m times size away with 900 times size force, then taunts nearby enemies in front to attack Terminus while raised. VFX layers spawn every 0.25 seconds and last 2.2 seconds. The meter holds 100, drains 20 per second, refills at 7.5 per second after a 0.5s delay once the funnel drops, needs 20 to raise, and is locked in for 0.5 seconds. Extra Special stock adds 25 max meter and 25% refill speed per stock. Absorbed damage builds Calamity Charges: 1 charge per 10% of level max health absorbed. Reviving refills it. The meter is saved on the character master and survives stage body respawns. With Undying, charge gain is 50% higher, drain is 20% lower, and each effective held charge adds 10% refill speed.
- **Abyssal Ritual (Alternate Special).** **No Abyssal Energy requirement** to start. Kneel for **2.5s**: cannot move, attack, be stunned, be knocked back, or be cancelled except by death, but can turn slowly toward the aim direction (240 degrees/s). Animation blends are longer (0.18s in, 0.2s out). Takes **70% less damage**. The kneel protection lingers for **2s** after rising and fades linearly. On rising, nearby enemies within 8m are pushed back (1400 force plus upward force). A dark ritual pulse based on `HereticSpawnEffect` plays around Terminus every 0.55s (purple for default, white/light blue for Abominable); its `PP` post-processing child is removed from the clone. No pulse damage. At the end, gain **Abyssal Empowering**. **8s cooldown** starts after the channel, so you cannot dismiss Abyssal Empowering immediately. Press Special again after the cooldown to channel for 2.5s and end it: uses `HookedPull` then `UltExplode`, instead of the kneel. The ending channel has no Heretic pulse; it only shows the final tinted `ImpBossGroundSlam` explosion for **500% damage in 7m**; its radius and VFX also scale with body size/Seething Rage. Dismissal has no extra damage taken during its channel. Dismissal also starts the same 8s cooldown, locking Abyssal Ritual until it finishes. Casting Abyssal Ritual while empowered by Abyssal Overcharge also triggers Dismissal.
- **Abyssal Empowering.** Move speed +20%. Ability healing is sealed: axe swings, Calamity Bullet/Blast heals, and Reanimate heals do nothing. Ability hits restore **50% more Abyssal Energy**. Abyssal bonus effects (axe beams, Calamity Bullet burst, Calamity Blast rupture, Seismic Cleave/Shatterfall/Crush echoes and Rift Step departure echo) also restore **1% max Abyssal Energy** (half of the 2% hit refund) and **10% Calamity Charge** (half of the 20% axe-hit charge gain) per enemy hit. These stack with the direct hit, so an empowered Massacre Axe melee hit plus its beam restores 3% energy (4.5% with the empowered gain bonus) and grants 0.3 charge. Charge gain from one effect burst is capped at 4 hits. Axe swings throw a ranged abyssal piercing beam that also grounds enemies it hits: **250%** for Massacre Axe, **220%** for Seismic Cleave. The beam uses the piercing FMJ overlap attack (no destroy-on-hit, at least 2 overlap targets, 100 default) so it pierces enemies along its path. It uses the same aim method as Calamity Blast/Bullet: it aims at the first camera-ray hit point, but fires from a point 0.8m x size in front of Terminus (not at a weapon bone). The beam and melee impact VFX are tinted purple for default and white/light blue for Abominable, and empowered Shatterfall slams/aftershocks use the same skin tint on the `LoaderGroundSlam` VFX. Calamity Bullet hits explode in a distinct 4m abyssal burst for 150% damage. Calamity Blast explosions collapse into an **Abyssal Rupture**: 60% of the blast damage in a 1.35x radius, pulling and slowing enemies for 3s, scaling with the condensed charges. Abyssal Armor also shows a shield body overlay like the shield items: the purple void shield material (`RoR2/DLC1/MissileVoid/matEnergyShieldVoid.mat`) for default and the blue Personal Shield Generator material (`RoR2/Base/Common/matEnergyShield.mat`) for Abominable. The overlay stays on while any held charge grants armor and is removed when charges reach 0. Seismic Cleave slams echo with a second shockwave at **50% damage**. Shatterfall slams send an abyssal aftershock shockwave at **50% damage** in a 1.15x radius after a short delay; Crush slam also echoes at **50% damage**. Constantly drains **7 Abyssal Energy/s**. At 0 energy, ramping true damage eats health and shields (including Transcendence shields) faster and faster until healing cannot keep up. A small `VoidRezEffect` aura clone follows Terminus while active, refreshed every 0.9s at 0.55x size (its `Sphere`, `TextCamScaler`, `WingEffect`, and `Goo, Medium` children and all `ShakeEmitter` components are removed). While empowered, the HUD skill slots transform to empowered names, descriptions, and keywords (`Abyssal Massacre Axe`, `Abyssal Calamity Bullet`, `Abyssal Shatterfall`, `Abyssal Dismissal`, and their alternates). The transformed skills are also exposed through fields on `TerminusAbyssalEmpowering` so `SubSkillsDisplay` lists them in its Extra Skills tab and pause-menu Abilities panel. State is saved on the master across body respawns until another ritual ends it.
- **Talents.** All four options are in one Talent row: Undying, Crush, Decimation, Seething Rage.
- **Undying.** Held Calamity Charges grant **Abyssal Armor**: 8 armor each (white shield stacks), with charges past 4 giving 40% as much armor. Each held charge also strengthens your **Abyssal Energy** skills (Power Siphon and Abyssal Ritual): **-20% energy drain**, **+10% refill speed per effective held charge**, and **+50% Calamity Charge gain** (Power Siphon from absorbed damage). Kills grant **Undying Vitality** stacks (1 normal, 4 elite, 12 boss). Each stack adds **+0.025% base health as flat base health** (`baseHealthAdd`), so health multipliers scale it; the cap is **9,999 stacks** (~+250% base health). Within a stage those stacks are temporary; at the start of the next stage, **50%** of the stage's stacks become permanent run stacks for the rest of the run. The stage roll is keyed to the current stage, so it runs exactly once even if the new body spawns before or after the stage-start event. All stacks are saved on the character master and survive stage body respawns. Stacks persist through Reanimate (green medkit icon). No move or attack speed per charge, and no lingering armor after spending.
- **Crush.** Shatterfall becomes a 12m base slam with no fault line; its radius grows with fall speed and size the same way as normal Shatterfall. It pulls enemies inward, launches them upward with 900 force, and stuns for 1.5 seconds. Stun-immune enemies get vanilla Weaken for 6 seconds instead. Each hit reduces Shatterfall cooldown by 0.2 seconds; each kill adds another 0.75 seconds. Two `LoaderGroundSlam` shockwaves follow at 0.8x and 0.55x of the slam radius, dealing 35% and 20% of the slam damage. No damage bonus. The cooldown refund is not shown on the loadout card. Crush increases Rift Step range to 90m and turns its arrival into a 12m, 500% damage Crush slam that pulls, stuns, launches, and sends two slowing shockwaves. The abyssal departure rupture is unchanged.
- **Decimation.** Calamity Bullet becomes a single homing projectile per shot at 200% damage and 0.7 proc. It travels at 180 m/s for up to 2.5s, keeps its Mage plasma-bolt ghost visible for the full flight, and explodes on enemy or terrain impact in a 4m base radius (scaled by body size: 5.2m at default 1.3x, up to 10.4m at max Seething Rage). It spawns on the camera aim ray 0.8m x size in front of Terminus and only homes on enemies in front. Calamity Charge capacity and gain are both doubled (4 -> 8 base cap, 2x gain), item bonus Secondary stock is doubled (+2 charge cap per stock), and the Secondary has 2 base stocks. Calamity Blast no longer fires double orbs; it benefits from the same doubled charges and base stocks.
- **Seething Rage.** Apoptosis grows Terminus up to 2.0x on top of the 30% larger base model, so the physical max size stays the same as before. Each Apoptosis percent grants 0.3 armor, +0.4% attack damage, -0.15% move speed, -0.2% attack speed, and +0.01 body scale. At 100% this is 30 armor, +40% damage, -15% move speed, -20% attack speed, and 2.0x body scale. There are no low-charge bonuses and no Overcharge. Ability areas, fault line, Siphon range, tracer and impact VFX scale with size. Camera distance and pivot scale through the per-body `CameraTargetParams` values instead of camera-mode IL hooks, so other camera mods and revive camera overrides keep working. Interaction fallback: if the vanilla camera ray/overlap finds nothing, a ground-level overlap around the feet scaled with body size keeps pickups and low interactables usable.
- **Health fractions with Transcendence.** If Transcendence leaves max health at 1 and most of the pool is shield, heals and Rage costs use health + shield as the effective pool. Healing fills health first, then recharges shield; Reanimate heals to 50% of that effective pool and ignores healing reductions.
- **Rage (Seething Rage only).** At 100% Apoptosis, Primary, Seismic Cleave, Secondary, and Shatterfall pay fixed true self-damage and gain Rage damage for 2 seconds. Costs are 2.5% on Primary, 1.5% on Secondary, and 3% on Utility of effective max health. Abyssal Ritual pays no Rage health cost. Each 1% max health paid adds +12% damage, capped at +200%. The sacrifice does not reduce Apoptosis. It ignores armor, block, friendly-fire scaling, damage reduction, and one-shot protection and cannot kill Terminus.
- Animated Paladins Terminus model with 69 animation clips and the baked axe.
- Paladins body, head, crystal, and weapon textures.
- All Terminus effects use a Wwise soundbank built from the Paladins banks. Heavy armor footsteps are layered over walking at reduced volume.
- The Siphon meter and Calamity Charges have a custom HUD with a curved bar and filling pips; `UI -> UseHudElement` switches back to buff icons. Apoptosis is shown as a percentage buff.
- Always-face-aim movement with pelvis correction, camera pivot lift for his size, and networked attached VFX through R2API Networking.

## Controls

- Primary: Massacre Axe or Seismic Cleave.
- Secondary: Calamity Bullet or Calamity Blast.
- Utility: Shatterfall or Rift Step.
- Special: Power Siphon or Abyssal Ritual.

## Unlocks

None yet.

## Test commands

No Terminus test commands yet.

## Config defaults

### Anim

| Setting | Default |
| --- | --- |
| TurnAnimations | false (play the in-place `turn_com_l90` / `turn_com_r90` clips when turning while still) |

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

All tuning values below are in the `[Tuning]` config section. Changes apply on restart. The config also stores `[Meta] ConfigVersion` and a `[TuningDefaults]` baseline. On upgrade, an untouched key takes a changed default, an edited key keeps its value, unchanged defaults stay as they are, and removed keys are cleaned from the file. Old defaults from earlier releases are recognized even on configs first migrated by 0.6.1.

### Body and movement

| Setting | Default |
| --- | --- |
| BaseHealth | 160 |
| HealthPerLevel | 44 |
| BaseRegen | 1.5 |
| RegenPerLevel | 0.25 |
| BaseArmor | 20 |
| BaseDamage | 12 |
| DamagePerLevel | 2.2 |
| BaseMoveSpeed | 6.5 |
| BaseJumpPower | 15 |
| JumpPowerPerLevel | 0.3 (+0.3 jump power per level) |
| ModelGroundOffset | 0 (model centered on body root) |
| FootstepContactHeight | 0.15 |
| CameraPivotLift | 1.6 |
| JumpPowerScalePerSize | 0.25 (+25% jump power per +1.0 size above base) |

### Calamity Charges and Massacre Axe

| Setting | Default |
| --- | --- |
| MaxCharges | 4 |
| UndyingArmorPerCharge | 8 |
| UndyingHealthFractionPerKillStack | 0.00025 (+0.025% base health as flat base health per stack) |
| UndyingEliteKillStacks | 4 |
| UndyingBossKillStacks | 12 |
| UndyingHealthStackCap | 9999 (~+250% base health at cap) |
| UndyingStageStackKeepFraction | 0.5 (50% of stage stacks become permanent) |
| UndyingAbyssalChargeGainMultiplier | 1.5 (+50% Calamity Charge gain for Power Siphon absorbs) |
| UndyingAbyssalDrainMultiplier | 0.8 (-20% Abyssal Energy drain for both Special skills) |
| UndyingAbyssalRefillMultiplierPerCharge | 0.1 (+10% Abyssal Energy refill per effective held charge) |
| ChargeBeyondCapFactor | 0.4 |
| AxeDamageCoefficient | 3.2 (320%) |
| AxeDuration | 1.1s |
| AxeGrace | 0.1s |
| AxeFeedbackDelay | 0.1s |
| ComboFinisherDurationMultiplier | 0.8 |
| ComboFinisherGraceMultiplier | 0.5 |
| SwingVfxRoll | 0 |
| TorsoAimMultiplier | 1 |
| AxeCancelWindowFraction | 0.75 (cancel after 75% of the swing; cancelled swings reset the combo) |
| AxeSwingFraction | 0.6 |
| AxeProcCoefficient | 1 |
| AxeRadius | 6m (front hemisphere around the aim origin) |
| AxeSlamRadius | 4.5m (Seismic Cleave slam; scaled by size) |
| AxeSlamDamageCoefficient | 4.2 (420%) |
| AxeSlamProcCoefficient | 1 |
| AxeSlamHopDistance | 4.5m (scaled by size, capped by walls and ledges) |
| AxeSlamHopHeight | 2.75m (scaled by size, sets launch vertical speed) |
| AxeSlamDownImpulse | 8 m/s downward kick at the apex for both Shatterfall and Seismic Cleave |
| AxeSlamSpeedDamageCoefficient | 0.3 (+30% damage per m/s of fall speed, no cap) |
| AxeSlamRadiusPerSpeed | 0.015 (+1.5% slam radius per m/s of fall speed) |
| AxeSlamMaxRadiusScale | 2.5 (slam radius caps at 2.5x from fall speed) |
| AxeSlamWindupDuration | 0.10s (divided by real attack speed) |
| AxeSlamAirDuration | 0.48s |
| AxeSlamRecoveryDuration | 0.45s (divided by real attack speed; lockout after slam before fire_01 can start) |
| AxeSlamSlowDuration | 2s |
| SeismicCleaveSwingDurationMultiplier | 0.85 (Seismic Cleave swings 15% faster than Massacre Axe) |
| FleetingRadius | 20m (Fleeting radius; scales with size) |
| FleetingHeight | 36m (grounding reaches this far upward; scales with size) |
| FleetingBottomOffset | -4m (grounding starts this far below; scales with size) |
| GroundingDuration | 5s |
| GroundingAcceleration | 50 |
| GroundingNormalDownSpeed | 45 m/s |
| GroundingBossDownSpeed | 22 m/s |
| FleetingAttackSpeedToDamageFraction | 0.66 (external attack speed bonus to damage) |
| AxeChargeFractionPerHit | 0.2 (20% of a charge) |
| AxeChargeHitsPerSwingCap | 4 |
| AxeHealFractionPerHit | 0.015 (1.5%) |
| ComboHealFractionPerHit | 0.025 (2.5%) |
| SeismicCleaveSwingHealFractionPerHit | 0.005 (0.5%, less than half Massacre Axe) |
| AxeSlamHealFractionPerHit | 0.03 (3%, double the previous slam heal) |
| AxeHealHitsPerSwingCap | 4 |

### Calamity Bullet

| Setting | Default |
| --- | --- |
| BlastDamageCoefficient | 2.0 (200%) |
| BlastProcCoefficient | 0.7 |
| BlastCooldown | 2.5s |
| BlastSpeed | 400 |
| BlastShakeAmplitude | 0.25 |
| BlastTracerSpeed | 2000 |
| BlastHitRadius | 0.9 (forgiving hitscan sphere) |
| BlastShotInterval | 0.08s (base shot interval before attack speed) |
| BlastMinShotInterval | 0.035s (shot interval floor at high attack speed) |
| BlastMinAttackSpeed | 0.75 (lowest effective attack speed used for the shot interval) |
| BlastBaseTracers | 1 |
| BlastHealFraction | 0.012 (1.2%) |
| BlastMeterRefundFraction | 0.08 (8% of max Abyssal Energy per Calamity Bullet direct hit) |
| AbyssalEnergyHitRefundFraction | 0.02 (2% of max Abyssal Energy per ability hit) |
| BlastRadius | 2m |
| DecimationBlastHealFraction | 0.012 (1.2%, same as normal Calamity Bullet) |
| DecimationBlastRadius | 4m (base; scaled by size) |
| DecimationProjectileForwardOffset | 0.8 (spawn distance in front of Terminus, x size, on the aim ray) |
| DecimationProjectileSpeed | 180 m/s |
| DecimationProjectileHomingTurnRate | 30 (forward cone only) |
| DecimationProjectileLifetime | 2.5s |
| DecimationBaseStockCount | 2 (Secondary base stocks with Decimation) |
| DecimationChargeCapacityMultiplier | 2 (base charge cap x2: 4 -> 8) |
| DecimationStockIncreaseMultiplier | 2 (bonus Secondary stock from items is doubled, +2 cap per stock) |
| DecimationChargeGainMultiplier | 2 (flat double charge gain) |
| SupernovaDamageCoefficient | 1.8 (180% base) |
| SupernovaDamagePerCharge | 0.9 (+90% per spent charge) |
| SupernovaBaseRadius | 3.5m |
| SupernovaRadiusPerCharge | 1.2m |
| SupernovaProcCoefficient | 0.7 |
| SupernovaCooldown | 2.5s |
| SupernovaProjectileSpeed | 150 m/s |
| SupernovaProjectileLifetime | 2.5s |
| SupernovaHomingTurnRate | 15 |
| SupernovaChargeGhostScalePerCharge | 0.08 (flying orb visual +8% size per charge, max 4x) |

### Shatterfall and Crush

| Setting | Default |
| --- | --- |
| ShatterfallApexStartHeightFraction | 0.75 (switch to Apex at 75% of rising height; runs to peak) |
| ShatterfallDamageCoefficient | 5 (500%) |
| ShatterfallSpeedDamageCoefficient | 0.15 (+15% damage per m/s of fall speed, no cap) |
| ShatterfallRadiusPerSpeed | 0.0075 (+0.75% slam radius per m/s of fall speed) |
| ShatterfallMaxRadiusScale | 2.5 (slam radius caps at 2.5x from speed at 200 m/s) |
| ShatterfallImpactRadius | 4m |
| ShatterfallRecovery | 0.25s |
| ShatterfallForwardFactor | 0.845 (+30% default distance; half of the old 1.6x sprint bonus) |
| ShatterfallHeightFactor | 1.3 (+30% default height; half of the old 1.6x sprint bonus) |
| ShatterfallMaxSpeedScale | 2 (leap reach from move speed, relative to base) |
| ShatterfallMaxJumpScale | 2 (leap height from jump power, relative to base) |
| ShatterfallMomentumCarry | 0.25 |
| ShatterfallMaxHorizontalSpeed | 40 |
| ShatterfallCooldown | 10s |
| FaultLineVfxLifetime | 1.5s (TitanFistEffect fault-line VFX lifetime) |
| ShatterfallLeapDuration | 0.45s |
| CrushRadius | 12m |
| CrushDamageMultiplier | 1 (no damage bonus; shockwaves are the extra value) |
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
| SiphonRefillDelay | 0.5s |
| SiphonMinToRaisePoints | 20 (20% of max) |
| SiphonAbsorbRadius | 6m |
| SiphonConeHalfAngle | 50 degrees |
| SiphonActivationPushRadius | 3.5m |
| SiphonActivationPushForce | 900 |
| SiphonChargeThresholdFraction | 0.1 (threshold is 10% of level max health) |
| SiphonChargeGainMultiplier | 1 (1 charge per threshold damage; 1.5x with Undying) |
| SiphonGrantInterval | 0.5s |
| SiphonTauntRadius | 20m (scales with size) |
| SiphonTauntHalfAngle | 75 degrees |
| SiphonTauntDuration | 0.6s |
| SiphonTauntInterval | 0.25s |
| SiphonVfxScaleMultiplier | 2.25 |
| SiphonVfxReferenceScale | 3.2 |
| SiphonVfxForwardOffset | 2m |
| SiphonVfxSideOffset | 0.8m |
| SiphonVfxVerticalOffset | -0.9m |

### Abyssal Ritual (Alternate Special)

| Setting | Default |
| --- | --- |
| AbyssalRitualDuration | 2.5s (start and stop ritual) |
| AbyssalRitualCooldown | 8s (starts after the channel; minimum empowered time and post-dismissal lockout) |
| AbyssalRitualDamageReduction | 0.7 (70% less damage during ritual; also starts the post-kneel linger at 70%) |
| AbyssalRitualLingerDuration | 2s (protection after rising fades linearly to 0) |
| AbyssalRitualRisePushRadius | 8m (scaled by size) |
| AbyssalRitualRisePushForce | 1400 |
| AbyssalRitualRisePushUpForce | 400 |
| AbyssalRitualPulseInterval | 0.55s |
| AbyssalRitualTurnSpeed | 240 deg/s (slow aim turn while kneeling) |
| AbyssalDismissalExplosionDamageCoefficient | 5 (500% damage) |
| AbyssalDismissalExplosionRadius | 7m |
| AbyssalDismissalExplosionEffectScale | 0.7 |
| AbyssalDismissalExplosionDurationRampSeconds | 30s (time empowered to reach max bonus) |
| AbyssalDismissalExplosionDurationMaxBonus | 0.5 (+50% damage and radius at max) |
| AbyssalEmpoweringDrainPerSecond | 7 Abyssal Energy/s while empowered |
| AbyssalEmpoweringMoveSpeedBonus | 0.2 (+20% move speed while empowered) |
| AbyssalEmpoweringEnergyGainMultiplier | 1.5 (+50% hit energy gain while empowered) |
| AbyssalEmpoweredExtraRefundMultiplier | 0.5 (bonus effects restore 50% of the 2% hit refund, 1% per hit) |
| AbyssalEmpoweredExtraChargeMultiplier | 0.5 (bonus effects grant 50% of the 0.2 axe-hit charge, 0.1 per hit) |
| AbyssalEmpoweredExtraChargeHitCap | 4 (max charge-granting hits per bonus effect burst) |
| AbyssalOverchargeMax | 100 (full purple bar) |
| AbyssalOverchargeGainMultiplier | 0.25 (25% of overflow energy gain becomes overcharge) |
| AbyssalOverchargeDrainPerSecond | 12 (bar %/s while overcharge empowerment is active; ~8.33s) |
| AbyssalRitualOverchargeMinFraction | 0.25 (25% bar needed to spend and gain Ritual Boons) |
| AbyssalRitualOverchargeMinDamageBonus | 0.08 (+8% damage at 25% bar) |
| AbyssalRitualOverchargeMaxDamageBonus | 0.32 (+32% damage at 100% bar) |
| AbyssalRitualOverchargeMinMoveSpeedBonus | 0.10 (+10% move speed at 25% bar) |
| AbyssalRitualOverchargeMaxMoveSpeedBonus | 0.40 (+40% move speed at 100% bar) |
| AbyssalRitualOverchargeMaxDrainReduction | 0.30 (30% lower empowered energy drain at 100% bar; linear from 25%) |
| AbyssalEmpoweringCurseBaseFractionPerSecond | 0.02 (2% effective max health/s at 0 energy) |
| AbyssalEmpoweringCurseRampPerSecond | 0.015 (+1.5%/s damage ramp per second) |
| AbyssalEmpoweringCurseTickInterval | 0.5s |
| AbyssalAxeBeamDamageCoefficient | 2.5 (250% Massacre Axe beam) |
| AbyssalSeismicCleaveBeamDamageCoefficient | 2.2 (220% Seismic Cleave beam) |
| AbyssalAxeBeamSpeed | 160 m/s |
| AbyssalBeamForwardOffset | 0.8 (beam spawn offset in front of Terminus, x size) |
| AbyssalSecondSlamDamageFraction | 0.5 (Seismic Cleave echo) |
| AbyssalFaultLineRepeatDamageFraction | 0.5 (Shatterfall aftershock/Crush echo) |
| AbyssalAftershockRadiusMultiplier | 1.15 |
| AbyssalSecondaryBurstRadius | 4m (scaled by size) |
| AbyssalSecondaryBurstDamageCoefficient | 1.5 (150% damage burst) |
| AbyssalSecondaryBurstProcCoefficient | 0.5 |
| AbyssalSupernovaRuptureDamageFraction | 0.6 (60% of blast damage) |
| AbyssalSupernovaRuptureRadiusMultiplier | 1.35 |
| AbyssalSupernovaRuptureProcCoefficient | 0.6 |
| AbyssalSupernovaRupturePullForce | 600 |
| AbyssalSupernovaRuptureSlowDuration | 3s |

### Deprecated Oathbound Counter tuning (unused)

| Setting | Default |
| --- | --- |
| UndyingOathMinDuration | 0.5s (earliest manual release) |
| UndyingOathMaxDuration | 5s (full meter at 20 energy/s drain) |
| UndyingOathRewardInterval | 1s |
| UndyingOathHealPerInterval | 0.1 (10% max health per completed second, max 50%) |
| UndyingOathChargeFractionPerInterval | 0.5 (50% of a Calamity Charge per completed second, max 250%) |
| UndyingOathBarrierPerInterval | 0.08 (8% max-health barrier per completed second) |
| UndyingOathMaxStacks | 5 (Oath stacks cap) |
| UndyingOathMinBuffDuration | 4s (Oath duration at 1 stack) |
| UndyingOathMaxBuffDuration | 10s (Oath duration at 5 stacks) |
| UndyingOathKillBuffExtension | 1s per kill while Oath is active, capped at 10s |
| UndyingOathDamageBonusPerStack | 0.08 (+8% damage per Oath stack) |
| UndyingOathDamageReductionPerStack | 0.05 (5% damage reduction per Oath stack) |
| UndyingOathDamageReduction | 0.5 (50% less damage while kneeling at 0 stacks) |
| UndyingOathChannelDamageReductionLossPerThreshold | 0.08 (8% less kneeling damage reduction per Oath stack) |
| UndyingOathMinChannelDamageReduction | 0.10 (minimum kneeling damage reduction) |
| UndyingOathCounterRadius | 4m (scaled by size) |
| UndyingOathCounterBaseDamageCoefficient | 1.5 (150%) |
| UndyingOathCounterDamagePerStack | 0.25 (+25% damage per Oath stack) |
| UndyingOathCounterCooldown | 0.4s counter throttle |
| UndyingOathCounterProcCoefficient | 0.5 |
| UndyingOathCounterForce | 500 knockback |
| UndyingOathMaxStackRiseRadius | 8m (max-stack slam radius, scaled by size) |
| UndyingOathMaxStackRiseDamageCoefficient | 3.5 (350% max-stack slam) |
| UndyingOathCrushTickDamageGrowth | 0.5 (+0.5x damage per threshold; max 3x at 5) |
| UndyingOathPulseRadius | 6m (grounding pulse; scaled by size) |
| UndyingOathPulseGroundDuration | 1.5s |
| UndyingOathCrushDamageCoefficient | 3 (360% at threshold 1; rise slam in 12m) |
| UndyingOathCrushProcCoefficient | 0.7 |

### Rift Step (Alternate Utility)

| Setting | Default |
| --- | --- |
| AbyssalRiftCooldown | 8s |
| AbyssalRiftRange | 60m |
| AbyssalRiftCrushRangeMultiplier | 1.5 (90m with Crush) |
| AbyssalRiftMaxPlaceDuration | 5s |
| AbyssalRiftDisassembleDuration | 0.9s |
| AbyssalRiftReassembleDelay | 0.2s (legacy fallback; replaced by travel duration) |
| AbyssalRiftTravelDuration | 0.28s (hidden quick move to the node so the camera pans) |
| AbyssalRiftReassembleDuration | 1.1s |
| AbyssalRiftDamageCoefficient | 4 (400% arrival damage) |
| AbyssalRiftProcCoefficient | 1 |
| AbyssalRiftSlowDuration | 3s |
| AbyssalRiftRadius | 8m (scaled by size, centered on body core) |
| AbyssalRiftCrushDamageCoefficient | 5 (500% with Crush) |
| AbyssalRiftEmpoweredEchoFraction | 0.6 (60% of base = 150% departure rupture while empowered) |
| AbyssalRiftEchoPullForce | 500 |
| AbyssalRiftGroundClearance | 0.35m (ground safety lift after teleport) |
| RiftStepAirTeleport | false (config bool; true allows air targets) |

### Reanimate, Apoptosis, Seething Rage and Rage

| Setting | Default |
| --- | --- |
| ApoptosisHitGain | 0.65 (raw per hit, all talents) |
| SeethingRageHitGainMultiplier | 2 (Seething Rage doubles hit gain) |
| ApoptosisKillGain | 2 (raw normal kill; lessened) |
| ApoptosisEliteKillMultiplier | 3 (elite kill = 6 raw) |
| ApoptosisBossKillMultiplier | 10 (boss kill = 20 raw) |
| ApoptosisAssistWindow | 10s (recent Terminus damage counts as an assist) |
| ApoptosisLevelGainFalloff | 0.1 (10% slower per level above 1) |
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
| EruptionApoptosisGainPerHit | 0.5 (flat Apoptosis per enemy hit by the eruption with Seething Rage) |
| EruptionInvulnerability | 2s |
| SeethingRageScalePerPercent | 0.01 (+1.0 body scale, 2.0x at 100%; 30% larger base model) |
| SeethingRageMoveSpeedPerPercent | -0.0015 (-0.15% per percent; -15% at 100%) |
| SeethingRageAttackSpeedPerPercent | -0.002 (-0.2% per percent; -20% at 100%) |
| SeethingRageArmorPerPercent | 0.30 (+30 armor at 100% Apoptosis) |
| SeethingRageDamagePerPercent | 0.004 (+0.4% damage per percent, +40% at 100%) |
| OverchargeSelfDamageFraction | 0.01 (1%) |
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
