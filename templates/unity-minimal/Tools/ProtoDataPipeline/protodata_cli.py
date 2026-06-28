#!/usr/bin/env python3
"""Repository-managed CSV/Protobuf/GameData pipeline for Unity AI Game Kit projects."""
from __future__ import annotations

import argparse
import csv
import json
import platform as py_platform
import re
import shutil
import struct
import subprocess
import sys
import urllib.request
import zipfile
from datetime import datetime, timezone
from pathlib import Path

SCRIPT_PATH = Path(__file__).resolve()
TOOL_ROOT = SCRIPT_PATH.parent
REPO_ROOT = TOOL_ROOT.parent.parent
UNITY_PROJECT_ROOT = REPO_ROOT / "Game" / "UnityProject"
DEFAULT_INSTALL_ROOT = TOOL_ROOT / "ThirdParty" / "protoc"
DEFAULT_BUNDLED_ROOT = TOOL_ROOT / "Bundled"
DEFAULT_DOWNLOAD_ROOT = TOOL_ROOT / "ThirdParty" / "downloads"
DEFAULT_NUGET_DOWNLOAD_ROOT = DEFAULT_DOWNLOAD_ROOT / "nuget"
DEFAULT_PACKAGE_CACHE_ROOT = TOOL_ROOT / "ThirdParty" / "nuget"
DEFAULT_UNITY_PLUGINS_ROOT = UNITY_PROJECT_ROOT / "Packages" / "com.ai.framework" / "Runtime" / "Plugins" / "GoogleProtobuf"
DEFAULT_SOURCE_ROOT = REPO_ROOT / "Docs" / "Data" / "Tables"
DEFAULT_PROTO_INCLUDE_ROOT = REPO_ROOT / "Docs" / "Data" / "Proto"
DEFAULT_PROTOCOLS_OUTPUT_ROOT = UNITY_PROJECT_ROOT / "Assets" / "Scripts" / "Generated" / "Protocols"
DEFAULT_COMMON_OUTPUT_ROOT = UNITY_PROJECT_ROOT / "Assets" / "Scripts" / "Generated" / "Common"
DEFAULT_TABLES_OUTPUT_ROOT = UNITY_PROJECT_ROOT / "Assets" / "Scripts" / "Generated" / "Tables"
DEFAULT_OUTPUT_ROOT = REPO_ROOT / "GameData" / "Bytes"
DEFAULT_STREAMING_ASSETS_ROOT = UNITY_PROJECT_ROOT / "Assets" / "StreamingAssets" / "GameData"
DEFAULT_PREVIEW_OUTPUT_ROOT = REPO_ROOT / "Generated" / "ProtoDataPipeline" / "DataPreview"
DEFAULT_SCHEMA_OUTPUT_ROOT = REPO_ROOT / "Generated" / "ProtoDataPipeline" / "SchemaPreview"
DEFAULT_REPORT_ROOT = REPO_ROOT / "Generated" / "ProtoDataPipeline" / "Reports"
HTTP_HEADERS = {"User-Agent": "UnityAIGameKit-ProtoDataPipeline"}
PROTO_SCALAR_TYPES = {"string", "bool", "int32", "int64", "uint32", "uint64", "sint32", "sint64", "float", "double"}

class UserError(RuntimeError):
    pass

def timestamp_utc() -> str:
    return datetime.now(timezone.utc).isoformat().replace("+00:00", "Z")

def resolve_path(path_text: str | None, default: Path) -> Path:
    if path_text:
        path = Path(path_text)
        if not path.is_absolute():
            path = REPO_ROOT / path
        return path.resolve()
    return default.resolve()

def ensure_exists(path: Path, label: str) -> None:
    if not path.exists():
        raise UserError(f"{label} not found: {path}")

