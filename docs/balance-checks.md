# Terminus balance checks

Status: audit and proposed targets. The Unreleased talent rework changed Undying, Decimation, and Seething Rage (and removed the Crushed damage bonus). The sections below were written before that pass and are kept as test notes; read `Modules/TerminusTuning.cs` and `ideas.md` for current values.

Last reviewed: 0.6.1.

Use this file before changing talent numbers. Update it after a playtest and note the build tested.

---

## Current talent summary (0.6.1)

| Talent | What it does now | Main strength | Main cost / weakness |
| --- | --- | --- | --- |
| Undying | Charges give 8 armor instead of 6. Active charges also give +7% move speed and +4% attack speed each. Lingering spent-charge armor uses 8 too. | Always-on defense and speed. No condition or penalty. Strong with extra Secondary stock. | Loses speed and attack speed when charges are spent. Armor lingers; speed does not. |
| Crush | Replaces the fault line with a 12m (times size) slam. Stuns 1.5s or Weakens 6s. Pull, launch, slow, two shockwaves, cooldown refunds. | Huge crowd control, huge radius with size, can reset its own cooldown in packs. | No fault line. Needs enemies to be in the slam. Kill-based refund can fail on client-owned players until fixed. |
| Decimation | Blast fires 2 hits per shot at 130% each, staggered. 4m splash, 0.5 proc per hit, 0.6% heal per hit, Calamity Charges build 50% faster. | More single-target damage, AoE splash, and faster charges than the base Blast. | 2.5s cooldown; hits can miss if the first hit kills or moves the target. |
| Seething Rage | 0-100% Apoptosis gives per-percent armor, damage, speed, and scale. At 0%: +15% move, +10% attack. At 100%: 25 armor, +50% damage, -25% move, -35% attack, 3.2x size. Overcharge to 150% fuels Rage and boosts eruption. | Area scaling with size, armor, damage, Rage burst, explosive revive. | Slow and huge at full charge. Reanimate consumes Apoptosis and resets the build. Area scaling is very strong. |

---

## Suspected imbalance

### 1. Undying is the safest and most generic pick

At 4 charges Undying gives:

- 32 armor instead of 24: about +6.5% effective health over the base charge armor.
- +28% move speed.
- +16% attack speed.

That is a large amount of movement and attack speed for a talent with no condition. Extra Secondary stock also scales all three stats through `ChargeBeyondCapFactor = 0.4`.

Suggested first tests:

- `MoveSpeedPerCharge`: `0.07 -> 0.04`
- `AttackSpeedPerCharge`: `0.04 -> 0.025`
- Stop move and attack speed from scaling past the base charge cap. Let only armor use the beyond-cap bonus.
- Keep `UndyingArmorPerCharge = 8` for now. Check whether 7 is enough after the speed change.

### Alternative Undying designs

If simple stat cuts feel boring, replace part of Undying with a charge-spending payoff instead of permanent speed:

- **Ward on spend:** holding charges gives armor only. Spending charges with Calamity Blast grants a short barrier or damage reduction per charge spent, for example 2-3% barrier per charge for 4s. This rewards the build-and-spend loop instead of giving free movement speed.
- **Emergency armor:** armor scales up as health drops, or the first lethal hit at 4 charges is reduced to 1 HP once per stage. The second overlaps Reanimate, so it would need to replace Reanimate or share its cooldown.
- **Charge guard:** each charge grants armor and slow/knockback resistance while active. Remove move and attack speed entirely. This is simple to read and does not compete with item speed.
- **Overcharge reservoir:** spending charges gives a short damage bonus or extra armor penetration per charge spent, tying Undying to the Blast volley rather than passive stats.
- **Keep armor, cut speed:** keep 8 armor per charge, remove move speed, and lower attack speed to 2% per charge. Safe fallback if a larger redesign is too much.

Check:

- Charge uptime with Axe only.
- Charge uptime with Axe plus Siphon.
- Speed and armor after a full Calamity Blast volley spends all charges.
- Value with 1-2 Backup Magazines.
- With Fleeting active, item attack speed converts to damage; do not count item attack speed in Undying tests.

---

### 2. Crush likely overpays in crowds

Current Crush refunds `0.2s` per hit and `0.75s` per kill. A 10-hit pack with 3 kills refunds `2.0 + 2.25 = 4.25s` of a 10s cooldown. That is 42.5% of the cooldown from one cast, before the next cast recharges.

Other strong parts:

- `CrushRadius = 12m` times size. At 3.2x size that is a 38.4m radius.
- Two shockwaves add 55% of slam damage with no extra action.
- Stun or 6s Weaken, pull, launch, slow, and Grounding all come with the same cast.

Suggested first tests:

- `CrushRadius`: `12 -> 10`
- `CrushCooldownPerHit`: `0.2 -> 0.1`
- `CrushCooldownPerKill`: `0.75 -> 0.5`
- Shockwave damage scales in `TerminusShockwaveSequence`: `0.35/0.20 -> 0.25/0.15`
- `CrushShockwaveProcCoefficient`: `0.7 -> 0.5`
- Cap total cooldown refund per cast at 40-50% of the base cooldown.

Removed after 0.6.1: the +20% damage taken debuff on Crushed enemies. The Crushed buff was removed with it. Cooldown refunds still work but are hidden from the loadout description.

