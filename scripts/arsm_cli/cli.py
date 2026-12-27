"""Command table and dispatcher of `arsm`; every command is a module with build_parser() and main(argv)."""

from __future__ import annotations

import argparse
import difflib
import importlib
import sys
from types import ModuleType
from typing import Sequence

from .terminal import accent, bold, head

PURPOSE = ("Appointment and Resource Scheduling Management", "Checks and tests of the repository")
COMMANDS: dict[str, tuple[str, str]] = {
    "validate": ("validate", "Fast gate on the changed files: size, shadows, types, lint, build"),
    "pre-push": ("prepush.cli", "The full gate a push has to pass, the same stages as CI"),
    "test": ("run-local-test-suite", "Playwright, HTTP and SQL suites against a running AppHost"),
    "install": ("arsm_cli.install", "Set up the arsm command and tab completion"),
    "help": ("", "This help, or the help of a command"),
}
GROUPS = {"Checks and tests": ("validate", "pre-push", "test"), "Setup": ("install", "help")}
EXIT_USAGE = 2


def module_of(name: str) -> ModuleType:
    return importlib.import_module(COMMANDS[name][0])


def parser_of(name: str) -> argparse.ArgumentParser:
    return module_of(name).build_parser()


def overview() -> str:
    width = max(map(len, COMMANDS)) + 2
    lines = [head("ARSM", PURPOSE), "", f"{bold('Usage:')} arsm <command> [options]", ""]
    for title, names in GROUPS.items():
        lines += [bold(f"{title}:"), *(f"  {accent(f'{name:<{width}}')}{COMMANDS[name][1]}" for name in names), ""]
    return "\n".join([*lines, "arsm <command> --help shows its options and examples."])


def unknown(name: str) -> int:
    near = difflib.get_close_matches(name, COMMANDS, n=1, cutoff=0.5)
    hint = f"Did you mean arsm {near[0]}? " if near else ""
    print(f"arsm: unknown command '{name}'. {hint}arsm help lists the commands.", file=sys.stderr)
    return EXIT_USAGE


def main(argv: Sequence[str]) -> int:
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(errors="replace")
    name, *rest = argv or ["help"]
    if name == "help" and rest and not rest[0].startswith("-"):
        name, rest = rest[0], ["--help"]
    if name in ("help", "-h", "--help"):
        print(overview())
        return 0
    if name not in COMMANDS:
        return unknown(name)
    # argparse takes the program name of the usage line from here.
    sys.argv[0] = f"arsm {name}"
    return module_of(name).main(rest)