def detect_platform(requested: str) -> str:
    if requested != "auto":
        return requested
    if sys.platform.startswith("win"):
        return "win64"
    if sys.platform == "darwin":
        machine = py_platform.machine().lower()
        if machine in ("arm64", "aarch64"):
            return "osx-aarch_64"
        if machine in ("x86_64", "amd64"):
            return "osx-x86_64"
    if sys.platform.startswith("linux"):
        return "linux-x86_64"
    raise UserError(f"Unsupported host platform: {sys.platform}")

def get_protoc_executable_name(target_platform: str) -> str:
    return "protoc.exe" if target_platform == "win64" else "protoc"

def resolve_release_tag(requested_version: str) -> str:
    if requested_version != "latest":
        return requested_version if requested_version.startswith("v") else f"v{requested_version}"
    request = urllib.request.Request("https://github.com/protocolbuffers/protobuf/releases/latest", headers=HTTP_HEADERS)
    with urllib.request.urlopen(request) as response:
        final_url = response.geturl()
    tag = final_url.rstrip("/").split("/")[-1]
    if not tag.startswith("v"):
        raise UserError(f"Failed to resolve latest protoc release tag from: {final_url}")
    return tag

def resolve_bundled_archive(requested_version: str, target_platform: str) -> Path | None:
    if not DEFAULT_BUNDLED_ROOT.exists():
        return None
    if requested_version == "latest":
        candidates = sorted(DEFAULT_BUNDLED_ROOT.glob(f"protoc-*-{target_platform}.zip"), reverse=True)
        return candidates[0] if candidates else None
    version_name = requested_version.removeprefix("v")
    candidate = DEFAULT_BUNDLED_ROOT / f"protoc-{version_name}-{target_platform}.zip"
    return candidate if candidate.exists() else None

