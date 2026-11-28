"""ARSM_PROD_TEST_USERS: the JSON shape check, value-free reasons and the password list for masking."""

from __future__ import annotations

import json
import unittest
from unittest import mock

from scriptsupport import TempDirCase
from azure_deploy import seed_users as s
from azure_deploy import validators as v
from azure_fixtures import make_config


def entry(**changes: object) -> dict:
    user = {
        "Email": "teszt@example.test", "Password": "Str0ng-Passw0rd!", "FirstName": "Teszt", "LastName": "Elek",
        "PhoneNumber": "+36 20 123 4567", "Specialization": "Alpha", "Expertise": ["Alpha", "Beta"], "Admin": True,
    }
    user.update(changes)
    return user


class TestUsersCheckTests(unittest.TestCase):
    def setUp(self) -> None:
        patcher = mock.patch.object(v, "read_enum_names", return_value=["Alpha", "Beta", "Gamma"])
        patcher.start()
        self.addCleanup(patcher.stop)

    def check(self, *users: dict) -> str | None:
        return s.check_test_users(json.dumps(list(users)))

    def test_valid_entries_and_an_empty_list_pass(self) -> None:
        self.assertIsNone(self.check(entry(), entry(Email="b@example.test", Admin=False)))
        self.assertIsNone(self.check(entry(MiddleName="Kis")))
        self.assertIsNone(s.check_test_users("[]"))

    def test_the_value_must_be_a_json_list_of_objects(self) -> None:
        for value in ("not json", "{}", "[1, 2]", '"text"'):
            with self.subTest(value=value):
                self.assertEqual(s.check_test_users(value), s.SHAPE_REASON)

    def test_missing_fields_are_named_with_the_entry_index(self) -> None:
        reason = self.check(entry(), entry(Password="", Expertise=[]))
        self.assertEqual(reason, "entry 1: missing Password, Expertise")

    def test_field_rules(self) -> None:
        cases = {
            "entry 0: Email must be an address": entry(Email="nope"),
            "entry 0: Admin must be true or false": entry(Admin="yes"),
            "entry 0: Expertise must be a list of names": entry(Expertise="Alpha,Beta"),
            "entry 0: must be text: PhoneNumber": entry(PhoneNumber=36201234567),
            "entry 0: Specialization must be one of: Alpha, Beta, Gamma": entry(Specialization="alpha"),
            "entry 0: Expertise names must be unique": entry(Expertise=["Alpha", "Alpha"]),
        }
        for expected, user in cases.items():
            with self.subTest(expected=expected):
                self.assertEqual(self.check(user), expected)

    def test_reasons_never_contain_a_value(self) -> None:
        reason = self.check(entry(Email="secret-mail", Password="Hunter2-Secret!")) or ""
        self.assertNotIn("secret-mail", reason)
        self.assertNotIn("Hunter2-Secret!", reason)

    def test_passwords_are_listed_for_masking(self) -> None:
        value = json.dumps([entry(Password="First-Pass1!"), entry(Password="Second-Pass2!"), {"Email": "x"}])
        self.assertEqual(s.test_user_passwords(value), ["First-Pass1!", "Second-Pass2!"])
        self.assertEqual(s.test_user_passwords("broken"), [])


class LoadConfigMaskingTests(TempDirCase):
    def test_the_list_and_each_password_are_masked_and_the_key_is_optional(self) -> None:
        users = json.dumps([entry(Specialization="All", Expertise=["Engine"], Password="Seeded-Pass1!")])
        config = make_config(self.tmp, ARSM_PROD_TEST_USERS=users)
        self.assertEqual(config.values["ARSM_PROD_TEST_USERS"], users)
        self.assertNotIn("Seeded-Pass1!", config.masker.mask("leak Seeded-Pass1! end"))
        self.assertNotIn("ARSM_PROD_TEST_USERS", make_config(self.tmp).values)


if __name__ == "__main__":
    unittest.main()
