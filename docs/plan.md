# Terminus: Risk of Rain 2 Survivor Design Document

Adika · Draft v0.6 · 13 December 2026

## Concept

Terminus is a heavy undead bruiser who keeps moving forward. His axe clears crowds, his right click handles flyers and distant targets, and **Calamity Charges** reward him for mixing the two. Feel in Risk of Rain 2 comes before fidelity to Paladins.

Design rules:

- **Heavy, not sluggish.** Weight comes from animation, sound and impact, not from slow movement or input lock.
- **Never helpless.** Every button does something useful with zero charges.
- **No punishing downsides.** Talents change the playstyle without taking tools away.
- **Hard to kill.** Aggression is what keeps him alive.

All numbers are untested starting values. Damage percentages refer to base damage.

## Base stats

| Stat | Base | Per level |
| --- | --- | --- |
| Health | 180 | +54 |
| Health regen | 2.5 HP/s | +0.5 HP/s |
| Armor | 20 | 0 |
| Damage | 12 | +2.4 |
| Move speed | 7 m/s | 0 |
| Jumps | 1 | 0 |

Sprinting is never cancelled by the axe or Calamity Blast.

## Calamity Charges

He stores up to **4 charges**, each giving **+10 armor**, for +40 at full stacks. Calamity Blast spends them all, and the armor lingers for 4 s so that firing does not feel like dropping his guard. The core loop is to earn charges by blocking or swinging, shoot them to refill the Siphon meter, then block again.

Sources:

- **Massacre Axe (main source):** each enemy hit fills 20% of a charge, up to 60% per swing.
- **Power Siphon:** absorbed damage fills charges while the funnel is up.

## Innate passive: Unfinished Death

A visible **Necrosis** bar fills from kills: 3% per normal enemy, 10% per elite, 35% per boss. With a full bar, lethal damage makes him collapse for 1.5 s, erupt for **1500%** damage in 15 m, and rise at 50% health with 2 s of invulnerability.

- The bar carries over between stages until used.
- It can trigger once per stage.
- It triggers before Dio's Best Friend, so the item is saved.

## Abilities

### M1: Massacre Axe

A wide swing for **320%** damage every 0.7 s, proc coefficient 1.0, in a 180° arc with 8 m reach that also extends upward. Keyword Fleeting: every swing, hit or miss, forces flying enemies within 12 m down toward the ground. Heavy enemies and flying bosses only dip partway.

- He takes a short step toward the target on each swing, so kiting enemies stay in range.
- A swing that hits grants barrier equal to 2% of max health, once per swing.

### M2: Calamity Blast

Fires **2 orbs** of 200% each, plus one per stored charge, up to 6 orbs. Cooldown 2.5 s, proc coefficient 0.7. Orbs are fast, tightly grouped and splash 2 m.

It can be fired between axe swings without interrupting them. Damage ranges from 400% with no charges to 1200% with four.

### Utility: Shatterfall

A long, fast leap toward the aim point, ending in a slam for **500%** damage in a 10 m sphere with a 1 s stun. Cooldown 5 s, no fall damage. Each enemy hit grants 5% barrier, up to 25%. He can swing immediately on landing.

### Special: Power Siphon

Runs on a **Siphon meter** instead of a cooldown. Press or hold to raise a funnel that follows his aim and absorbs enemy bullets and projectiles in a 120° frontal cone. He keeps full movement and can attack.

- The meter holds 100 and drains 25 per second, giving 4 s of full uptime.
- It refills at 10 per second, starting 1 s after the funnel drops. Each Calamity Blast orb that hits an enemy directly also restores 8, but only while the funnel is down.
- At least 20 is needed to raise it again, which prevents flickering.
- Each absorbed amount equal to 10% of his level-based health (ignoring item bonuses) grants one charge and 5% barrier, at most once every 0.5 s.

Beams, ground hazards, melee and attacks from behind go through.

## Talents

The Paladins talents become selectable passive variants. Pick one per run. Unfinished Death stays active with all of them.

| Talent | Effect | Playstyle |
| --- | --- | --- |
| Undying (default) | Below 50% health: +30 armor, and each enemy hit by the axe heals 1.5% health (max 4.5% per swing) | Stay in the fight |
| Crush | Shatterfall pulls enemies inward and stuns for 1.5 s; stunned enemies take 25% more damage from him | Group and burst |
| Decimation | Maximum charges rise to 5; orbs home slightly and explode in 4 m | Hybrid ranged |

## Alternate skills (later release)

| Slot | Skill | Effect |
| --- | --- | --- |
| M1 | Cleaver Combo | Two fast swings at 220%, then an overhead shockwave at 450% |
| M2 | Calamity Lance | All orbs merge into one instant piercing shot |
| Utility | Grave March | 4 s of +60% move speed and knockback immunity, trampling for 200% |
| Special | Grave Ward | 5 s of +100 armor, returning 300% damage to attackers |

## Item synergies and risks

| Item | Interaction | Watch for |
| --- | --- | --- |
| Backup Magazine | Extra Blast uses | Extra uses still fire 2 orbs, so it stays worthwhile |
| Focus Crystal | Axe range sits inside its radius | Strong but fair |
| Sticky Bomb, Ukulele | Wide arc procs on many enemies | Proc coefficient may need lowering to 0.8 |
| Hardlight Afterburner | Repeated leaps and barrier | Permanent stun and barrier uptime |
| Lysate Cell | Each stack adds 25 to the Siphon meter | Very long uptime at high stacks; cap the bonus if needed |

## Playtest checklist

- **Flying bosses.** Can Wandering Vagrant be killed at a reasonable pace with Fleeting, Blast and leaps?
- **Looting pace.** Stage times should be close to other melee survivors.
- **Single-target damage.** Compare the axe and Blast against Loader and Mercenary.
- **Late-game immortality.** Barrier, armor, healing and revival stack; cut Undying first if nothing threatens him.
- **Stun resistance.** Crush needs to stay useful against enemies that cannot be stunned.

## Implementation plan

1. Set up a survivor from a current community character template on BepInEx and R2API.
2. Graybox stats, axe hitbox with step-in, and Calamity Blast. Test feel before going further.
3. Add charges and the Siphon meter to the HUD, then Shatterfall and Siphon.
4. Add Unfinished Death and the three talents.
5. Test multiplayer: charges, the Necrosis bar and absorption need correct server authority.
6. Add final model, animations, sounds, item displays and unlock challenges.

For a public release, use your own or properly licensed models and sounds instead of files extracted from Paladins.

## Open decisions

- Is once per stage too generous for Unfinished Death?
- Should charges decay out of combat, or persist until spent?
- Should talents be free from the start or unlocked through challenges?
