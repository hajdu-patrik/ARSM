#!/usr/bin/env python3
"""The `arsm` command: one entry to the repository's checks and tests; see scripts/CLAUDE.md."""

from __future__ import annotations

import sys

from arsm_cli.cli import main

if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
