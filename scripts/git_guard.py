#!/usr/bin/env python3
"""GitHub SSH, LFS and optional submodule pre-push guard.

This script is intentionally read-only for Git history and remotes. It never
commits, pushes, tags, resets, or changes branches.
"""

from __future__ import annotations

import argparse
import os
import platform
import shutil
import subprocess
import sys
from pathlib import Path


DEFAULT_REMOTE_URL = "git@github.com:hormanlu/unity-ai-game-kit.git"


def default_ssh_key() -> Path:
    home = Path.home()
    if platform.system().lower().startswith("win"):
        return home / ".ssh" / "github"
    return home / ".ssh" / "github_mac"


def run(
    args: list[str],
    cwd: Path,
    *,
    env: dict[str, str] | None = None,
    check: bool = False,
) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        args,
        cwd=str(cwd),
        env=env,
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        check=check,
    )


def print_command(title: str, command: str) -> None:
    print(f"{title}:")
    print(f"  {command}")


def ensure_git_repo(repo_dir: Path) -> list[str]:
    errors: list[str] = []
    result = run(["git", "rev-parse", "--show-toplevel"], repo_dir)
    if result.returncode != 0:
        errors.append(f"不是 Git 仓库: {repo_dir}")
        return errors
    root = Path(result.stdout.strip()).resolve()
    if root != repo_dir.resolve():
        errors.append(f"请在仓库根目录运行，当前根目录是: {root}")
    return errors


def check_remote(repo_dir: Path, remote_name: str, expected_url: str) -> list[str]:
    errors: list[str] = []
    result = run(["git", "remote", "get-url", remote_name], repo_dir)
    if result.returncode != 0:
        errors.append(f"未配置远端 {remote_name}，建议: git remote add {remote_name} {expected_url}")
        return errors

    actual = result.stdout.strip()
    if actual != expected_url:
        errors.append(
            f"远端 {remote_name} 不是预期地址: {actual}\n"
            f"建议: git remote set-url {remote_name} {expected_url}"
        )
    return errors


def check_ssh_key(ssh_key: Path) -> list[str]:
    errors: list[str] = []
    if not ssh_key.exists():
        errors.append(f"SSH key 不存在: {ssh_key}")
        return errors
    if ssh_key.is_dir():
        errors.append(f"SSH key 路径是目录，不是文件: {ssh_key}")
    return errors


def check_github_ssh(repo_dir: Path, ssh_key: Path) -> list[str]:
    errors: list[str] = []
    result = run(
        [
            "ssh",
            "-T",
            "-o",
            "BatchMode=yes",
            "-o",
            "IdentitiesOnly=yes",
            "-i",
            str(ssh_key),
            "git@github.com",
        ],
        repo_dir,
    )

    combined = (result.stdout + result.stderr).strip()
    if result.returncode == 1 and "successfully authenticated" in combined:
        print("SSH_CHECK=passed")
        print(combined)
        return errors

    if result.returncode != 0:
        errors.append(
            "GitHub SSH 认证失败。\n"
            f"命令输出: {combined or '<empty>'}"
        )
    else:
        print("SSH_CHECK=passed")
        if combined:
            print(combined)
    return errors


def check_lfs(repo_dir: Path) -> list[str]:
    errors: list[str] = []
    if shutil.which("git-lfs") is None and run(["git", "lfs", "version"], repo_dir).returncode != 0:
        errors.append("未检测到 Git LFS，请先安装并运行: git lfs install")
        return errors

    result = run(["git", "lfs", "status"], repo_dir)
    if result.returncode != 0:
        errors.append(f"git lfs status 失败: {(result.stdout + result.stderr).strip()}")
    return errors


def parse_submodule_status(output: str) -> list[tuple[str, str]]:
    rows: list[tuple[str, str]] = []
    for raw_line in output.splitlines():
        line = raw_line.rstrip()
        if not line:
            continue
        marker = line[0]
        parts = line[1:].strip().split()
        path = parts[1] if len(parts) >= 2 else "<unknown>"
        rows.append((marker, path))
    return rows


