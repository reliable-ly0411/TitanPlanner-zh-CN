"""Keep the reviewed speech catalog and the legacy C# compilation unit in sync."""
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / "scripts/localization/build_firmware_speech.py"
spec = importlib.util.spec_from_file_location("build_firmware_speech", SCRIPT)
speech = importlib.util.module_from_spec(spec)
spec.loader.exec_module(speech)


class FirmwareSpeechWordingTests(unittest.TestCase):
    def test_checked_in_tables_are_current(self):
        subprocess.run([sys.executable, str(SCRIPT), "--check"], cwd=ROOT, check=True)

    def test_reviewed_import_and_order(self):
        data = speech.load_catalog(speech.CATALOG)
        self.assertEqual((263, 210), (len(data["fixed"]), len(data["templates"])))
        # Freeze content and array order independently of formatting and JSON object key order.
        canonical = json.dumps(data, sort_keys=True, ensure_ascii=False, separators=(",", ":"))
        self.assertEqual("8b6eba74e4281612781eab51ae3f02e29036a129377df09ec3d43b3af9621b10",
                         hashlib.sha256(canonical.encode("utf-8")).hexdigest())

    def test_regeneration_preserves_handwritten_code_and_line_endings(self):
        source = speech.OUTPUT.read_text(encoding="utf-8")
        data = speech.load_catalog(speech.CATALOG)
        for newline in ("\n", "\r\n"):
            expected = source.replace("\n", newline)
            stale = expected.replace(data["fixed"][0]["spoken"], "old wording", 1)
            self.assertNotEqual(stale, expected)
            rendered = speech.render(data, stale)
            self.assertEqual(expected, rendered)
            self.assertEqual(rendered, speech.render(data, rendered))
        data["templates"].reverse()
        self.assertNotEqual(source, speech.render(data, source))

    def test_refuse_ambiguous_or_modified_boundaries(self):
        source = speech.OUTPUT.read_text(encoding="utf-8")
        data = speech.load_catalog(speech.CATALOG)
        for changed in (source.replace(speech.FIXED, ""), source + speech.VARIABLE + "\n",
                        source.replace("        };", "        // handwritten code\n        };", 1)):
            with self.assertRaises(ValueError):
                speech.render(data, changed)

    def test_reject_invalid_catalogs(self):
        data = speech.load_catalog(speech.CATALOG)
        row = data["fixed"][0]
        other = {"caption": "test {0} / {1}", "spoken": "{0} {1}"}
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "wording.json"
            path.write_text('{"locale":"zh-CN","locale":"zh-CN"}', encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Duplicate JSON key"):
                speech.load_catalog(path)
            for changes in ({"schemaVersion": True}, {"schemaVersion": 2}, {"locale": "zh-Hans"},
                            {"unexpected": 1}, {"fixed": [row, row]}, {"fixed": [other]},
                            {"fixed": [dict(row, spoken="")]}, {"templates": []}, {"templates": [row]},
                            {"templates": [other, other]}, {"templates": [dict(other, caption="{1} {0}")]},
                            {"templates": [dict(other, spoken="{0} {0}")]},
                            {"templates": [dict(other, spoken="{1} {0}")]},
                            {"templates": [dict(other, spoken="{0} {1:00}")]}):
                with self.subTest(changes=changes), self.assertRaises(ValueError):
                    path.write_text(json.dumps(dict(data, **changes)), encoding="utf-8")
                    speech.load_catalog(path)


if __name__ == "__main__":
    unittest.main()
