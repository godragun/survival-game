#!/usr/bin/env python3
"""Batch-compile Last Signal Unity project and report Console errors."""
from __future__ import annotations

import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent
PROJECT = ROOT / "My project"
UNITY = Path(r"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe")
LOG = ROOT / "unity_compile_log.txt"


def main() -> int:
    if not UNITY.exists():
        print(f"ERROR: Unity not found at {UNITY}")
        return 2
    if not PROJECT.exists():
        print(f"ERROR: Project not found at {PROJECT}")
        return 2

    # Ensure Editor method exists for scene rebuild when requested
    rebuild = "--rebuild" in sys.argv
    method = (
        "Gamora.LastSignal.EditorTools.LastSignalFullSceneBuilder.BuildAndSaveFullScene"
        if rebuild
        else ""
    )

    cmd = [
        str(UNITY),
        "-batchmode",
        "-nographics",
        "-quit",
        "-projectPath",
        str(PROJECT),
        "-logFile",
        str(LOG),
    ]
    if method:
        cmd.extend(["-executeMethod", method])

    print("Running:", " ".join(cmd))
    proc = subprocess.run(cmd, check=False)
    text = LOG.read_text(encoding="utf-8", errors="replace") if LOG.exists() else ""

    error_patterns = [
        re.compile(r"error CS\d+", re.I),
        re.compile(r"^.*error CS.*$", re.M),
        re.compile(r"Scripts have compiler errors", re.I),
        re.compile(r"Failed to compile", re.I),
    ]
    hits: list[str] = []
    for line in text.splitlines():
        if any(p.search(line) for p in error_patterns):
            hits.append(line.strip())

    # Deduplicate while preserving order
    seen = set()
    unique = []
    for h in hits:
        if h not in seen:
            seen.add(h)
            unique.append(h)

    if unique:
        print(f"\nCOMPILE ERRORS ({len(unique)}):")
        for h in unique[:40]:
            print(" ", h)
        print(f"\nFull log: {LOG}")
        return 1

    print("COMPILE OK — zero CS errors found.")
    print(f"Unity exit code: {proc.returncode}")
    print(f"Log: {LOG}")
    if rebuild:
        print("Scene rebuild method executed.")
    return 0 if proc.returncode == 0 else proc.returncode


if __name__ == "__main__":
    raise SystemExit(main())
