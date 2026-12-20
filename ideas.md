# Terminus ability ideas

Design notes for future work. Nothing here is implemented yet.

Rules for these ideas:
- Prefer skills that use animation clips that already exist on the Terminus model.
- Decimation must not add damage over time.

## Existing animation clips available for reuse

| Clip | Frames | Duration | Current use | Idea |
| --- | --- | --- | --- | --- |
| `axeblades_spin` | 28 | 0.933s | unused | Axeblade Spin alternate Primary |
| `ability_f_prejump`, `ability_f_upstate`, `ability_f_apex`, `ability_f_downstate`, `ability_f_land` | 3 / 27 / 16 / 62 / 20 | 0.100 / 0.900 / 0.533 / 2.067 / 0.667s | Shatterfall (FullBody, Override: `PreJump`, `Roll`, `Apex`, `Slam`, `FallLand`) | Aftershock alternate Utility, or third-hit slam finisher of the alternate Primary |
| `ability_rmb_fire`, `ability_rmb_return` | split from 13 | 0.433s total | Calamity Blast and Calamity Supernova | any Secondary, e.g. Calamity Spread |
| `ability_q_intro`, `ability_q_idle`, `ability_q_outro` | 4 / 69 / 5 | 0.133 / 2.300 / 0.167s | Power Siphon | Siphon Blast, Calamity Ward |
| `stunned` | 174 | 5.800s | unused | Undying Oath alternate Utility; frames 0-84 are about 2.8s of kneeling |
| `fire_01`, `fire_02` | 98 / 48 | 3.267 / 1.600s | Massacre Axe swing 1 and 2 | Three-hit combo alternate Primary, or Heavy Cleave using `fire_02` alone |

## Siphon Blast (Alternate Special)

A short parry-style version of Power Siphon. (Renamed from Siphon Release.)

- Press Special: raise the funnel for a short window, about 0.55s. Play `ability_q_intro`, hold `ability_q_idle` briefly, then `ability_q_outro`.
- It still siphons during the short raise. Frontal ranged attacks are blocked and build Calamity Charges the same way Power Siphon does. So it works like a parry with a funnel.
- The Abyssal Energy meter only pays the raise cost (20). It does not drain while held.
- When the window ends, it releases automatically. The release spends all stored Calamity Charges. Each charge adds damage and blast radius, like Calamity Supernova.
- At 0 charges it still does a small base burst.
- A successful block during the window adds +1 charge to the release, so a clean parry always pays off.
- All charge sources feed it: Axe hits, Shatterfall hits, and absorbed hits.
- 6-8s cooldown so it is not spammed.
- Competes with Power Siphon as the other Special.

Open values: base burst damage, damage and radius per charge, release shape (AoE around Terminus or frontal cone), raise cost, cooldown.

## Three-hit combo with slam finisher (Alternate Primary)

A new alternate Primary, separate from the default Massacre Axe. The default Massacre Axe keeps its two-hit combo. This alternate uses `fire_01` and `fire_02`, then adds a third combo hit.

- Swing 1: `fire_01`. Swing 2: `fire_02`.
- Third press: short hop slam. Clear the gesture layer. Play the existing FullBody Override states from Shatterfall: `PreJump` quickly, `Roll` up, fall in `Slam`, land in `FallLand`.
- The hit lands on `FallLand`: about 4-5m radius, 400-500% damage. Grounds or slows enemies, and builds a capped number of charges per enemy hit. No fault line.
- Player movement is locked during the hop and fall. Camera aim still works, and aim picks the landing direction with a short fixed forward hop.
- Once the hop starts it cannot be cancelled. It is a combo finisher, not a replacement for Shatterfall.
- After landing, reset the combo to `fire_01`.
- Animation caveat: verify the Gesture Override layer clears before the FullBody clip plays, and restore layers after landing. Observers need the same pose.
- Competes with Axeblade Spin and Heavy Cleave as an alternate Primary.
- Overlaps with Aftershock. Pick one: the slam is either a Primary combo finisher or an alternate Utility, not both.

Open values: hop distance, air time, hit radius, damage, hit timing, charge cap, recovery after landing.

## Undying Oath (Alternate Utility, uses `stunned` kneel pose)

Use `stunned` frames 0-84 (about 2.8s of kneeling).

- Press Utility: Terminus kneels for about 1.8s. He cannot move or attack.
- While kneeling he takes 50% less damage and cannot be stunned or knocked back.
- When he stands: gain a barrier of about 20% max health, gain 1 Calamity Charge, and release a small pulse that grounds nearby enemies.
- 10s cooldown.
- This is the Utility slot, so it competes with Shatterfall and Aftershock.
- The pose looks vulnerable, so pair it with damage reduction and a clear reward on standing.
- Animation caveat: exit the clip around frame 84. Options are a small timing change in the asset builder, or a timed state exit that cuts the clip after the kneel.

Variants using the same clip:
- **Dark Pact.** Kneel about 1.5s and pay 10% current health (cannot kill) to fully refill Abyssal Energy and gain 1 Calamity Charge. A fast charge engine with no damage over time.
- **Penance.** Kneel while enemies hit you. Each hit you take while kneeling adds a charge to the next attack, up to a cap. Higher risk, higher payoff.

Open values: kneel duration, damage reduction, barrier size, charge gain, pulse radius, cooldown.

## Other animation-backed skill ideas

### Axeblade Spin (Alternate Primary)

- Uses `axeblades_spin` (0.93s, unused).
- A 360-degree spin hit around Terminus. Slightly slower than one axe swing, hits everything close, gives a little forward momentum.
- Good for crowds and enemies at your sides or behind you.
- Needs `axeblades_spin` wired into the animator, then one new skill state.

### Aftershock (Alternate Utility)

- Reuses `ability_f_prejump` then `ability_f_land`. No leap.
- Quick instant ground slam with a smaller radius and short cooldown. Still sends the fault line.
- Cheapest to build because the clips are already wired.
- Competes with the slam combo finisher idea.

### Calamity Spread (Alternate Secondary)

- Reuses `ability_rmb_fire` and `ability_rmb_return`.
- Close-range cone of small orbs, one extra orb per Calamity Charge.
- No clip or animator changes.

### Heavy Cleave (Alternate Primary)

- Reuses `fire_02` (the combo finisher clip) as a full standalone swing.
- Big front arc, slower, more damage and force, no combo.
- No clip changes, but shares animation with the normal combo finisher.

## Talent ideas (no new animation)

- **Overcharge.** Spending Calamity Charges grants a short barrier (about 1% max health per charge).
- **Bulwark.** A successful Power Siphon block grants damage reduction for 2s, stacking a little.
- **Rampage.** Axe hits build swing speed and a small damage boost up to a cap. Resets when you stop hitting.
- **Titan's Wake.** Shatterfall leaves a quake zone for 3s that slows and deals light damage as separate hits, no damage over time.
- **Defiance.** Taking damage lowers Shatterfall and Power Siphon cooldowns by a small amount.

## Suggested build order

1. Siphon Blast
2. Three-hit combo alternate Primary with slam finisher
3. Undying Oath alternate Utility
