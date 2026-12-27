"""`arsm install`: the command on PATH and its tab completion for the current user."""

from __future__ import annotations

import argparse
import codecs
import os
import re
import subprocess
import sys
from pathlib import Path
from typing import Sequence

from . import completion
from .terminal import HelpParser

ENTRY = Path(__file__).resolve().parents[1] / "arsm.py"
BEGIN, END = "# >>> arsm completion >>>", "# <<< arsm completion <<<"
BLOCK_PATTERN = re.compile(re.escape(BEGIN) + r".*?" + re.escape(END) + r"\r?\n?", re.S)
CLINK_PROFILE_PATTERN = re.compile(r'--profile\s+(?:"([^"]+)"|(\S+))')


def build_parser() -> argparse.ArgumentParser:
    return HelpParser(
        description="Set up the arsm command and its tab completion for your user: PowerShell and cmd.exe with Clink on "
        "Windows, bash on macOS and Linux. Run it again after moving the repository or changing a command.",
        examples=("",),
    )


def write(path: Path, text: str, label: str, encoding: str = "utf-8") -> None:
    """Write only when the text differs, and say which of the two happened."""
    data = text.encode(encoding)
    current = path.is_file() and path.read_bytes() == data
    if not current:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    print(f"[{'OK' if current else 'SET'}] {label}: {path}")


def local_app_data() -> Path:
    return Path(os.environ.get("LOCALAPPDATA") or Path.home() / "AppData" / "Local")


def powershell_profiles() -> list[Path]:
    """The profile of each installed PowerShell; character codes, because the console's code page mangles accents."""
    found = []
    for shell in ("powershell", "pwsh"):
        command = [shell, "-NoProfile", "-NonInteractive", "-Command", "[int[]][char[]]$PROFILE.CurrentUserCurrentHost -join ','"]
        try:
            answer = subprocess.run(command, capture_output=True, text=True, timeout=60, check=True).stdout.strip()
            found.append(Path("".join(chr(int(code)) for code in answer.split(","))))
        except (OSError, subprocess.SubprocessError, ValueError):
            continue
    return found


def add_to_profile(profile: Path, script: Path) -> None:
    """Put the marked block at the end of the profile, or refresh it; the old profile stays beside it as .bak."""
    old = profile.read_bytes() if profile.is_file() else b""
    encoding = "utf-8-sig" if old.startswith(codecs.BOM_UTF8) or not old else "utf-8"
    try:
        text = old.decode(encoding)
    except UnicodeDecodeError:
        print(f"[SKIP] {profile} is not UTF-8; add this line yourself: . '{script}'")
        return
    newline = "\r\n" if "\r\n" in text or not text else "\n"
    kept = BLOCK_PATTERN.sub("", text).rstrip()
    block = newline.join([BEGIN, ". (Join-Path $env:LOCALAPPDATA 'arsm/completion.ps1')", END, ""])
    new = (kept + newline * 2 if kept else "") + block
    if old and new != text:
        profile.with_name(profile.name + ".bak").write_bytes(old)
    write(profile, new, "PowerShell profile", encoding)


def clink_folder() -> Path | None:
    """The folder Clink loads scripts from, or None when it does not start with cmd.exe."""
    import winreg

    commands = []
    for hive in (winreg.HKEY_CURRENT_USER, winreg.HKEY_LOCAL_MACHINE):
        try:
            with winreg.OpenKey(hive, r"Software\Microsoft\Command Processor") as key:
                commands.append(str(winreg.QueryValueEx(key, "AutoRun")[0]))
        except OSError:
            continue
    autorun = " & ".join(commands)
    if "clink" not in autorun.lower():
        return None
    match = CLINK_PROFILE_PATTERN.search(autorun)
    return Path(os.path.expandvars(match[1] or match[2])).expanduser() if match else local_app_data() / "clink"


def install_windows() -> None:
    launcher = local_app_data() / "Microsoft" / "WindowsApps" / "arsm.cmd"
    write(launcher, f'@echo off\r\n"{sys.executable}" "{ENTRY}" %*\r\n', "command")
    script = local_app_data() / "arsm" / "completion.ps1"
    write(script, completion.powershell_script(), "PowerShell completion", "utf-8-sig")
    for profile in powershell_profiles():
        add_to_profile(profile, script)
    folder = clink_folder()
    if folder:
        write(folder / "arsm.lua", completion.clink_script(), "cmd.exe (Clink) completion")
    else:
        print("[SKIP] cmd.exe completes only with Clink (https://chrisant996.github.io/clink/), which is not set up.")


def install_posix() -> None:
    launcher = Path.home() / ".local" / "bin" / "arsm"
    write(launcher, f'#!/bin/sh\nexec "{sys.executable}" "{ENTRY}" "$@"\n', "command")
    launcher.chmod(0o755)
    write(Path.home() / ".local" / "share" / "bash-completion" / "completions" / "arsm", completion.bash_script(),
          "bash completion")
    if str(launcher.parent) not in os.environ.get("PATH", "").split(os.pathsep):
        print(f"[TODO] Add {launcher.parent} to your PATH.")


def main(argv: Sequence[str]) -> int:
    build_parser().parse_args(argv)
    if sys.platform == "win32":
        install_windows()
    else:
        install_posix()
    print("Done. Open a new terminal, type `arsm ` and press Tab.")
    return 0
