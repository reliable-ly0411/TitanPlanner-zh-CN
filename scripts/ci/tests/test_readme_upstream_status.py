import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import readme_upstream_status as status


class StatusSnapshotTests(unittest.TestCase):
    def setUp(self):
        self.refs = dict(zip(status.BRANCHES, ("stable", "dev", "compact", "titan", "mission")))
        self.calls = []

    def lookup(self, repo, base, head):
        self.calls.append((base, head))
        return {("titan", "stable"): (74, 0), ("mission", "stable"): (604, 58),
                ("titan", "dev"): (179, 0), ("mission", "dev"): (709, 58),
                ("titan", "compact"): (314, 0), ("mission", "compact"): (729, 1)}[(base, head)]

    def test_comparison_direction_and_visible_counts(self):
        counts = status.collect("repo", lambda: self.refs, self.lookup)
        self.assertEqual(self.calls, [("titan", "stable"), ("mission", "stable"),
                                      ("titan", "dev"), ("mission", "dev"),
                                      ("titan", "compact"), ("mission", "compact")])
        svg = ET.fromstring(status.render(counts))
        self.assertEqual([node.text for node in svg.iter("{http://www.w3.org/2000/svg}text")],
                         ["ahead / behind", "Titanmain", "missionmain",
                          "zh-CN", "74 / 0", "604 / 58", "zh-CN-dev", "179 / 0", "709 / 58",
                          "compact", "314 / 0", "729 / 1"])
        self.assertIn("领先 74，落后 0", next(svg.iter("{http://www.w3.org/2000/svg}desc")).text)

    def test_compact_uses_exact_ref_and_flat_distinct_filenames(self):
        listing = "".join(f"{sha}\trefs/heads/{ref}\n" for ref, sha in self.refs.items())
        with patch.object(status, "git", return_value=listing.encode()) as git:
            self.assertEqual(status.read_heads(), self.refs)
            self.assertIn("refs/heads/compact/zh-CN-dev-90accffd-titan", git.call_args.args)
        assets = status.render_snapshot(status.collect("repo", lambda: self.refs, self.lookup))
        self.assertEqual(set(assets) - status.PREVIOUS_FILES, {
            "compact-Titanmain-ahead.svg", "compact-Titanmain-behind.svg",
            "compact-missionmain-ahead.svg", "compact-missionmain-behind.svg"})
        self.assertEqual(len(assets), 13)
        self.assertTrue(all("/" not in name for name in assets))
        badge = ET.fromstring(assets["compact-missionmain-behind.svg"])
        self.assertIn(status.COMPACT, badge.findtext("{*}title"))
        self.assertTrue(badge.findtext("{*}title").endswith("落后 1"))

    def test_moving_input_aborts_whole_snapshot(self):
        changed = {**self.refs, "zh-CN-dev": "new"}
        refs = iter((self.refs, changed))
        with self.assertRaisesRegex(RuntimeError, "changed during refresh"):
            status.collect("repo", lambda: next(refs), self.lookup)

    def test_api_schema_or_failure_does_not_return_snapshot(self):
        for body in (b'{"ahead_by":74,"behind_by":false}', b'{"ahead_by":74}',
                     b'{"ahead_by":-1,"behind_by":0}'):
            with self.subTest(body=body), patch.object(status.subprocess, "check_output", return_value=body):
                with self.assertRaises((ValueError, KeyError)):
                    status.compare("repo", "a", "b")
        with patch.object(status.subprocess, "check_output", side_effect=subprocess.CalledProcessError(1, "gh")):
            with self.assertRaises(subprocess.CalledProcessError):
                status.compare("repo", "a", "b")

    def test_orphan_status_branch_and_unchanged_tree_skip_write(self):
        for previous_files in ({status.FILENAME}, status.PREVIOUS_FILES):
            with self.subTest(previous_files=previous_files):
                self.exercise_status_branch(previous_files)

    def exercise_status_branch(self, previous_files):
        with tempfile.TemporaryDirectory() as directory:
            old = Path.cwd()
            try:
                os.chdir(directory)
                status.git("init", "--quiet", "--bare", "remote.git")
                status.git("init", "--quiet", "work")
                os.chdir("work")
                status.git("remote", "add", "origin", "../remote.git")
                counts = status.collect("repo", lambda: self.refs, self.lookup)
                svg = status.render_snapshot(counts)
                entries = []
                for name in sorted(previous_files):
                    blob = status.git("hash-object", "-w", "--stdin", data=svg[name]).decode().strip()
                    entries.append(f"100644 blob {blob}\t{name}\n")
                old_tree = status.git("mktree", data="".join(entries).encode()).decode().strip()
                old_commit = status.git("-c", "user.name=test", "-c", "user.email=test@example.invalid",
                                        "commit-tree", old_tree, "-m", "old").decode().strip()
                status.git("push", "origin", f"{old_commit}:{status.STATUS_REF}")
                status.publish(svg)
                first = status.git("ls-remote", "--heads", "origin", status.STATUS_REF)
                self.assertEqual(len(first.splitlines()), 1)
                status.publish(svg)
                self.assertEqual(status.git("ls-remote", "--heads", "origin", status.STATUS_REF), first)
                counts[2][1] = (730, 1)
                status.publish(status.render_snapshot(counts))
                second = status.git("ls-remote", "--heads", "origin", status.STATUS_REF)
                self.assertNotEqual(first, second)
                refs = status.git("--git-dir=../remote.git", "for-each-ref", "--format=%(refname)").decode().splitlines()
                self.assertEqual(refs, [status.STATUS_REF])
                self.assertEqual(status.git("--git-dir=../remote.git", "rev-list", "--count",
                                            status.STATUS_REF).strip(), b"3")
                missing_name = status.BADGE_NAMES[0]
                parent = second.split()[0].decode()
                entries = status.git("ls-tree", parent).splitlines(keepends=True)
                partial = status.git("mktree", data=b"".join(
                    entry for entry in entries if not entry.endswith(f"\t{missing_name}\n".encode())
                )).decode().strip()
                partial_commit = status.git("-c", "user.name=test", "-c", "user.email=test@example.invalid",
                                            "commit-tree", partial, "-p", parent, "-m", "incomplete").decode().strip()
                status.git("push", "origin", f"{partial_commit}:{status.STATUS_REF}")
                before_error = status.git("ls-remote", "--heads", "origin", status.STATUS_REF)
                with self.assertRaisesRegex(RuntimeError, "unexpected or missing"):
                    status.publish(svg)
                self.assertEqual(status.git("ls-remote", "--heads", "origin", status.STATUS_REF), before_error)
            finally:
                os.chdir(old)


    def test_all_badge_text_geometry_and_accessible_identity(self):
        counts = status.collect("repo", lambda: self.refs, self.lookup)
        assets = status.render_snapshot(counts)
        self.assertEqual(set(assets), {status.FILENAME, *status.BADGE_NAMES})
        ns = "{http://www.w3.org/2000/svg}"
        for name, (line, base, direction, count) in zip(status.BADGE_NAMES, (
                (line, base, direction, pair[i])
                for line, row in zip(status.LINES, counts)
                for base, pair in zip(status.MIRRORS, row)
                for i, (direction, _, _) in enumerate(status.DIRECTIONS))):
            badge = ET.fromstring(assets[name])
            self.assertEqual(badge.get("height"), "20")
            self.assertEqual(badge.get("aria-labelledby"), "title")
            self.assertIn(f"{line} 相对 {base}：", badge.findtext(ns + "title"))
            self.assertTrue(badge.findtext(ns + "title").endswith(f" {count}"))
            self.assertEqual([node.text for node in badge.iter(ns + "text")], [direction, str(count)])
        self.assertGreater(int(ET.fromstring(status.render_badge(
            "line", "base", "ahead", "领先", "#0969da", 100000)).get("width")),
            int(ET.fromstring(assets[status.BADGE_NAMES[0]]).get("width")))

    def test_incomplete_snapshot_fails_before_git_write(self):
        with patch.object(status, "git") as git:
            with self.assertRaisesRegex(ValueError, "incomplete"):
                status.publish({status.FILENAME: b"partial"})
            git.assert_not_called()
