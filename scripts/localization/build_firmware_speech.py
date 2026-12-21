#!/usr/bin/env python3
"""Regenerate only the two presentation tables inside FirmwareSpeechWording.cs."""
import argparse
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "localization/speech/firmware-wording.zh-CN.v1.json"
OUTPUT = ROOT / "ExtLibs/ArduPilot/Mavlink/FirmwareSpeechWording.cs"
FIXED = "        private static readonly Dictionary<string, string> Fixed = new Dictionary<string, string>(StringComparer.Ordinal)"
VARIABLE = "        private static readonly Phrase[] Variable ="
FIELD = re.compile(r"\{([0-9])\}")


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate JSON key: {key}")
        result[key] = value
    return result


def fields(text, location):
    if not isinstance(text, str) or not text.strip() or not text.isprintable():
        raise ValueError(f"{location}: expected printable, nonempty text")
    if re.search(r"[{}]", FIELD.sub("", text)):
        raise ValueError(f"{location}: invalid placeholder")
    return FIELD.findall(text)


def load_catalog(path):
    data = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_object)
    if not isinstance(data, dict) or set(data) != {"schemaVersion", "locale", "importedFrom", "fixed", "templates"}:
        raise ValueError("Unexpected firmware speech catalog structure")
    if type(data["schemaVersion"]) is not int or data["schemaVersion"] != 1 or data["locale"] != "zh-CN":
        raise ValueError("Expected zh-CN firmware speech schema 1")
    if not isinstance(data["importedFrom"], str) or not re.fullmatch("[0-9a-f]{40}", data["importedFrom"]):
        raise ValueError("Expected a full import commit ID")
    seen = set()
    for section in ("fixed", "templates"):
        rows = data[section]
        if not isinstance(rows, list) or not rows:
            raise ValueError(f"{section}: expected a nonempty list")
        for index, row in enumerate(rows):
            location = f"{section}[{index}]"
            if not isinstance(row, dict) or set(row) != {"caption", "spoken"}:
                raise ValueError(f"{location}: expected caption and spoken")
            source = fields(row["caption"], location)
            target = fields(row["spoken"], location)
            if bool(source) != (section == "templates") or source != [str(i) for i in range(len(source))]:
                raise ValueError(f"{location}: expected consecutive template fields or a fixed caption")
            if source != target:
                raise ValueError(f"{location}: spoken fields must match caption fields in order")
            if row["caption"] in seen:
                raise ValueError(f"{location}: duplicate caption")
            seen.add(row["caption"])
    return data


def render(data, original):
    # Retain the existing file, compiler inputs, line endings and handwritten matcher.
    newline = "\r\n" if "\r\n" in original else "\n"
    lines = original.split(newline)
    for section, declaration, prefix, suffix in (
        ("fixed", FIXED, "            { ", " },"),
        ("templates", VARIABLE, "            new Phrase(", "),"),
    ):
        if lines.count(declaration) != 1:
            raise ValueError(f"{section}: missing or ambiguous declaration")
        start = lines.index(declaration) + 1
        if lines[start:start + 1] != ["        {"]:
            raise ValueError(f"{section}: expected initializer")
        end = lines.index("        };", start + 1)
        # Refuse to overwrite handwritten code if an initializer boundary has moved.
        literal = r'"(?:[^"\\]|\\.)*"'
        row_pattern = re.compile(re.escape(prefix) + literal + ", " + literal + re.escape(suffix))
        if any(not row_pattern.fullmatch(line) for line in lines[start + 1:end]):
            raise ValueError(f"{section}: unexpected initializer content")
        lines[start + 1:end] = [
            prefix + json.dumps(row["caption"], ensure_ascii=False) + ", " +
            json.dumps(row["spoken"], ensure_ascii=False) + suffix
            for row in data[section]
        ]
    return newline.join(lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="check without writing")
    args = parser.parse_args()
    try:
        data = load_catalog(CATALOG)
        original = OUTPUT.read_bytes()
        generated = render(data, original.decode("utf-8")).encode("utf-8")
        if generated != original:
            if args.check:
                raise SystemExit("FirmwareSpeechWording.cs differs from the catalog. Run scripts/localization/build_firmware_speech.py")
            OUTPUT.write_bytes(generated)
    except (ValueError, OSError) as exc:
        raise SystemExit(str(exc)) from exc
    print(f"Firmware speech: {len(data['fixed'])} fixed captions, {len(data['templates'])} ordered templates")


if __name__ == "__main__":
    main()
