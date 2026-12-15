# Terminus Survivor

A work-in-progress fan port of Terminus from Paladins to Risk of Rain 2. He is a heavy undead bruiser: a wide axe, a charge-fed blast, a leaping slam, and a projectile-absorbing funnel. The kit follows `docs/plan.md`.

Third-party asset notices are in `THIRD_PARTY_NOTICES.md`.

## Requirements

- Risk of Rain 2
- BepInEx
- R2API Core
- R2API Prefab
- R2API Language
- R2API RecalculateStats
- R2API Sound
- R2API Networking

All players in a network session must use the same mod version.

## Current content

- **Version 0.4.2.**
- Base stats: 180 health (+54 per level), 2.5 health regen (+0.5), 20 armor, 12 damage (+2.4), 7 m/s move speed, 1 jump.
- **Calamity Charges.** Up to 4 charges (more with item stock bonuses), 6 armor each (8 with Undying), plus move speed and attack speed per charge with Undying. Diminishing returns past the cap. The armor lingers for 4 seconds after the charges are spent.
- **Reanimate.** Kills build up Apoptosis, and hits do too with Seething Rage. At full, lethal damage is delayed by 1 second, then he collapses for 1.5 seconds, erupts for 1500% damage in 15m, and rises at 50% health with 2 seconds of invulnerability. Each revival in a stage makes the next charge slower. It carries between stages.
- **Massacre Axe (Primary).** 320% damage in a wide arc, healing 2% health per enemy hit (3% on the combo finisher, capped at 3 hits per swing). Builds Calamity Charges and grounds flyers.
- **Grounding.** Every swing forces flying enemies within 12m toward the ground. Method inspired by HIFUComms-EscanorPaladinSkills.
- **Calamity Blast (Secondary).** True hitscan blast from his left finger: one base shot plus one per stored Calamity Charge, fired in sequence every 0.075s. Tracer, muzzle flash and impact VFX use purple/white/red colour variants and scale with Seething Rage size. Direct enemy hits heal, restore Abyssal Energy and charge Apoptosis with Seething Rage; ground hits only spawn impact VFX. 2 second cooldown.
- **Shatterfall (Utility).** Leap toward aim and slam: a body AoE scaled by vertical momentum and size, plus a forward fault line that slows and damages. The fault line gets more segments, wider radius, longer reach and scaling visuals with vertical momentum and Seething Rage. 12 second cooldown; Grounding radius is 12m and scales with size.
- **Power Siphon (Special).** A meter-driven funnel that absorbs enemy projectiles, hitscan shots and explosions from a 50° frontal cone (6m projectile radius, scaled by size). Melee attacks are not absorbed. Pushes nearby enemies back once on activation and layers its VFX every 0.25s. The meter holds 100, drains 22.5 per second, refills at 6.25 per second, needs 20 to raise and is locked for 0.5s. Absorbed damage builds Calamity Charges. Reviving refills it.
- **Talents.** Undying (8 armor per charge, plus move and attack speed per charge), Crush (Shatterfall pulls enemies in, launches them up and stuns for 1s; stun-immune enemies are Weakened for 6s instead; hits reduce cooldown by 0.25s and kills by 1s; two Loader ground-slam shockwaves follow), Decimation (blast fires 2 weaker hits per shot that explode in 4m and heal on hit), Seething Rage (grows with Apoptosis up to 3.2x, adding armor, damage and ability size at the cost of speed; overcharge to 150% fuels Rage).
- Animated Paladins Terminus model with 69 animation clips and the baked axe.
- Paladins body, head, crystal, and weapon textures.
- Skills, movement, and impacts use a Wwise soundbank built from the Paladins banks.
- The Siphon meter and Calamity charges have a custom HUD (curved bar with filling pips); `UI -> UseHudElement` switches back to buff icons. Apoptosis is shown as a percentage buff.

## Controls

- Primary: swing the axe.
- Secondary: Calamity Blast.
- Utility: Shatterfall.
- Hold Special: raise Power Siphon while the meter lasts.

## Unlocks

None yet.

## Known issues

- Swing and blast gesture animations still use fixed upper-body clips; aim pitch/yaw correction is not yet applied to every gesture.
- `TerminusTorsoAim` exists for pitch correction during swings but is not yet wired into the body prefab.

## Work in progress

- Better aim-aligned swing/blast animation blending.
- Multiplayer testing across host and client authority.
- Unlock challenges.
- Alternate skills (Cleaver Combo, Calamity Lance, Grave March, Grave Ward).

## Asset folders

- `Converted/Default/`: default skin blends and previews.
- `Converted/Abominable/`: Abominable skin and weapon blends.
- `Converted/textures/`: extracted Paladins textures.
- `Converted/extract/`: raw UE Viewer exports.
- `TerminusSurvivorUnityProject/`: Unity project and the built `terminusassetbundle`.
- `TerminusSurvivorWWISE/`: Wwise project for the soundbank.
- `Assets/Audio/`: rendered OGG clips and `TerminusSoundbank.bnk`.

## License

Paladins and all related game assets belong to Hi-Rez Studios. They are used here for personal development only. See `THIRD_PARTY_NOTICES.md`.

## Credits

- Fleeting method adapted from HIFUComms-EscanorPaladinSkills by HIFUComms.
- Camera adjustment pattern adapted from Camera Orbit Adjuster by Turtle.
- Native sizing approach adapted from SizeScaler by Bloonjitsu7 and ZetSizeController by TPDespair.
- Terminus and Paladins assets belong to Hi-Rez Studios.
- Terminus audio was extracted from the Paladins Wwise banks.

This is an unofficial fan project.
