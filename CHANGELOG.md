# Changelog

## 0.3.0

- Custom Siphon and charge HUD (curved bar with filling pips), with a config switch back to buff icons.
- Abominable skin selectable next to the default, with its own model, materials and loadout preview.
- Seething Rage talent: grows with Apoptosis, trading speed for armor, damage and size; overcharge to 150%.
- Every tuning value is now a BepInEx config entry.
- `-p:Dev=true` builds turn all debug logging tags on by default and package as `-dev.zip`.
- Reanimate now waits 1 second before collapsing, and can trigger multiple times per stage with slower charging each time.
- Siphon absorbs hitscan and explosions from the front, not only projectiles, and refills without delay.
- Shatterfall: fault line by default, big AoE with Crush, 3 second slow, fall damage cancel, 0.25 second recovery.
- Calamity Blast: no inaccuracy, slight homing, 0.1 second cadence, one base orb.
- Grounding keyword replaces Fleeting.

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
