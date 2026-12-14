#!/usr/bin/env python3
"""Build the Terminus Wwise project, events, attenuations, and soundbank.

Requirements:
- Wwise 2023.1.8.8601 authoring tools.
- A running WwiseConsole WAAPI server for the Terminus project on port 8091.
- ffmpeg on PATH.
"""

from __future__ import annotations

import json
import math
import subprocess
from pathlib import Path

from waapi import WaapiClient

ROOT = Path(r"C:\Personal\projects\TerminusSurvivor")
AUDIO = ROOT / "Assets" / "Audio"
PROJECT = ROOT / "TerminusSurvivorWWISE" / "TerminusSurvivorWWISE.wproj"
ORIGINALS = ROOT / "TerminusSurvivorWWISE" / "Originals"
WAAPI_URL = "ws://127.0.0.1:8091/waapi"

# group, file prefix, excluded prefix, linear volume, max distance, attenuation, looping
GROUPS = [
    ("AxeSwing", "wep_lazarus_swing_", None, 0.32, 40, "TerminusWeaponAttenuation", False),
    ("AxeImpact", "wep_lazarus_impact_", None, 0.35, 45, "TerminusWeaponAttenuation", False),
    ("CalamityFire", "lazarus_sp_calamity_fire_", None, 0.35, 45, "TerminusAbilityAttenuation", False),
    ("CalamityImpact", "lazarus_sp_calamity_impact_", None, 0.40, 50, "TerminusAbilityAttenuation", False),
    ("CalamityTail", "lazarus_sp_calamity_tail_", None, 0.25, 35, "TerminusAbilityAttenuation", False),
    ("SiphonActivate", "lazarus_sp_powersiphon_activate", None, 0.30, 35, "TerminusSiphonAttenuation", False),
    ("SiphonLoop", "lazarus_sp_powersiphon_loop", "lazarus_sp_powersiphon_loop_stop", 0.22, 30, "TerminusSiphonAttenuation", True),
    ("SiphonEnd", "lazarus_sp_powersiphon_end", None, 0.25, 30, "TerminusSiphonAttenuation", False),
    ("SiphonImpact", "lazarus_sp_powersiphon_impact", None, 0.30, 35, "TerminusSiphonAttenuation", False),
    ("SiphonCharge", "lazarus_sp_powersiphon_charge", None, 0.25, 30, "TerminusSiphonAttenuation", False),
    ("ShatterfallLeap", "lazarus_sp_shatterfall_leap", None, 0.35, 45, "TerminusAbilityAttenuation", False),
    ("ShatterfallImpact", "lazarus_sp_shatterfall_impact", None, 0.45, 55, "TerminusAbilityAttenuation", False),
    ("UltimateActivation", "lazarus_sp_ultimate_activation", None, 0.45, 60, "TerminusUltimateAttenuation", False),
    ("UltimateForming", "lazarus_sp_ultimate_forming", None, 0.40, 55, "TerminusUltimateAttenuation", False),
    ("UltimateExplosion", "lazarus_sp_ultimate_explo", None, 0.55, 70, "TerminusUltimateAttenuation", False),
    ("Footsteps", "lazarus_mvt_footsteps_", None, 0.16, 18, "TerminusFootstepAttenuation", False),
    ("Jump", "lazarus_mvt_jump_", None, 0.18, 20, "TerminusFootstepAttenuation", False),
    ("Land", "lazarus_mvt_land_", None, 0.22, 22, "TerminusFootstepAttenuation", False),
    ("ArmorHeavy", "lazarus_mvt_armor_heavy_", None, 0.18, 20, "TerminusFootstepAttenuation", False),
]

ATTENUATIONS = {
    "TerminusWeaponAttenuation": 55,
    "TerminusAbilityAttenuation": 55,
    "TerminusFootstepAttenuation": 18,
    "TerminusSiphonAttenuation": 30,
    "TerminusUltimateAttenuation": 80,
}


def volume_db(linear: float) -> float:
    return 20 * math.log10(max(0.0001, linear))


def select_files():
    result = {}
    for group, prefix, exclude, *_ in GROUPS:
        files = []
        for path in AUDIO.glob("*.ogg"):
            name = path.name.lower()
            if not name.startswith(prefix.lower()):
                continue
            if exclude and name.startswith(exclude.lower()):
                continue
            files.append(path)
        files.sort(key=lambda p: p.name)
        if not files:
            raise RuntimeError(f"No audio files for {group}")
        result[group] = files
    return result


