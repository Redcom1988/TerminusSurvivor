#!/usr/bin/env python3
"""Render the Terminus (Lazarus) Wwise recipes to OGG files.

Run from the TerminusSurvivor project root:
    python tools/extract_terminus_audio.py

Reads tools/terminus_txtp_pc and tools/terminus_txtp_wep, renders each recipe
with vgmstream, encodes OGG with ffmpeg, and writes a duration manifest.
"""

from __future__ import annotations

import json
import re
import subprocess
from pathlib import Path

from terminus_events import EVENTS, fnv1

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "tools"
OUT = ROOT / "Assets" / "Audio"
WAV_DIR = TOOLS / "rendered_wav"
MANIFEST = OUT / "terminus_sound_manifest.json"

VGMSTREAM = TOOLS / "vgmstream" / "vgmstream-cli.exe"
FFMPEG = "ffmpeg"
FFPROBE = "ffprobe"

RECIPE_DIRS = [TOOLS / "terminus_txtp_pc", TOOLS / "terminus_txtp_wep"]

EVENT_PATH = re.compile(r"CAkEvent\[\d+\]\s+(\d+)")


def event_id_of(recipe: Path) -> int | None:
    text = recipe.read_text(encoding="utf-8", errors="ignore")
    match = EVENT_PATH.search(text)
    return int(match.group(1)) if match else None


def run(command: list[str]) -> None:
    subprocess.run(command, cwd=ROOT, check=True)


def duration_of(path: Path) -> float:
    result = subprocess.run(
        [FFPROBE, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)],
        cwd=ROOT, check=True, capture_output=True, text=True,
    )
    return float(result.stdout.strip())


def main() -> None:
    if not VGMSTREAM.is_file():
        raise FileNotFoundError(VGMSTREAM)

    OUT.mkdir(parents=True, exist_ok=True)
    WAV_DIR.mkdir(parents=True, exist_ok=True)

    name_by_id = {fnv1(event): event for event in EVENTS}

    records = []
    counters: dict[str, int] = {}
    for recipe_dir in RECIPE_DIRS:
        for recipe in sorted(recipe_dir.glob("*.txtp")):
            event_id = event_id_of(recipe)
            if event_id not in name_by_id:
                continue
            event = name_by_id[event_id]
            counters[event] = counters.get(event, 0) + 1
            index = counters[event]
            stem = event if index == 1 else f"{event}_{index:02d}"

            wav = WAV_DIR / f"{stem}.wav"
            ogg = OUT / f"{stem}.ogg"
            run([str(VGMSTREAM), "-w", "-i", "-o", str(wav), str(recipe)])
            run([FFMPEG, "-y", "-nostdin", "-i", str(wav), "-ar", "44100", "-ac", "2",
                 "-c:a", "libvorbis", "-q:a", "5", str(ogg)])

            records.append({
                "event": event,
                "event_id": event_id,
                "ogg": ogg.name,
                "duration": round(duration_of(ogg), 3),
                "recipe": str(recipe.relative_to(ROOT)).replace("\\", "/"),
            })
            print(f"{ogg.name:55s} {records[-1]['duration']:7.3f}s")

    MANIFEST.write_text(json.dumps(records, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(records)} OGG files. Manifest: {MANIFEST.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