def download_file(url: str, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    request = urllib.request.Request(url, headers=HTTP_HEADERS)
    with urllib.request.urlopen(request) as response, destination.open("wb") as output:
        shutil.copyfileobj(response, output)

def run_command(command: list[str], cwd: Path | None = None) -> None:
    completed = subprocess.run(command, cwd=str(cwd) if cwd else None, check=False)
    if completed.returncode != 0:
        raise UserError(f"Command failed with exit code {completed.returncode}: {' '.join(command)}")

def find_protoc(install_root: Path, version: str, target_platform: str) -> Path:
    if not install_root.exists():
        raise UserError(f"protoc is not installed under {install_root}. Run install-protoc first.")
    candidates = [install_root / version.removeprefix("v")] if version else sorted([p for p in install_root.iterdir() if p.is_dir()], reverse=True)
    exe_name = get_protoc_executable_name(target_platform)
    for candidate in candidates:
        protoc_path = candidate / target_platform / "bin" / exe_name
        if protoc_path.exists():
            return protoc_path
    raise UserError(f"protoc executable was not found under {install_root}.")

def install_protoc(args: argparse.Namespace) -> int:
    target_platform = detect_platform(args.platform)
    install_root = resolve_path(args.install_root, DEFAULT_INSTALL_ROOT)
    bundled_archive = resolve_bundled_archive(args.version, target_platform)
    if bundled_archive is not None:
        asset_name = bundled_archive.name
        version_name = asset_name.removeprefix("protoc-").removesuffix(f"-{target_platform}.zip")
        tag = f"v{version_name}"
        zip_path = bundled_archive
    else:
        tag = resolve_release_tag(args.version)
        version_name = tag.removeprefix("v")
        asset_name = f"protoc-{version_name}-{target_platform}.zip"
        zip_path = DEFAULT_DOWNLOAD_ROOT / asset_name
        if not zip_path.exists() or args.force:
            url = f"https://github.com/protocolbuffers/protobuf/releases/download/{tag}/{asset_name}"
            print(f"[ProtoData] Downloading protoc: {url}")
            download_file(url, zip_path)
    target_path = install_root / version_name / target_platform
    protoc_path = target_path / "bin" / get_protoc_executable_name(target_platform)
    if protoc_path.exists() and not args.force:
        print(f"[ProtoData] protoc already installed: {protoc_path}")
        return 0
    if target_path.exists():
        shutil.rmtree(target_path)
    target_path.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(zip_path, "r") as archive:
        archive.extractall(target_path)
    (target_path / "protoc-install.json").write_text(json.dumps({"version": version_name, "platform": target_platform, "installedAtUtc": timestamp_utc()}, indent=2), encoding="utf-8")
    print(f"[ProtoData] Installed protoc: {protoc_path}")
    return 0

def check_protoc(args: argparse.Namespace) -> int:
    target_platform = detect_platform(args.platform)
    install_root = resolve_path(args.install_root, DEFAULT_INSTALL_ROOT)
    try:
        protoc_path = find_protoc(install_root, args.version, target_platform)
    except UserError as error:
        print(f"[ProtoData] {error}")
        return 0 if args.allow_missing else 1
    print(f"[ProtoData] protoc: {protoc_path}")
    run_command([str(protoc_path), "--version"])
    return 0

def invoke_proto_generation(protoc_path: Path, include_root: Path, source_root: Path, output_root: Path) -> None:
    if not source_root.exists():
        print(f"[ProtoData] Skip missing proto source: {source_root}")
        return
    files = sorted(source_root.rglob("*.proto"))
    if not files:
        print(f"[ProtoData] Skip empty proto source: {source_root}")
        return
    output_root.mkdir(parents=True, exist_ok=True)
    run_command([str(protoc_path), f"--proto_path={include_root}", f"--csharp_out={output_root}", *map(str, files)])
    print(f"[ProtoData] Generated {len(files)} proto file(s) to: {output_root}")

def generate_csharp(args: argparse.Namespace) -> int:
    target_platform = detect_platform(args.platform)
    protoc_path = find_protoc(resolve_path(args.install_root, DEFAULT_INSTALL_ROOT), args.version, target_platform)
    include_root = resolve_path(args.proto_include_root, DEFAULT_PROTO_INCLUDE_ROOT)
    if args.proto_kind in ("All", "Common"):
        invoke_proto_generation(protoc_path, include_root, include_root / "Common", resolve_path(args.common_output_root, DEFAULT_COMMON_OUTPUT_ROOT))
    if args.proto_kind in ("All", "Protocols"):
        invoke_proto_generation(protoc_path, include_root, include_root / "Protocols", resolve_path(args.protocols_output_root, DEFAULT_PROTOCOLS_OUTPUT_ROOT))
    if args.proto_kind in ("All", "Tables"):
        invoke_proto_generation(protoc_path, include_root, include_root / "Tables", resolve_path(args.tables_output_root, DEFAULT_TABLES_OUTPUT_ROOT))
    return 0

def install_google_protobuf_runtime(args: argparse.Namespace) -> int:
    package_cache_root = resolve_path(args.package_cache_root, DEFAULT_PACKAGE_CACHE_ROOT)
    unity_plugins_root = resolve_path(args.unity_plugins_root, DEFAULT_UNITY_PLUGINS_ROOT)
    DEFAULT_NUGET_DOWNLOAD_ROOT.mkdir(parents=True, exist_ok=True)
    package_cache_root.mkdir(parents=True, exist_ok=True)
    unity_plugins_root.mkdir(parents=True, exist_ok=True)
    packages = [
        ("Google.Protobuf", args.google_protobuf_version, Path("lib/netstandard2.0/Google.Protobuf.dll"), "Google.Protobuf.dll"),
        ("System.Memory", args.system_memory_version, Path("lib/netstandard2.0/System.Memory.dll"), "System.Memory.dll"),
        ("System.Buffers", args.system_buffers_version, Path("lib/netstandard2.0/System.Buffers.dll"), "System.Buffers.dll"),
        ("System.Numerics.Vectors", args.system_numerics_vectors_version, Path("lib/netstandard2.0/System.Numerics.Vectors.dll"), "System.Numerics.Vectors.dll"),
        ("System.Runtime.CompilerServices.Unsafe", args.unsafe_version, Path("lib/netstandard2.0/System.Runtime.CompilerServices.Unsafe.dll"), "System.Runtime.CompilerServices.Unsafe.dll"),
    ]
    installed = []
    for package_id, version, relative_dll_path, target_file_name in packages:
        prefix = f"{package_id.lower()}.{version}"
        nupkg_path = DEFAULT_NUGET_DOWNLOAD_ROOT / f"{prefix}.nupkg"
        extract_root = package_cache_root / prefix
        if not nupkg_path.exists() or args.force:
            download_file(f"https://www.nuget.org/api/v2/package/{package_id}/{version}", nupkg_path)
        if extract_root.exists() and args.force:
            shutil.rmtree(extract_root)
        if not extract_root.exists():
            extract_root.mkdir(parents=True, exist_ok=True)
            with zipfile.ZipFile(nupkg_path, "r") as archive:
                archive.extractall(extract_root)
        source_dll = extract_root / relative_dll_path
        if not source_dll.exists():
            raise UserError(f"Managed DLL not found: {source_dll}")
        target_dll = unity_plugins_root / target_file_name
        shutil.copy2(source_dll, target_dll)
        installed.append({"packageId": package_id, "version": version, "targetDllPath": str(target_dll)})
    (unity_plugins_root / "google-protobuf-runtime-install.json").write_text(json.dumps({"tool": "google-protobuf-runtime", "installedAtUtc": timestamp_utc(), "packages": installed}, indent=2), encoding="utf-8")
    print(f"[ProtoData] Installed Google.Protobuf runtime DLLs to: {unity_plugins_root}")
    return 0

def pascal_case(value: str) -> str:
    return "".join(part[:1].upper() + part[1:] for part in re.split(r"[^A-Za-z0-9]+", value) if part)

def read_csv_table(path: Path) -> tuple[list[str], list[str], list[dict[str, str]]]:
    rows = list(csv.reader(path.read_text(encoding="utf-8-sig").splitlines()))
    if not rows:
        raise UserError(f"CSV is empty: {path}")
    first = [c.strip() for c in rows[0]]
    if first and first[0].lower() in PROTO_SCALAR_TYPES.union({"repeated string", "repeated int32", "repeated float", "repeated bool"}):
        types = first
        names = [c.strip() for c in rows[1]] if len(rows) > 1 else []
        data_rows = rows[3:] if len(rows) > 2 else []
    else:
        names = first
        types = [""] * len(names)
        data_rows = rows[1:]
    records = []
    for raw in data_rows:
        if not raw or not any(cell.strip() for cell in raw):
            continue
        record = {names[i]: raw[i].strip() if i < len(raw) else "" for i in range(len(names)) if names[i]}
        records.append(record)
    return names, types, records

def parse_proto_fields(proto_path: Path, row_message_name: str) -> dict[str, tuple[str, int, bool]]:
    text = re.sub(r"//.*", "", proto_path.read_text(encoding="utf-8"))
    match = re.search(r"message\s+" + re.escape(row_message_name) + r"\s*\{(?P<body>.*?)\n\}", text, re.S)
    if not match:
        raise UserError(f"Missing row message {row_message_name} in {proto_path}")
    fields = {}
    pattern = re.compile(r"(?:(repeated)\s+)?([A-Za-z_][A-Za-z0-9_.]*)\s+([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(\d+)\s*;")
    for repeated, field_type, name, number in pattern.findall(match.group("body")):
        fields[name] = (field_type, int(number), bool(repeated))
    return fields

def encode_varint(value: int) -> bytes:
    out = bytearray()
    value &= (1 << 64) - 1
    while True:
        byte = value & 0x7F
        value >>= 7
        if value:
            out.append(byte | 0x80)
        else:
            out.append(byte)
            return bytes(out)

def encode_key(field_number: int, wire_type: int) -> bytes:
    return encode_varint((field_number << 3) | wire_type)

def parse_bool(value: str) -> bool:
    return value.strip().lower() in {"1", "true", "yes", "y", "on"}

def encode_scalar(field_type: str, field_number: int, value: str) -> bytes:
    if value == "":
        return b""
    if field_type == "string":
        data = value.encode("utf-8")
        return encode_key(field_number, 2) + encode_varint(len(data)) + data
    if field_type in {"int32", "int64", "uint32", "uint64", "sint32", "sint64"}:
        number = int(value)
        if field_type.startswith("sint"):
            number = (number << 1) ^ (number >> (31 if field_type == "sint32" else 63))
        return encode_key(field_number, 0) + encode_varint(number)
    if field_type == "bool":
        return encode_key(field_number, 0) + encode_varint(1 if parse_bool(value) else 0)
    if field_type == "float":
        return encode_key(field_number, 5) + struct.pack("<f", float(value))
    if field_type == "double":
        return encode_key(field_number, 1) + struct.pack("<d", float(value))
    raise UserError(f"Unsupported proto field type: {field_type}")

def split_repeated(value: str) -> list[str]:
    return [item.strip() for item in re.split(r"[|;]", value) if item.strip()]

def encode_row(record: dict[str, str], fields: dict[str, tuple[str, int, bool]]) -> bytes:
    data = bytearray()
    for name, value in record.items():
        if name not in fields or value == "":
            continue
        field_type, field_number, repeated = fields[name]
        values = split_repeated(value) if repeated else [value]
        for item in values:
            data.extend(encode_scalar(field_type, field_number, item))
    return bytes(data)

def build_gamedata(args: argparse.Namespace) -> int:
    source_root = resolve_path(args.source_root, DEFAULT_SOURCE_ROOT)
    proto_root = resolve_path(args.proto_root, DEFAULT_PROTO_INCLUDE_ROOT / "Tables")
    output_root = resolve_path(args.output_root, DEFAULT_OUTPUT_ROOT)
    preview_root = resolve_path(args.preview_output_root, DEFAULT_PREVIEW_OUTPUT_ROOT)
    schema_root = resolve_path(args.schema_output_root, DEFAULT_SCHEMA_OUTPUT_ROOT)
    report_root = resolve_path(args.report_root, DEFAULT_REPORT_ROOT)
    output_root.mkdir(parents=True, exist_ok=True)
    preview_root.mkdir(parents=True, exist_ok=True)
    schema_root.mkdir(parents=True, exist_ok=True)
    report_root.mkdir(parents=True, exist_ok=True)
    table_filter = {x.strip() for x in args.table_names.split(",") if x.strip()}
    outputs, errors, warnings = [], [], []
    for csv_path in sorted(source_root.rglob("*.csv")):
        table_name = csv_path.stem
        if table_filter and table_name not in table_filter:
            continue
        proto_path = proto_root / f"{table_name}.proto"
        if not proto_path.exists():
            warnings.append(f"Missing proto for table {table_name}: {proto_path}")
            continue
        row_message_name = pascal_case(table_name) + "Row"
        try:
            _, _, records = read_csv_table(csv_path)
            fields = parse_proto_fields(proto_path, row_message_name)
            table_bytes = bytearray()
            for record in records:
                row_bytes = encode_row(record, fields)
                table_bytes.extend(encode_key(1, 2) + encode_varint(len(row_bytes)) + row_bytes)
            bytes_path = output_root / f"{table_name}.bytes"
            json_path = preview_root / f"{table_name}.json"
            schema_path = schema_root / f"{table_name}.proto"
            bytes_path.write_bytes(bytes(table_bytes))
            json_path.write_text(json.dumps({"table": table_name, "rows": records}, ensure_ascii=False, indent=2), encoding="utf-8")
            shutil.copy2(proto_path, schema_path)
            outputs.extend([str(bytes_path), str(json_path), str(schema_path)])
            print(f"[ProtoData] Built table: {table_name} ({len(records)} rows)")
        except Exception as error:
            errors.append(f"{table_name}: {error}")
    report = {"tool": "ProtoDataPipeline", "startedAtUtc": timestamp_utc(), "sourceRoot": str(source_root), "outputRoot": str(output_root), "success": not errors, "outputs": outputs, "warnings": warnings, "errors": errors}
    report_path = report_root / "game_data_build_report.json"
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[ProtoData] Wrote report: {report_path}")
    if errors:
        for error in errors:
            print(f"[ProtoData][ERROR] {error}", file=sys.stderr)
        return 2
    return 0

def copy_to_streaming_assets(args: argparse.Namespace) -> int:
    source_root = resolve_path(args.source_root, DEFAULT_OUTPUT_ROOT)
    target_root = resolve_path(args.target_root, DEFAULT_STREAMING_ASSETS_ROOT)
    ensure_exists(source_root, "Game data source root")
    if target_root.exists():
        shutil.rmtree(target_root)
    target_root.mkdir(parents=True, exist_ok=True)
    files = sorted(source_root.glob("*.bytes"))
    if not files:
        raise UserError(f"No .bytes files found under: {source_root}")
    for file in files:
        shutil.copy2(file, target_root / file.name)
    print(f"[ProtoData] Copied {len(files)} .bytes file(s) to: {target_root}")
    return 0

def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    p = sub.add_parser("install-protoc"); p.add_argument("--version", default="latest"); p.add_argument("--platform", default="auto"); p.add_argument("--install-root", default=""); p.add_argument("--force", action="store_true"); p.set_defaults(func=install_protoc)
    p = sub.add_parser("check-protoc"); p.add_argument("--version", default=""); p.add_argument("--platform", default="auto"); p.add_argument("--install-root", default=""); p.add_argument("--allow-missing", action="store_true"); p.set_defaults(func=check_protoc)
    p = sub.add_parser("generate-csharp"); p.add_argument("--proto-kind", default="All", choices=["All", "Common", "Protocols", "Tables"]); p.add_argument("--version", default=""); p.add_argument("--platform", default="auto"); p.add_argument("--install-root", default=""); p.add_argument("--proto-include-root", default=""); p.add_argument("--protocols-output-root", default=""); p.add_argument("--common-output-root", default=""); p.add_argument("--tables-output-root", default=""); p.set_defaults(func=generate_csharp)
    p = sub.add_parser("install-google-protobuf-runtime"); p.add_argument("--google-protobuf-version", default="3.35.0"); p.add_argument("--system-memory-version", default="4.6.3"); p.add_argument("--system-buffers-version", default="4.6.1"); p.add_argument("--system-numerics-vectors-version", default="4.6.1"); p.add_argument("--unsafe-version", default="6.1.2"); p.add_argument("--package-cache-root", default=""); p.add_argument("--unity-plugins-root", default=""); p.add_argument("--force", action="store_true"); p.set_defaults(func=install_google_protobuf_runtime)
    p = sub.add_parser("build-gamedata"); p.add_argument("--source-root", default=""); p.add_argument("--proto-root", default=""); p.add_argument("--table-names", default=""); p.add_argument("--output-root", default=""); p.add_argument("--preview-output-root", default=""); p.add_argument("--schema-output-root", default=""); p.add_argument("--report-root", default=""); p.set_defaults(func=build_gamedata)
    p = sub.add_parser("copy-to-streaming-assets"); p.add_argument("--source-root", default=""); p.add_argument("--target-root", default=""); p.set_defaults(func=copy_to_streaming_assets)
    return parser

def main() -> int:
    parser = build_parser()
    args = parser.parse_args()
    try:
        return int(args.func(args))
    except UserError as error:
        print(f"[ProtoData][ERROR] {error}", file=sys.stderr)
        return 1

if __name__ == "__main__":
    raise SystemExit(main())
