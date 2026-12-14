#!/usr/bin/env python3
"""Validate metadata and build a clean BepInEx release ZIP with checksums."""
from __future__ import annotations

import argparse
import hashlib
import json
import shutil
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1024 * 1024), b""):
            h.update(block)
    return h.hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--version", default="1.0.0")
    parser.add_argument("--configuration", default="Release")
    parser.add_argument("--framework", default="net472")
    args = parser.parse_args()

    info = json.loads((ROOT / "info.json").read_text(encoding="utf-8"))
    manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
    assert info["author"] == "Tat-Akat-153"
    assert info["version"] == args.version == manifest["version_number"]
    assert info["description"].strip() and info["long_description"].strip()
    assert info["dsp"]["guid"] == "io.github.tat-akat-153.tatverticallogistics"

    dll = ROOT / "src/TatVerticalLogistics/bin" / args.configuration / args.framework / "TatVerticalLogistics.dll"
    if not dll.exists():
        raise SystemExit(f"Missing {dll}. Build the plugin first.")

    stage = ROOT / "package/BepInEx/plugins/TatVerticalLogistics"
    stage.mkdir(parents=True, exist_ok=True)
    shutil.copy2(dll, stage / dll.name)
    for name in ["info.json", "manifest.json", "README.md", "README.zh-CN.md", "CHANGELOG.md", "LICENSE"]:
        source = ROOT / name
        if source.exists():
            shutil.copy2(source, stage / name)
    icon = ROOT / "assets/icon.png"
    if not icon.exists():
        raise SystemExit("Missing assets/icon.png; run tools/export_art.py first.")
    shutil.copy2(icon, stage / "icon.png")

    dist = ROOT / "dist"
    dist.mkdir(exist_ok=True)
    archive = dist / f"TatVerticalLogistics-{args.version}.zip"
    files = sorted((ROOT / "package").rglob("*"))
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for path in files:
            if not path.is_file() or path.suffix in {".pdb", ".mdb"}:
                continue
            arcname = path.relative_to(ROOT / "package").as_posix()
            z.write(path, arcname)
        # Thunderstore expects icon.png at package root as well as in the plugin folder.
        z.write(icon, "icon.png")
        z.write(ROOT / "manifest.json", "manifest.json")
        z.write(ROOT / "README.md", "README.md")
        z.write(ROOT / "CHANGELOG.md", "CHANGELOG.md")
        z.write(ROOT / "LICENSE", "LICENSE")

    with zipfile.ZipFile(archive) as z:
        bad = z.testzip()
        assert bad is None, bad
        names = set(z.namelist())
        required = {
            f"BepInEx/plugins/TatVerticalLogistics/TatVerticalLogistics.dll",
            f"BepInEx/plugins/TatVerticalLogistics/info.json",
            f"BepInEx/plugins/TatVerticalLogistics/manifest.json",
            "icon.png", "manifest.json", "README.md",
        }
        missing = required - names
        assert not missing, missing
        assert not any(n.endswith((".pdb", ".dll.config", ".exe")) and "TatVertical" not in n for n in names)

    digest = sha256(archive)
    checksum = archive.with_suffix(".zip.sha256")
    checksum.write_text(f"{digest}  {archive.name}\n", encoding="ascii")
    print(f"Package: {archive} ({archive.stat().st_size:,} bytes)")
    print(f"SHA256:  {digest}")
    print(f"Files:   {len(names)}")


if __name__ == "__main__":
    main()
