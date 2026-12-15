#!/usr/bin/env python3
"""Validate complete metadata and build a clean BepInEx + Thunderstore ZIP."""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PLUGIN_DIR = Path("BepInEx/plugins/TatVerticalLogistics")
REQUIRED_DOCS = [
    "info.json", "manifest.json", "README.md", "README.zh-CN.md",
    "CHANGELOG.md", "LICENSE", "icon.png",
]


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1024 * 1024), b""):
            h.update(block)
    return h.hexdigest()


def validate_metadata(version: str) -> tuple[dict, dict]:
    info = json.loads((ROOT / "info.json").read_text(encoding="utf-8"))
    manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))

    assert info["name"] == manifest["name"] == "TatVerticalLogistics"
    assert info["author"] == "Tat-Akat-153"
    assert info["version"] == manifest["version_number"] == version
    assert re.fullmatch(r"\d+\.\d+\.\d+", version)
    assert info["description"].strip() and len(info["description"]) >= 120
    assert info["description_zh_cn"].strip() and len(info["description_zh_cn"]) >= 80
    assert info["long_description"].strip()
    assert info["long_description_zh_cn"].strip()
    assert info["license"] == "MIT"
    assert info["homepage"] == info["source"] == info["repository"]["url"].removesuffix(".git")
    assert info["bug_report_url"].endswith("/issues")
    assert info["game"]["id"] == "dyson-sphere-program"
    assert info["loader"]["name"] == "BepInEx"
    assert info["loader"]["plugin_guid"] == "io.github.tat-akat-153.tatverticallogistics"
    assert info["dsp"]["guid"] == info["loader"]["plugin_guid"]
    assert info["dsp"]["plugin_dll"] == str(PLUGIN_DIR / "TatVerticalLogistics.dll")
    assert info["dsp"]["requires_mod_save"] is False
    assert info["dsp"]["requires_custom_content_registry"] is False
    assert info["dsp"]["adds_items"] is False and info["dsp"]["adds_buildings"] is False
    assert not info["dependencies"]["required_mods"]
    assert manifest["dependencies"] == ["xiaoye97-BepInEx-5.4.17"]
    assert "factorio_version" not in info and "base >=" not in manifest["dependencies"]
    assert len(info["controls"]) == 1
    assert {x["key"] for x in info["config"]["keys"]} == {
        "RememberedMode", "VerboseLogging",
    }
    remembered = next(x for x in info["config"]["keys"] if x["key"] == "RememberedMode")
    assert remembered["default"] == "Ramp"
    assert remembered["updated_by_tab"] is True
    assert set(remembered["allowed"]) == {
        "VerticalThenHorizontal", "HorizontalThenVertical", "Ramp",
    }
    assert [x["id"] for x in info["route_modes"]] == [
        "Ramp", "VerticalThenHorizontal", "HorizontalThenVertical",
    ]
    assert info["route_modes"][0]["initial_default"] is True
    assert all(not x["initial_default"] for x in info["route_modes"][1:])
    behavior = info["behavior"]
    assert behavior["initial_mode"] == "Ramp"
    assert behavior["changes_only_on_tab"] is True
    assert behavior["automatic_length_based_switching"] is False
    assert behavior["automatic_height_based_switching"] is False
    assert behavior["remember_tab_selection"] is True
    assert behavior["apply_to_next_drag"] is True
    assert behavior["persist_across_game_restart"] is True
    assert info["controls"][0]["default_key"] == "Tab"
    assert info["controls"][0]["updates_config_key"] == "General.RememberedMode"
    assert info["verification"]["unit_tests"] >= 13
    assert info["verification"]["live_game_tested"] is False
    assert "no automatic length- or height-based switching" in info["description_en"].lower()
    assert "不会根据长度或高度自动切换" in info["description_zh_cn"]
    assert "rememberedmode" in info["long_description_zh_cn"].lower()
    for doc in REQUIRED_DOCS:
        source = ROOT / "assets/icon.png" if doc == "icon.png" else ROOT / doc
        assert source.is_file(), f"Missing {source}"
    return info, manifest


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--version", default="3.1.0")
    parser.add_argument("--configuration", default="Release")
    parser.add_argument("--framework", default="net472")
    args = parser.parse_args()

    info, _ = validate_metadata(args.version)
    dll = ROOT / "src/TatVerticalLogistics/bin" / args.configuration / args.framework / "TatVerticalLogistics.dll"
    if not dll.exists():
        raise SystemExit(f"Missing {dll}. Build the plugin first.")

    stage = ROOT / "package" / PLUGIN_DIR
    if stage.exists():
        for old in stage.iterdir():
            if old.is_file():
                old.unlink()
    stage.mkdir(parents=True, exist_ok=True)

    import shutil
    shutil.copy2(dll, stage / dll.name)
    for name in REQUIRED_DOCS:
        source = ROOT / "assets/icon.png" if name == "icon.png" else ROOT / name
        shutil.copy2(source, stage / name)

    dist = ROOT / "dist"
    dist.mkdir(exist_ok=True)
    archive = dist / f"TatVerticalLogistics-{args.version}.zip"
    files = sorted(p for p in (ROOT / "package").rglob("*") if p.is_file())
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for path in files:
            if path.suffix in {".pdb", ".mdb", ".xml"}:
                continue
            z.write(path, path.relative_to(ROOT / "package").as_posix())
        # Thunderstore expects metadata, README, changelog and icon at archive root too.
        for name in ["manifest.json", "README.md", "README.zh-CN.md", "CHANGELOG.md", "LICENSE"]:
            z.write(ROOT / name, name)
        z.write(ROOT / "assets/icon.png", "icon.png")

    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        names = set(z.namelist())
        required = {str(PLUGIN_DIR / "TatVerticalLogistics.dll")}
        required |= {str(PLUGIN_DIR / n) for n in REQUIRED_DOCS}
        required |= {"icon.png", "manifest.json", "README.md", "README.zh-CN.md", "CHANGELOG.md"}
        missing = required - names
        assert not missing, f"Archive missing: {sorted(missing)}"
        assert len([n for n in names if n.endswith("TatVerticalLogistics.dll")]) == 1
        assert not any(n.endswith((".pdb", ".mdb", ".exe")) for n in names)
        assert not any("LoadBank" in n or "PowerRegistry" in n or "/src/" in n for n in names)
        for name in ("info.json", "manifest.json"):
            inside = json.loads(z.read(str(PLUGIN_DIR / name)))
            if name == "info.json":
                assert inside["version"] == args.version
            else:
                assert inside["version_number"] == args.version

    digest = sha256(archive)
    checksum = archive.with_suffix(".zip.sha256")
    checksum.write_text(f"{digest}  {archive.name}\n", encoding="ascii")
    print(f"Metadata: complete ({len(info['tags'])} tags, bilingual descriptions)")
    print(f"Package:  {archive} ({archive.stat().st_size:,} bytes)")
    print(f"SHA256:   {digest}")
    print(f"Files:    {len(names)}")


if __name__ == "__main__":
    main()
