#!/usr/bin/env python3
"""Placeholder for future Unity AI Game Kit project upgrades.

The first kit version only supports create and verify. Upgrade should become
available after the lock format and package migration policy are validated by
at least one generated project.
"""

from __future__ import annotations

import argparse


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-dir", required=True)
    parser.add_argument("--to", required=True, dest="target_version")
    parser.parse_args()
    print("UPGRADE_RESULT=not_implemented")
    print("Upgrade is intentionally deferred in 0.1.0-dev.")
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
