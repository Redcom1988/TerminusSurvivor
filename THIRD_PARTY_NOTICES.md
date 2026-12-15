# Third-party notices

## HIFUComms-EscanorPaladinSkills

- Author: HIFUComms
- Used for: the **Fleeting** keyword method. Attack speed increases skill damage at 66% effectiveness instead of shortening the skill.
- In TerminusSurvivor: `Characters/Survivors/Terminus/SkillStates/MassacreAxe.cs`

This project reimplements the mechanic in its own code. It does not ship the other mod's files.

## SizeScaler

- Author: Bloonjitsu7
- Used for: native character sizing. It sets `CharacterBody.desiredScale` and uses `IgnoresAccessChecksTo` so the game's own scale transition handles the model and hitbox.
- In TerminusSurvivor: `Components/TerminusSeethingRage.cs`, `AccessChecks.cs`

## ZetSizeController

- Author: TPDespair
- Used for: the character sizing approach. It drives `CharacterBody.currentScale` and hooks the camera, interaction range and animation playback, rather than scaling transforms by hand.
- In TerminusSurvivor: `Components/TerminusSeethingRage.cs`

## Camera Orbit Adjuster

- Author: Turtle
- Used for: the camera adjustment pattern, copying `CameraTargetParams.cameraParams` with `Object.Instantiate` and editing `data.idealLocalCameraPos.value` before reassigning.
- In TerminusSurvivor: `Characters/Survivors/Terminus/TerminusSurvivor.cs` (`SetupCamera`) and `Components/TerminusSeethingRage.cs`

## Paladins assets
The Terminus model, textures and sounds come from the game Paladins (Hi-Rez Studios). They are used for personal development only. Do not publish them.
