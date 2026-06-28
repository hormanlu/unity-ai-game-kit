#!/usr/bin/env python3
"""Create a new Unity AI Game Kit project from a template."""

from __future__ import annotations

import argparse
import datetime as dt
import json
import shutil
import uuid
from pathlib import Path


KIT_ROOT = Path(__file__).resolve().parents[1]
MANIFEST_PATH = KIT_ROOT / "gamekit.manifest.json"


def load_manifest() -> dict:
    with MANIFEST_PATH.open("r", encoding="utf-8") as file:
        return json.load(file)


def copy_tree(src: Path, dst: Path) -> None:
    if not src.exists():
        raise FileNotFoundError(f"Template path not found: {src}")
    shutil.copytree(src, dst, dirs_exist_ok=True)


def write_lock(target_dir: Path, project_name: str, template_id: str, manifest: dict) -> None:
    lock = {
        "schema": "unity-ai-game-kit.lock",
        "schemaVersion": "0.1.0",
        "projectName": project_name,
        "kitName": manifest["kitName"],
        "kitVersion": manifest["kitVersion"],
        "kitRootAtCreation": str(KIT_ROOT),
        "unityVersion": manifest["unity"]["baseline"],
        "template": template_id,
        "packageInstallMode": manifest["generatedProject"]["packageInstallMode"],
        "packages": manifest["packages"],
        "createdAt": dt.datetime.now(dt.timezone.utc).isoformat()
    }
    with (target_dir / manifest["generatedProject"]["lockFile"]).open("w", encoding="utf-8") as file:
        json.dump(lock, file, ensure_ascii=False, indent=2)
        file.write("\n")


def ensure_safe_target(target_dir: Path, force: bool) -> None:
    if not target_dir.exists():
        target_dir.mkdir(parents=True)
        return
    if force:
        return
    existing = [item.name for item in target_dir.iterdir() if item.name != ".DS_Store"]
    if existing:
        raise SystemExit(
            f"Target directory is not empty: {target_dir}\n"
            "Pass --force only when you intentionally want to merge template files."
        )


def copy_packages(target_dir: Path, package_ids: list[str]) -> None:
    packages_dir = target_dir / "packages"
    packages_dir.mkdir(parents=True, exist_ok=True)
    for package_id in package_ids:
        src = KIT_ROOT / "packages" / package_id
        dst = packages_dir / package_id
        if not src.exists():
            raise FileNotFoundError(f"Package not found: {src}")
        if dst.exists():
            shutil.rmtree(dst)
        shutil.copytree(src, dst)



def remove_template_package_lock(target_dir: Path) -> None:
    package_lock_path = target_dir / "Game" / "UnityProject" / "Packages" / "packages-lock.json"
    if package_lock_path.exists():
        package_lock_path.unlink()


def normalize_project_manifest(target_dir: Path, package_ids: list[str]) -> None:
    manifest_path = target_dir / "Game" / "UnityProject" / "Packages" / "manifest.json"
    if not manifest_path.exists():
        return
    with manifest_path.open("r", encoding="utf-8") as file:
        package_manifest = json.load(file)
    dependencies = package_manifest.setdefault("dependencies", {})
    for package_id in package_ids:
        if package_id in dependencies:
            dependencies[package_id] = f"file:../../../packages/{package_id}"
    with manifest_path.open("w", encoding="utf-8") as file:
        json.dump(package_manifest, file, ensure_ascii=False, indent=2)
        file.write("\n")


def personalize_project(target_dir: Path, project_name: str) -> None:
    replacements = {
        "UnityAIGameKitProject": project_name,
        "11111111111111111111111111111111": uuid.uuid4().hex
    }
    paths = [
        target_dir / "Game" / "UnityProject" / "ProjectSettings" / "ProjectSettings.asset",
        target_dir / "Docs" / "Data" / "TestRun" / "Framework" / "testrun-package-smoke.json"
    ]
    for path in paths:
        if not path.exists():
            continue
        text = path.read_text(encoding="utf-8")
        for source, target in replacements.items():
            text = text.replace(source, target)
        path.write_text(text, encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-name", required=True)
    parser.add_argument("--target-dir", required=True)
    parser.add_argument("--template", default=None)
    parser.add_argument("--force", action="store_true")
    args = parser.parse_args()

    manifest = load_manifest()
    template_id = args.template or manifest["defaultTemplate"]
    template = next((item for item in manifest["templates"] if item["id"] == template_id), None)
    if not template:
        raise SystemExit(f"Unknown template: {template_id}")

    target_dir = Path(args.target_dir).expanduser().resolve()
    ensure_safe_target(target_dir, args.force)

    copy_tree(KIT_ROOT / template["path"], target_dir)
    remove_template_package_lock(target_dir)
    copy_packages(target_dir, manifest["packages"])
    normalize_project_manifest(target_dir, manifest["packages"])
    personalize_project(target_dir, args.project_name)
    write_lock(target_dir, args.project_name, template_id, manifest)

    print(f"PROJECT_DIR={target_dir}")
    print(f"TEMPLATE={template_id}")
    print(f"PACKAGE_COUNT={len(manifest['packages'])}")
    print(f"LOCK_FILE={target_dir / manifest['generatedProject']['lockFile']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
