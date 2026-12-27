"""scripts/arsm_cli: the command table, help that never runs a command, completion that follows the parsers, install."""

from __future__ import annotations

import unittest
from unittest import mock

from scriptsupport import TempDirCase, captured, load_script

from arsm_cli import cli, completion, install
from prepush.constants import STAGE_NAMES

runner = load_script("run-local-test-suite.py", "runner_under_test")


class CommandTests(unittest.TestCase):
    def test_every_command_is_in_one_group_and_in_the_overview(self) -> None:
        self.assertEqual([name for names in cli.GROUPS.values() for name in names], list(cli.COMMANDS))
        with captured() as (out, _):
            self.assertEqual(cli.main([]), 0)
        for name, (_, summary) in cli.COMMANDS.items():
            self.assertRegex(out.getvalue(), rf"  {name} +{summary}")

    def test_help_never_runs_a_command(self) -> None:
        for name in ("validate", "pre-push", "test", "install"):
            for argv in ([name, "--help"], ["help", name]):
                with self.subTest(argv=argv), mock.patch("sys.argv", ["arsm.py"]), captured() as (out, _):
                    with self.assertRaises(SystemExit) as raised:
                        cli.main(argv)
                    self.assertEqual(raised.exception.code, 0)
                    self.assertIn(f"Usage: arsm {name}", out.getvalue())
                    self.assertIn("Examples:", out.getvalue())

    def test_unknown_command_names_the_closest_one(self) -> None:
        with captured() as (_, err):
            self.assertEqual(cli.main(["valdate"]), 2)
        self.assertIn("Did you mean arsm validate?", err.getvalue())


class CompletionTests(unittest.TestCase):
    def test_words_follow_the_parsers(self) -> None:
        words = completion.all_words()
        self.assertEqual(words["pre-push"].flags["--only"][1], list(STAGE_NAMES))
        self.assertEqual(words["test"].arguments, ["all", *runner.TARGET_ORDER])
        self.assertIn("--skip-build", words["validate"].flags)

    def test_every_script_holds_every_word(self) -> None:
        for script in (completion.powershell_script(), completion.clink_script(), completion.bash_script()):
            for name, entry in completion.all_words().items():
                values = [value for _, choices in entry.flags.values() for value in choices]
                for word in (name, *entry.flags, *entry.arguments, *values):
                    self.assertIn(word, script)


class InstallTests(TempDirCase):
    def test_profile_keeps_its_content_and_gets_one_block(self) -> None:
        profile, script = self.write("profile.ps1", "Set-Alias g git\n"), self.tmp / "completion.ps1"
        with captured():
            install.add_to_profile(profile, script)
            first = profile.read_bytes()
            install.add_to_profile(profile, script)
        self.assertEqual(profile.read_bytes(), first)
        self.assertTrue(first.startswith(b"Set-Alias g git\n\n" + install.BEGIN.encode()))
        self.assertEqual((self.tmp / "profile.ps1.bak").read_text(encoding="utf-8"), "Set-Alias g git\n")


if __name__ == "__main__":
    unittest.main()
