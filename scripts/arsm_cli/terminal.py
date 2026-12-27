"""The look of the scripts in a terminal: the WebUI accent colour, the ARSM logo and the help pages."""

from __future__ import annotations

import argparse
import os
import re
import shutil
import sys
from typing import Sequence, TextIO

# --color-arsm-accent-dark in app/AutoService.WebUI/src/styles/tokens.css
ACCENT_RGB = (154, 134, 232)
# AppLogoFrame drawn in half blocks.
LOGO = (
    "         ▄▄█████▄▄        ",
    "      ▄█▀        ▀ █▄     ",
    "     █          ▄▄  ██    ",
    "    ▀  ▄▄▄▄▄▄▄ ▀▀    ██   ",
    " ▄▄▄▄██▀      ▀▀▄▄    ▀▀  ",
    "█▀   ▄▀▀▀▄▄  ▀▀▀▀▀▀▀▀▀▀▄▄ ",
    "▀  ▀▀▀██▄▄▄▄▄▄▄▄▄▄█▀▀▀▄  █",
    "   ▄▄▄██▀▀▀▀▀▀▀▀▀▀█▄▄▄█   ",
    "    ▀▀▀  ▀█▄▄▄▄█▀   ▀     ",
    "          ▀▀██▀▀          ",
)
HEADINGS = {"usage:": "Usage:", "positional arguments:": "Arguments:", "options:": "Options:"}


def _console_takes_ansi(stream: TextIO) -> bool:
    """A Windows console has to be switched to ANSI sequences first."""
    if sys.platform != "win32":
        return True
    import ctypes
    import msvcrt

    kernel, mode = ctypes.windll.kernel32, ctypes.c_ulong()
    handle = msvcrt.get_osfhandle(stream.fileno())
    return bool(kernel.GetConsoleMode(handle, ctypes.byref(mode)) and kernel.SetConsoleMode(handle, mode.value | 4))


def is_terminal() -> bool:
    return bool(os.environ.get("FORCE_COLOR")) or sys.stdout.isatty()


def has_color() -> bool:
    if os.environ.get("NO_COLOR") or not is_terminal():
        return False
    return bool(os.environ.get("FORCE_COLOR")) or _console_takes_ansi(sys.stdout)


def accent(text: str) -> str:
    return "\033[38;2;{};{};{}m{}\033[0m".format(*ACCENT_RGB, text) if has_color() else text


def bold(text: str) -> str:
    return f"\033[1m{text}\033[0m" if has_color() else text


def head(name: str, purpose: Sequence[str]) -> str:
    """The name and the purpose, beside the logo when a terminal has room for it."""
    lines = [bold(name), *purpose]
    encoding = (getattr(sys.stdout, "encoding", None) or "ascii").lower().replace("-", "")
    room = shutil.get_terminal_size().columns - len(LOGO[0]) - 6
    if not is_terminal() or encoding != "utf8" or max(map(len, (name, *purpose))) > room:
        return "\n".join(lines)
    first = (len(LOGO) - len(lines)) // 2
    beside = [""] * first + lines + [""] * (len(LOGO) - first - len(lines))
    return "\n".join(f"   {accent(row)}   {text}".rstrip() for row, text in zip(LOGO, beside))


class HelpParser(argparse.ArgumentParser):
    """Argument parser whose help matches `arsm help` and ends with examples."""

    def __init__(self, *args: object, examples: Sequence[str] = (), **options: object) -> None:
        super().__init__(*args, **options)
        self.examples = examples
        # Python 3.14 brings colours of its own.
        self.color = False

    def format_help(self) -> str:
        text = super().format_help()
        for old, new in HEADINGS.items():
            text = re.sub(rf"^{old}", bold(new), text, count=1, flags=re.M)
        text = re.sub(r"^  (-\S.*?|[A-Z]+)(?=  |$)", lambda match: f"  {accent(match[1])}", text, flags=re.M)
        if self.examples:
            text += "\n".join(["", bold("Examples:"), *(f"  {self.prog} {example}".rstrip() for example in self.examples), ""])
        return text
