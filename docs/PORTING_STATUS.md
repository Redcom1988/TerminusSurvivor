# Terminus asset porting status

Follows `ROR2Resources/PORTING_PIPELINE.md`. Champion internal audio name: **Lazarus**.

## Done

| Step | Result |
| --- | --- |
| Find the assets | `TERMINUS_ASSETS_SF.upk`, body `skl_pc_terminus_skin00a`, anim set `as_pc_terminus_skin00a`, 175 bones |
| Extract model + anims | `Converted/extract/TERMINUS_ASSETS_SF/SkeletalMesh3/*.psk`, `AnimSet/*.psa` |
| Textures | Full resolution through the Hi-Rez UE Viewer: body/arms 2048x2048, accessory 1024x1024, in `Converted/textures` |
| Blender prepare | `tools/prepare_terminus_ror2.py`: 30 fps, 69 NLA clips, split into `TerminusBody`, `TerminusHead`, `TerminusCrystal`, textured materials |
| Weapon bake | `tools/bake_terminus_weapon.py`: `skl_wep_terminus_skin01a_lobby` from `DEVICE19433_LOBBY_ASSETS_SF.upk`, baked onto `r_wep_root_bn` with the section 8 math. Bounding box delta 0.0. |
| FBX export | `Converted/terminus_unity.fbx` (65.7 MB, body plus axe, 69 clips) |
| Audio banks | `WWB_PC_Lazarus.pck` and `WWB_WEP_Lazarus.pck` extracted with quickbms |
| Audio render | 35 OGG clips in `Assets/Audio`, manifest `terminus_sound_manifest.json` |
| Wwise project | `TerminusSurvivorWWISE/TerminusSurvivorWWISE.wproj`, 38 events in `TerminusSoundbank` |
| Sound bank | `Assets/Audio/TerminusSoundbank.bnk`, BKHD v150, copied from `GeneratedSoundBanks/Windows` |
| C# playback | `Modules/TerminusSounds.cs`, wired into the axe, blast, siphon, shatterfall and Unfinished Death |

## Done: Unity asset bundle

| Step | Result |
| --- | --- |
| Unity project | `TerminusSurvivorUnityProject`, skeleton copied from the Drogoz project |
| Builder | `Assets/Editor/TerminusAssetBuilder.cs` |
| Import | FBX imported as Generic rig, Avatar from model, 69 clips |
| Controller | Base locomotion blend tree on `moveSpeed`, plus `Gesture, Override/Shoot` and `FullBody, Override/Roll` |
| Prefabs | `mdlTerminus` (4 renderers: body, head, crystal, axe) and `TerminusDisplay` |
| Bundle | `TerminusSurvivorUnityProject/AssetBundles/terminusassetbundle`, 23 MB |
| Runtime | `AttachBundledModel` in `TerminusSurvivor.cs` swaps the Commando geometry for the Terminus model, converts to Hopoo shaders, and builds a default skin |

Rebuild the bundle:

```bash
"C:/Program Files/Unity 2021.3.45f2/Editor/Unity.exe" -batchmode -nographics -quit \
  -projectPath "C:/Personal/projects/TerminusSurvivor/TerminusSurvivorUnityProject" \
  -executeMethod TerminusAssetBuilder.BuildAssetBundle \
  -logFile "C:/Personal/projects/TerminusSurvivor/tools/unity-build.log"
```

Deploy `terminusassetbundle` next to the DLL (or in `AssetBundles/`).

## Still to do

- Skins beyond the default, and a Terminus display prefab for character select.
- In-game verification of scale, grounding, aim origin and clip timing.
- Custom HUD for charges, the Siphon meter and the Necrosis bar.
- Multiplayer test.

Reproduce the audio build:

```bash
python tools/extract_terminus_audio.py
# start the WAAPI server on port 8091, then:
python tools/build_terminus_wwise_audio.py
WwiseConsole generate-soundbank TerminusSurvivorWWISE/TerminusSurvivorWWISE.wproj \
  --bank TerminusSoundbank --platform Windows --language SFX --clear-audio-file-cache --save
```
