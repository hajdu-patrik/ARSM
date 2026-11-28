"""Checks and secret extraction for ARSM_PROD_TEST_USERS, the JSON list behind the API's Seed:TestUsers."""

from __future__ import annotations

import json

from .validators import EMAIL, check_expertise, check_specialization

REQUIRED_FIELDS = ("Email", "Password", "FirstName", "LastName", "Specialization", "Expertise")
OPTIONAL_TEXT_FIELDS = ("MiddleName", "PhoneNumber")
SHAPE_REASON = "must be a JSON list of objects with " + ", ".join(REQUIRED_FIELDS)


def parse_test_users(value: str) -> list[dict] | None:
    """The entries as dicts, or None when the value is not a JSON list of objects."""
    try:
        users = json.loads(value)
    except ValueError:
        return None
    if not isinstance(users, list) or not all(isinstance(user, dict) for user in users):
        return None
    return users


def check_test_users(value: str) -> str | None:
    """Reason naming the entry index and field (never a value), or None when every entry is valid."""
    users = parse_test_users(value)
    if users is None:
        return SHAPE_REASON
    for index, user in enumerate(users):
        reason = _entry_reason(user)
        if reason:
            return f"entry {index}: {reason}"
    return None


def test_user_passwords(value: str) -> list[str]:
    """Every entry password, so the masker can hide them on their own as well."""
    users = parse_test_users(value) or []
    return [user["Password"] for user in users if isinstance(user.get("Password"), str)]


def _entry_reason(user: dict) -> str | None:
    missing = [name for name in REQUIRED_FIELDS if not user.get(name)]
    if missing:
        return "missing " + ", ".join(missing)
    text_fields = (*REQUIRED_FIELDS[:-1], *(name for name in OPTIONAL_TEXT_FIELDS if name in user))
    not_text = [name for name in text_fields if not isinstance(user[name], str)]
    if not_text:
        return "must be text: " + ", ".join(not_text)
    if not EMAIL.match(user["Email"]):
        return "Email must be an address"
    if not isinstance(user.get("Admin", False), bool):
        return "Admin must be true or false"
    expertise = user["Expertise"]
    if not isinstance(expertise, list) or not all(isinstance(item, str) and "," not in item for item in expertise):
        return "Expertise must be a list of names"
    reason = check_specialization(user["Specialization"])
    if reason:
        return "Specialization " + reason
    reason = check_expertise(",".join(expertise))
    return "Expertise " + reason if reason else None
