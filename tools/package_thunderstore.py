#!/usr/bin/env python3
"""Build a Thunderstore-ready zip for TerminusSurvivor.

Run from the project root:
    python tools/package_thunderstore.py            # package what is built
    python tools/package_thunderstore.py --build    # dotnet build first

The zip layout follows the DrogozSurvivor packages:
    manifest.json, README.md, CHANGELOG.md, THIRD_PARTY_NOTICES.md, icon.png
    TerminusSurvivor/TerminusSurvivor.dll
    TerminusSurvivor/terminusassetbundle
    TerminusSurvivor/SoundBanks/TerminusSoundbank.bnk
"""

from __future__ import annotations

import argparse
import json
import re
import struct
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "manifest.json"
ICON = ROOT / "icon.png"
DLL = ROOT / "bin" / "Release" / "netstandard2.1" / "TerminusSurvivor.dll"
BUNDLE = ROOT / "TerminusSurvivorUnityProject" / "AssetBundles" / "terminusassetbundle"
BANK = ROOT / "Assets" / "Audio" / "TerminusSoundbank.bnk"
PLUGIN_SOURCE = ROOT / "TerminusSurvivorPlugin.cs"
DIST = ROOT / "dist"

ROOT_FILES = ["manifest.json", "README.md", "CHANGELOG.md", "THIRD_PARTY_NOTICES.md", "icon.png"]
PLUGIN_FILES = [
    (DLL, "TerminusSurvivor/TerminusSurvivor.dll"),
    (BUNDLE, "TerminusSurvivor/terminusassetbundle"),
    (BANK, "TerminusSurvivor/SoundBanks/TerminusSoundbank.bnk"),
]


def png_size(path: Path) -> tuple[int, int]:
    with path.open("rb") as handle:
        header = handle.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path} is not a PNG")
    return struct.unpack(">II", header[16:24])


def plugin_version() -> str | None:
    text = PLUGIN_SOURCE.read_text(encoding="utf-8")
    match = re.search(r'MODVERSION\s*=\s*"([^"]+)"', text)
    return match.group(1) if match else None


def build() -> None:
    subprocess.run(["dotnet", "build", "TerminusSurvivor.csproj", "-c", "Release", "--no-restore"],
                   cwd=ROOT, check=True)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", action="store_true", help="run dotnet build first")
    parser.add_argument("--dev", action="store_true",
                        help="name the zip <Name>-<version>-dev.zip (dev build with debug logging on)")
    args = parser.parse_args()

    if args.build:
        build()

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    name = manifest["name"]
    version = manifest["version_number"]

    code_version = plugin_version()
    if code_version and code_version != version:
        print(f"WARNING: manifest {version} != MODVERSION {code_version} in TerminusSurvivorPlugin.cs")
    for field in ("name", "version_number", "website_url", "description", "dependencies"):
        if field not in manifest:
            raise SystemExit(f"manifest.json is missing '{field}'")

    if ICON.is_file():
        width, height = png_size(ICON)
        if (width, height) != (256, 256):
            print(f"WARNING: icon.png is {width}x{height}, Thunderstore wants 256x256")

    missing = [str(path.relative_to(ROOT)) for path, _ in PLUGIN_FILES if not path.is_file()]
    missing += [name for name in ROOT_FILES if not (ROOT / name).is_file()]
    if missing:
        raise SystemExit("Missing files (build the DLL, bundle, and bank first): " + ", ".join(missing))

    DIST.mkdir(exist_ok=True)
    suffix = "-dev" if args.dev else ""
    output = DIST / f"{name}-{version}{suffix}.zip"
    if output.exists():
        output.unlink()

    with zipfile.ZipFile(output, "w", zipfile.ZIP_DEFLATED) as archive:
        for name_in_zip in ROOT_FILES:
            archive.write(ROOT / name_in_zip, name_in_zip)
        for path, name_in_zip in PLUGIN_FILES:
            archive.write(path, name_in_zip)

    size = output.stat().st_size
    print(f"Wrote {output.relative_to(ROOT)} ({size / (1024 * 1024):.1f} MB)")
    with zipfile.ZipFile(output) as archive:
        for entry in archive.infolist():
            print(f"  {entry.file_size:>10}  {entry.filename}")


if __name__ == "__main__":
    main()