def convert_to_wav(files):
    ORIGINALS.mkdir(parents=True, exist_ok=True)
    for source in files:
        target = ORIGINALS / (source.stem + ".wav")
        if target.exists() and target.stat().st_mtime >= source.stat().st_mtime:
            continue
        subprocess.run([
            "ffmpeg", "-nostdin", "-y", "-loglevel", "error",
            "-i", str(source), "-c:a", "pcm_s16le", str(target)
        ], check=True)
        print("WAV", target.name)


def ensure_folder(client, parent, name):
    return client.call("ak.wwise.core.object.create", {
        "parent": parent,
        "type": "Folder",
        "name": name,
        "onNameConflict": "merge",
    })["id"]


def build_project(files_by_group):
    manifest = {}
    with WaapiClient(url=WAAPI_URL, allow_exception=True) as client:
        actor_root = ensure_folder(client, r"\Actor-Mixer Hierarchy\Default Work Unit", "Terminus")
        event_root = ensure_folder(client, r"\Events\Default Work Unit", "Terminus")

        attenuation_ids = {}
        for name, radius in ATTENUATIONS.items():
            created = client.call("ak.wwise.core.object.create", {
                "parent": r"\Attenuations\Default Work Unit",
                "type": "Attenuation",
                "name": name,
                "onNameConflict": "merge",
            })
            attenuation_ids[name] = created["id"]
            client.call("ak.wwise.core.object.set", {
                "objects": [{"object": created["id"], "@RadiusMax": radius}],
                "onNameConflict": "merge",
            })

        bank = client.call("ak.wwise.core.object.create", {
            "parent": r"\SoundBanks\Default Work Unit",
            "type": "SoundBank",
            "name": "TerminusSoundbank",
            "onNameConflict": "merge",
        })

        for group, prefix, exclude, linear_volume, max_distance, attenuation_name, looping in GROUPS:
            sources = files_by_group[group]
            ensure_folder(client, actor_root, group)
            ensure_folder(client, event_root, group)
            imports = []
            for source in sources:
                wav = ORIGINALS / (source.stem + ".wav")
                imports.append({
                    "audioFile": str(wav),
                    "objectPath": f"\\Actor-Mixer Hierarchy\\Default Work Unit\\Terminus\\{group}\\<Sound SFX>{source.stem}",
                })
            for start in range(0, len(imports), 40):
                client.call("ak.wwise.core.audio.import", {
                    "importOperation": "useExisting",
                    "default": {"importLanguage": "SFX"},
                    "imports": imports[start:start + 40],
                }, {"platform": "Windows", "return": ["id", "name"]})

            sound_updates = []
            event_names = []
            for source in sources:
                stem = source.stem
                sound_path = f"\\Actor-Mixer Hierarchy\\Default Work Unit\\Terminus\\{group}\\{stem}"
                event_name = "Play_" + stem
                event_names.append(event_name)
                sound_updates.append({
                    "object": sound_path,
                    "@Volume": volume_db(linear_volume),
                    "@IsLoopingEnabled": looping,
                    "@Attenuation": attenuation_ids[attenuation_name],
                })
                client.call("ak.wwise.core.object.create", {
                    "parent": f"\\Events\\Default Work Unit\\Terminus\\{group}",
                    "type": "Event",
                    "name": event_name,
                    "onNameConflict": "merge",
                    "children": [{
                        "name": "",
                        "type": "Action",
                        "@ActionType": 1,
                        "@Target": sound_path,
                    }],
                })
            client.call("ak.wwise.core.object.set", {
                "objects": sound_updates,
                "onNameConflict": "merge",
            })
            client.call("ak.wwise.core.soundbank.setInclusions", {
                "soundbank": bank["id"],
                "operation": "add",
                "inclusions": [{
                    "object": f"\\Events\\Default Work Unit\\Terminus\\{group}",
                    "filter": ["events", "structures", "media"],
                }],
            })
            manifest[group] = {
                "events": event_names,
                "volume": linear_volume,
                "max_distance": max_distance,
                "loop": looping,
            }
            print("WWISE_GROUP", group, len(sources))

        client.call("ak.wwise.core.project.save", {})
    return manifest


def main():
    files_by_group = select_files()
    all_files = [path for paths in files_by_group.values() for path in paths]
    print("AUDIO_FILES", len(all_files))
    convert_to_wav(all_files)
    manifest = build_project(files_by_group)
    output = ROOT / "TerminusSurvivorWWISE" / "terminus_sound_manifest.json"
    output.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print("MANIFEST", output)


if __name__ == "__main__":
    main()