def check_submodules(repo_dir: Path) -> list[str]:
    errors: list[str] = []
    gitmodules = repo_dir / ".gitmodules"
    if not gitmodules.exists():
        print("SUBMODULE_CHECK=skipped")
        print("未发现 .gitmodules，跳过子仓检查。")
        return errors

    status = run(["git", "submodule", "status", "--recursive"], repo_dir)
    if status.returncode != 0:
        errors.append(f"git submodule status 失败: {(status.stdout + status.stderr).strip()}")
        return errors

    for marker, path in parse_submodule_status(status.stdout):
        if marker == "-":
            errors.append(f"子仓未初始化: {path}，请运行 git submodule update --init --recursive")
        elif marker == "+":
            errors.append(f"子仓指针与主仓记录不一致: {path}")
        elif marker == "U":
            errors.append(f"子仓存在冲突: {path}")

    foreach = run(["git", "submodule", "foreach", "--recursive", "git status --short"], repo_dir)
    if foreach.returncode != 0:
        errors.append(f"子仓工作区检查失败: {(foreach.stdout + foreach.stderr).strip()}")
    else:
        dirty_lines = [
            line
            for line in foreach.stdout.splitlines()
            if line and not line.startswith("Entering '")
        ]
        if dirty_lines:
            errors.append(
                "子仓存在未提交改动，必须先在子仓提交并推送，再提交主仓指针:\n"
                + "\n".join(dirty_lines)
            )

    if not errors:
        print("SUBMODULE_CHECK=passed")
    return errors


def check_worktree(repo_dir: Path) -> None:
    result = run(["git", "status", "--short"], repo_dir)
    print("WORKTREE_STATUS:")
    print(result.stdout.rstrip() or "  clean")


def prepush(args: argparse.Namespace) -> int:
    repo_dir = Path(args.repo_dir).expanduser().resolve()
    ssh_key = Path(args.ssh_key).expanduser().resolve()
    remote_url = args.remote_url
    remote_name = args.remote

    errors: list[str] = []
    errors.extend(ensure_git_repo(repo_dir))
    if errors:
        return finish(errors, ssh_key, remote_name)

    print(f"REPO={repo_dir}")
    print(f"REMOTE={remote_name}")
    print(f"EXPECTED_REMOTE_URL={remote_url}")
    print(f"SSH_KEY={ssh_key}")

    errors.extend(check_remote(repo_dir, remote_name, remote_url))
    errors.extend(check_ssh_key(ssh_key))
    if not errors:
        errors.extend(check_github_ssh(repo_dir, ssh_key))
    if args.check_lfs:
        errors.extend(check_lfs(repo_dir))
    if args.check_submodules:
        errors.extend(check_submodules(repo_dir))

    check_worktree(repo_dir)
    return finish(errors, ssh_key, remote_name)


def finish(errors: list[str], ssh_key: Path, remote_name: str) -> int:
    if errors:
        print("GIT_GUARD_RESULT=failed")
        for error in errors:
            print(f"- {error}")
        return 1

    print("GIT_GUARD_RESULT=passed")
    print_command(
        "推荐 push 命令",
        f'GIT_SSH_COMMAND="ssh -i {ssh_key} -o IdentitiesOnly=yes" git push -u {remote_name} main',
    )
    print("脚本不会自动 push；执行前仍需用户明确确认。")
    return 0


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="GitHub SSH pre-push guard for Unity AI Game Kit.")
    subparsers = parser.add_subparsers(dest="command", required=True)

    prepush_parser = subparsers.add_parser("prepush", help="检查 GitHub SSH、远端、LFS 和可选子仓。")
    prepush_parser.add_argument("--repo-dir", default=os.getcwd(), help="仓库根目录，默认当前目录。")
    prepush_parser.add_argument("--remote", default="origin", help="远端名称，默认 origin。")
    prepush_parser.add_argument("--remote-url", default=DEFAULT_REMOTE_URL, help="预期 SSH 远端 URL。")
    prepush_parser.add_argument("--ssh-key", default=str(default_ssh_key()), help="GitHub SSH 私钥路径。")
    prepush_parser.add_argument("--check-lfs", action=argparse.BooleanOptionalAction, default=True)
    prepush_parser.add_argument("--check-submodules", action=argparse.BooleanOptionalAction, default=True)
    prepush_parser.set_defaults(func=prepush)
    return parser


def main() -> int:
    parser = build_parser()
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
