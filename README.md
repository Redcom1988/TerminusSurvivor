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

All players in a network session must use the same mod version.

## Current content

- **Version 0.1.0.**
- Base stats: 180 health (+54 per level), 2.5 health regen (+0.5), 20 armor, 12 damage (+2.4), 7 m/s move speed, 1 jump.
- **Calamity Charges.** Up to 4 charges (more with item stock bonuses), 6 armor each (8 with Undying), plus move speed and attack speed per charge with Undying. Diminishing returns past the cap. The armor lingers for 4 seconds after the charges are spent.
- **Reanimate.** Kills build up Apoptosis, and hits do too with Seething Rage. At full, lethal damage is delayed by 1 second, then he collapses for 1.5 seconds, erupts for 1500% damage in 15m, and rises at 50% health with 2 seconds of invulnerability. Each revival in a stage makes the next charge slower. It carries between stages.
- **Massacre Axe (Primary).** 320% damage in a wide arc, healing 2% health per enemy hit (3% on the combo finisher, capped at 3 hits per swing). Builds Calamity Charges and grounds flyers.
- **Grounding.** Every swing forces flying enemies within 12m toward the ground. Method inspired by HIFUComms-EscanorPaladinSkills.
- **Calamity Blast (Secondary).** Fires one 200% orb, plus one per stored charge, one at a time every 0.1s, with no inaccuracy, slight homing and a forgiving hitbox. 2 second cooldown, 2m splash. Charges show as Secondary stacks. Spends all charges.
- **Shatterfall (Utility).** A high leap toward the aim point, ending in a slam: a small body AoE plus a forward fault line. Slows for 3 seconds, cancels fall damage and knockback, and has a 0.25 second recovery lock. Damage, AoE and the line scale with vertical momentum. 12 second cooldown.
- **Power Siphon (Special).** A meter-driven funnel that absorbs enemy projectiles, hitscan shots and explosions from the front, as long as they are not melee range. The meter holds 100, drains 22.5 per second (about 5s), and refills at 6.25 per second as soon as it drops, faster with extra Special stock. At least 20 is needed to raise it, and the funnel is locked in for 0.5s. Absorbed damage builds Calamity Charges. Reviving refills it.
- **Talents.** Undying (8 armor per charge, plus move and attack speed per charge), Crush (Shatterfall becomes one big AoE that pulls enemies in, stuns 1.5 seconds and slows, then fires two Stone Golem shockwaves), Decimation (blast fires 2 weaker homing orbs per shot that explode in 4m and heal on hit, and charge pips fill faster), Seething Rage (grows bulky with Apoptosis: armor and damage up, speed down, overcharge to 150%).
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

- Calamity Blast tracer still appears to come from his body center rather than his left hand. The `l_hand` bone is found, but it sits close to the aim origin at idle. Investigating.

## Work in progress

- Custom HUD for charges, the Siphon meter, and the Apoptosis bar.
- Multiplayer authority test.
- Abominable skin.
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