Known issues that distort Crush balance:

- Shockwave radius uses `CrushRadius * radiusScale` and does not multiply by Seething Rage size. The slam grows with size; the shockwaves do not.
- `crushKills` is counted on the owner client before server damage lands. Kill refunds may be wrong for client-owned players. Count kills on the server.

---

### 3. Decimation looks strictly better than the base Blast

| Per shot | Base Blast | Decimation |
| --- | --- | --- |
| Direct damage | 200% | 2 x 130% = 260% |
| Proc per shot | 0.7 | 1.0 total (0.5 per hit) |
| Splash | none | 4m on both hits |
| Heal per shot (single target) | 1.2% | 2 x 0.6% = 1.2% |
| Charge gain | 1.0x | 1.5x |
| Cooldown | 2.5s | 2.5s |

Decimation has more damage, added AoE, more proc, the same heal, and faster charges. The only cost is the talent slot and a short stagger.

Suggested first tests:

- `DecimationBlastDamageCoefficient`: `1.3 -> 1.0 or 1.1`
- `DecimationChargeGainMultiplier`: `1.5 -> 1.2`
- `DecimationBlastHealFraction`: `0.006 -> 0.005`
- Keep the 4m splash and 0.04s stagger.

Check:

- Single-target volley damage against a boss.
- Total damage in a pack, where both 4m blasts splash.
- Whether both blasts can hit the same target. If yes, compare 2 x 1.0 against 1 x 2.0 base.

---

### 4. Seething Rage area scaling is probably the strongest stat

At 100% Apoptosis:

- Attack damage is +50%, attack speed is -35%, so basic attack DPS is `1.5 x 0.65 = 0.975x`: roughly neutral on one target.
- Move speed is -25%: the clear cost.
- Armor is +25: strong but reasonable at full charge.
- Size is 3.2x. Every radius that scales with `ScaleFactor` gets 3.2x longer and about 10x the area.

Area list that scales with size:

- Axe hit arc: 5.5m base, plus Grounding 14m.
- Shatterfall impact: 4-6m; Crush 12m; fault line spacing and radius.
- Siphon: 6m absorb radius and activation push radius.

The DPS trade is fine. The area trade is not proportional. AoE size is much more valuable than single-target DPS in RoR2.

Suggested first tests:

- `SeethingRageScalePerPercent`: `0.022 -> 0.016` (2.6x at 100%, still large).
- Or keep 3.2x visual size, but use a softer radius scale for abilities, for example `1 + (size - 1) * 0.6`.
- `SeethingRageDamagePerPercent`: `0.005 -> 0.004` (+40% at full).
- `SeethingRageArmorPerPercent`: `0.25 -> 0.2` (20 armor at full).
- Remove or lower the `RageMaxDamageBonusFraction` cap from +200% only if Rage burst still dominates after area changes.

Known issues that distort Seething Rage balance:

- Reanimate consumes the full Apoptosis bar and resets size, armor, damage, and speed. See `ideas.md` for Second Wind and other replacements.
- `TerminusFleeting` radius and several effects are scaled by the same size value. Check every radius after changing the scale curve.
- `SeethingRageHitGain = 1.5` fills the bar quickly in packs. Check time-to-full in single-target and in packs.

---

## Power ranking to test

Initial guess before playtests:

1. Undying: safest value, no condition.
2. Crush: strongest crowd control and cooldown loop.
3. Decimation: strongest direct Blast upgrade.
4. Seething Rage: highest ceiling and highest risk; area scaling may push it to the top in packs.

Test each talent on the same stage and item set. Do not rank by one boss fight only.

---

## Playtest sheet

Record these for each talent:

| Metric | How to measure | Notes |
| --- | --- | --- |
| Single-target damage per 10s | Boss or elite with no adds | Include Blast, basic attacks, shockwaves |
| Pack clear time | Same enemy group | Include Crush radius and shockwaves |
| Damage taken per minute | Run stats or manual estimate | Include armor, stun, pull, health lock |
| Healing per minute | Axe, Blast, Shatterfall | Compare to incoming damage |
| Charge uptime | Percent of combat with 4 charges | Check before and after Blast |
| Time to full Apoptosis | Solo and in packs | With and without Seething Rage hits |
| Revives per stage | Count Reanimate or future Second Wind | Track failed revives too |
| Cooldown uptime | Shatterfall ready time | Check Crush refund in packs and on clients |
| Boss kill time | Same boss, same items | No adds versus with adds |

Test stages:

1. Stage 1, no items.
2. Stage 4-5, 6-8 items.
3. Stage 8-10, 15-20 items, including Backup Magazine and healing items.
4. Boss with adds and boss without adds.

Record the mod version, stage, items, and whether host or client.

---

## Rules for this file

- Keep "current" numbers out of this file unless they are dated. Read `Modules/TerminusTuning.cs` for live defaults.
- Put proposed values in a table. Mark them as applied only after a build and playtest.
- One change at a time per talent when possible. Large multi-stat changes hide the cause.
- Update the README config table when a proposed value is applied.

See also:

- `ideas.md`: Seething Rage, Second Wind, Dying Stand, and death mechanics.
- `C:\Personal\projects\ROR2Resources\CONFIG_HANDLING.md`: naming and config upgrade rules.
