#!/usr/bin/env python3
"""Unity AI Game Kit 项目侧 TestRun 辅助入口。"""

from __future__ import annotations

import argparse
import json
from pathlib import Path


PROJECT_ROOT = Path(__file__).resolve().parents[1]
DEFAULT_REQUEST = PROJECT_ROOT / "Docs" / "Data" / "TestRun" / "Framework" / "testrun-package-smoke.json"


def validate_request(path: Path) -> list[str]:
    errors: list[str] = []
    if not path.exists():
        return [f"request 不存在: {path}"]

    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except json.JSONDecodeError as error:
        return [f"request JSON 无效: {error}"]

    if data.get("schema") != "ai.testrun.request":
        errors.append("schema 必须是 ai.testrun.request")
    if not data.get("requestId"):
        errors.append("requestId 不能为空")
    if not isinstance(data.get("steps"), list) or not data["steps"]:
        errors.append("steps 必须是非空数组")

    for index, step in enumerate(data.get("steps", [])):
        prefix = f"steps[{index}]"
        if not step.get("stepId"):
            errors.append(f"{prefix}.stepId 不能为空")
        if not step.get("command"):
            errors.append(f"{prefix}.command 不能为空")
        if "timeoutMs" in step and int(step["timeoutMs"]) <= 0:
            errors.append(f"{prefix}.timeoutMs 必须大于 0")

    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    subparsers = parser.add_subparsers(dest="command")

    validate_parser = subparsers.add_parser("validate-request", help="校验 TestRun JSON request。")
    validate_parser.add_argument("--request", default=str(DEFAULT_REQUEST))

    args = parser.parse_args()
    if args.command in (None, "validate-request"):
        request_path = Path(getattr(args, "request", DEFAULT_REQUEST)).expanduser().resolve()
        errors = validate_request(request_path)
        if errors:
            print("TESTRUN_REQUEST_VALIDATE=failed")
            for error in errors:
                print(f"ERROR={error}")
            return 1
        print("TESTRUN_REQUEST_VALIDATE=passed")
        print(f"REQUEST={request_path}")
        print("提示：完整 Unity Editor TestRun 执行需要在项目打开并接入 editor runner 后启用。")
        return 0

    parser.print_help()
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
