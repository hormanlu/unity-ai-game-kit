#!/usr/bin/env python3
"""Verify a Unity AI Game Kit repository or generated project."""

from __future__ import annotations

import argparse
import json
from pathlib import Path


KIT_ROOT = Path(__file__).resolve().parents[1]
MANIFEST_PATH = KIT_ROOT / "gamekit.manifest.json"


def load_manifest() -> dict:
    with MANIFEST_PATH.open("r", encoding="utf-8") as file:
        return json.load(file)


def verify_kit(manifest: dict) -> list[str]:
    errors: list[str] = []
    for package_id in manifest["packages"]:
        package_dir = KIT_ROOT / "packages" / package_id
        if not package_dir.exists():
            errors.append(f"Missing package: packages/{package_id}")
            continue
        if not (package_dir / "package.json").exists():
            errors.append(f"Missing package.json: packages/{package_id}/package.json")
    for standard in manifest["standards"]:
        if not (KIT_ROOT / standard).exists():
            errors.append(f"Missing standard: {standard}")
    for template in manifest["templates"]:
        if not (KIT_ROOT / template["path"]).exists():
            errors.append(f"Missing template: {template['path']}")
    return errors


def verify_project(project_dir: Path, manifest: dict) -> list[str]:
    errors: list[str] = []
    for relative in manifest["verification"]["requiredPaths"]:
        if not (project_dir / relative).exists():
            errors.append(f"Missing project path: {relative}")
    lock_path = project_dir / manifest["generatedProject"]["lockFile"]
    if lock_path.exists():
        try:
            lock = json.loads(lock_path.read_text(encoding="utf-8"))
        except json.JSONDecodeError as error:
            errors.append(f"Invalid lock json: {error}")
        else:
            for package_id in lock.get("packages", []):
                if not (project_dir / "packages" / package_id / "package.json").exists():
                    errors.append(f"Missing locked package: packages/{package_id}")
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-dir", default=None, help="Generated project directory to verify.")
    args = parser.parse_args()

    manifest = load_manifest()
    errors = verify_kit(manifest)
    if args.project_dir:
        errors.extend(verify_project(Path(args.project_dir).expanduser().resolve(), manifest))

    if errors:
        print("VERIFY_RESULT=failed")
        for error in errors:
            print(f"ERROR={error}")
        return 1

    print("VERIFY_RESULT=passed")
    print(f"KIT_ROOT={KIT_ROOT}")
    if args.project_dir:
        print(f"PROJECT_DIR={Path(args.project_dir).expanduser().resolve()}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
