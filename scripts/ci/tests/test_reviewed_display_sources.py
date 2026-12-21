"""Regression tests for the read-only display identity check. No product files are written."""
import copy
import importlib.util
import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[3]
SPEC = importlib.util.spec_from_file_location(
    "display_sources", ROOT / "scripts/localization/check_reviewed_display_sources.py")
sources = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(sources)


class ReviewedDisplaySourcesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = sources.load_catalog(sources.CATALOG)
        cls.files = [(sources.SOURCES / path).read_text(encoding="utf-8-sig")
                     for path in (sources.CONTEXT, sources.MODERN, sources.EARLIER)]
        cls.actual = sources.read_sources(*cls.files)

    def test_checked_in_tables_match(self):
        sources.check(self.catalog, self.actual)
        versions = self.actual["directVersions"]
        self.assertEqual(list(range(1, 34)), [r["id"] for r in versions])
        self.assertEqual("d9c5097c", versions[0]["ascii"])
        self.assertEqual("d6f1dd5a93", versions[1]["bytes3to7"])
        self.assertEqual("3d127752cdba3bf1", versions[32]["bytes0to7"])

    def test_version_and_fingerprint_form_one_identity(self):
        pins = self.actual["px4PinnedBuilds"]
        # The same source tag and fingerprint really do occur in both builds.
        rows = [r for r in pins if r["sourceTag"] == "0x011001"]
        self.assertEqual({"0x011001ff", "0x011001c0"}, {r["version"] for r in rows})
        self.assertEqual({"0x94cb201279000000"}, {r["fingerprintLE"] for r in rows})

    def assert_source_rejected(self, file_index, before, after, error):
        inputs = self.files.copy()
        self.assertIn(before, inputs[file_index])
        inputs[file_index] = inputs[file_index].replace(before, after, 1)
        with self.assertRaisesRegex(ValueError, error):
            sources.check(self.catalog, sources.read_sources(*inputs))

    def test_changed_identity_fields_are_rejected(self):
        for before, after in [
            ('ascii == "d9c5097c"', 'ascii == "d9c5097d"'),
            ("0xd6, 0xf1, 0xdd", "0xd6, 0xf1, 0xda"),
            ("0x3d, 0x12, 0x77", "0x3d, 0x13, 0x77"),
            ("Tracker471 = 11;", "Tracker471 = 10;"),
            ("0x011001c0u", "0x011001ffu"),
            ("0x401d35677f63276bUL", "0x6b27637f67351d40UL"),
            ("Px4StorageFormat.Sdlog2,", "Px4StorageFormat.Log,"),
            ("Px4SourceSensorProfile.FirstSelfTest,", "Px4SourceSensorProfile.Modern,"),
        ]:
            with self.subTest(before=before):
                self.assert_source_rejected(0, before, after, "directVersions|px4PinnedBuilds")

    def test_pinned_array_order_defines_the_ids(self):
        rows = [s for s in self.files[0].splitlines() if "UL, Px4SourceSensorProfile." in s]
        self.assert_source_rejected(0, "\n".join(rows[:2]), "\n".join(rows[1::-1]),
                                    "px4PinnedBuilds")

    def test_catalog_pairs_cannot_be_dropped_repeated_or_reassigned(self):
        row = "[(0x019d69cc, 0xcd537f73)] = CatalogReview.V117,"
        self.assert_source_rejected(1, row, "", "missing in C#")
        self.assert_source_rejected(1, row, row + "\n" + row, "duplicate key")
        self.assert_source_rejected(1, row, row.replace("V117", "V118"), "catalogReviews")
        self.assert_source_rejected(1, row, row.replace("cd537f73", "cd537f74"), "catalogReviews")
        self.assert_source_rejected(1, row, row + "\n[other] = unknown,", "unrecognized row")

    def test_earlier_severity_and_profile_bits_are_checked(self):
        for before, after in [
            ("1u << 22,", "1u << 21,"),
            ("(0x0100c87f, 0)", "(0x0100c87f, 1)"),
            ("0x0FFFFFFF,", "0x0FFFFFFE,"),
            ("[(0x01c2a00a, 2)] = 1u << 6,", "[(0x01c2a00a, 2)] = 1u << 5,"),
        ]:
            with self.subTest(before=before):
                self.assert_source_rejected(2, before, after, "earlier")
        row = next(r for r in self.actual["earlierEventProfiles"] if r["eventId"] == "0x01c2a00a")
        self.assertEqual("0x00000040", row["mask"])

    def test_missing_or_duplicate_manifest_rows_are_rejected_in_every_table(self):
        for name in sources.KEYS:
            with self.subTest(section=name):
                copy_of_catalog = copy.deepcopy(self.catalog)
                rows = copy_of_catalog[name]
                row = rows.pop()
                with self.assertRaisesRegex(ValueError, "missing in manifest"):
                    sources.check(copy_of_catalog, self.actual)
                rows.extend([row, row])
                with self.assertRaisesRegex(ValueError, "duplicate key"):
                    sources.check(copy_of_catalog, self.actual)

    def test_duplicate_json_key_or_wrong_field_type_is_not_coerced(self):
        with self.assertRaisesRegex(ValueError, "Duplicate JSON key"):
            json.loads('{"id":1,"id":2}', object_pairs_hook=sources.unique_object)
        catalog = copy.deepcopy(self.catalog)
        catalog["earlierEventProfiles"][0]["severity"] = False
        with self.assertRaisesRegex(ValueError, "invalid key"):
            sources.check(catalog, self.actual)

    def test_unassigned_profile_is_invalid_even_if_both_copies_agree(self):
        data = copy.deepcopy(self.actual)
        data["earlierEventProfiles"][0]["mask"] = "0x80000000"
        with self.assertRaisesRegex(ValueError, "Invalid earlier profile mask"):
            sources.check(data, data)


if __name__ == "__main__":
    unittest.main()
