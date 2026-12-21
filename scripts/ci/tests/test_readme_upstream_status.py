import json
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
        self.refs = dict(zip(status.LINES, ("stable", "dev", "upstream", "compact", "params", "messages",
                                           "voice", "fix505", "fixmp")))
        self.refs.update({"Titanmain": "a" * 40, "missionmain": "b" * 40})
        self.calls = []

    def lookup(self, repo, base, head):
        self.calls.append((base, head))
        index = list(self.refs.values()).index(head)
        return (74 + index, 0) if base == "a" * 40 else (604 + index, 58 - index)

    def test_comparison_direction_and_visible_counts(self):
        heads, counts = status.collect("repo", lambda: self.refs, self.lookup)
        self.assertEqual(self.calls, [(base, head) for head in (
            "stable", "dev", "upstream", "compact", "params", "messages", "voice", "fix505", "fixmp")
            for base in ("a" * 40, "b" * 40)])
        svg = ET.fromstring(status.render(heads, counts, "2026-12-19 04:00:00 UTC"))
        text = [node.text for node in svg.findall(".//{*}text")]
        self.assertEqual(text[:7], ["Snapshot · 2026-12-19 04:00:00 UTC", "Branch · ahead / behind",
                         "Source commit", "Titan-Dynamics/TitanPlanner", "master · aaaaaaaaaaaa",
                         "ArduPilot/MissionPlanner", "master · bbbbbbbbbbbb"])
        self.assertEqual(text[7:11], ["zh-CN", "stable", "74 / 0", "604 / 58"])
        self.assertEqual(text[15:19], ["upstream-first", "upstream", "76 / 0", "606 / 56"])
        self.assertEqual(text[19:23], ["compact-first", "compact", "77 / 0", "607 / 55"])
        self.assertEqual(text[-4:], ["fixmp", "fixmp", "82 / 0", "612 / 50"])
        data = json.loads(svg.findtext("{*}metadata"))
        self.assertEqual(data["Titan-Dynamics/TitanPlanner/master"], self.refs["Titanmain"])
        self.assertEqual(data["ArduPilot/MissionPlanner/master"], self.refs["missionmain"])
        self.assertEqual(len(data), 11)
        for line in status.LINES:
            self.assertEqual(data[line], self.refs[line])

    def test_official_refs_no_fork_mirror_fallback(self):
        parts = [f"{self.refs[line]}\trefs/heads/{line}" for line in status.LINES]
        listing = "\n".join(parts + ["stale\trefs/heads/Titanmain", "stale\trefs/heads/missionmain"])
        replies = [json.dumps({"ref": "refs/heads/master", "object": {"type": "commit", "sha": c * 40}})
                   for c in ("a", "b")]
        with patch.object(status, "git", return_value=listing.encode()) as git, \
                patch.object(status.subprocess, "check_output", side_effect=replies) as api:
            self.assertEqual(status.read_heads(), self.refs)
            self.assertEqual([c.args[0][-1] for c in api.call_args_list], [
                "repos/Titan-Dynamics/TitanPlanner/git/ref/heads/master",
                "repos/ArduPilot/MissionPlanner/git/ref/heads/master"])
            self.assertEqual(git.call_args.args[3:], tuple("refs/heads/" + line for line in status.LINES))
        with patch.object(status, "git", return_value=listing.encode()), \
                patch.object(status.subprocess, "check_output", side_effect=subprocess.CalledProcessError(1, "gh")):
            with self.assertRaises(subprocess.CalledProcessError):
                status.read_heads()
        with patch.object(status, "git", return_value=listing.encode()), \
                patch.object(status.subprocess, "check_output", return_value=replies[0].replace("master", "other")):
            with self.assertRaises(ValueError):
                status.read_heads()
        with patch.object(status, "git", return_value=parts[0].encode()):
            with self.assertRaises(KeyError):
                status.read_heads()

    def test_retired_refs_keep_paths_without_stale_counts(self):
        for retired in ({status.COMPACT}, {status.LINES[-2]}, {status.LINES[-1]}, status.OPTIONAL):
            listing = "\n".join(f"{self.refs[line]}\trefs/heads/{line}" for line in status.LINES
                                if line not in retired)
            with patch.object(status, "git", return_value=listing.encode()), \
                    patch.object(status, "official_master", side_effect=["a" * 40, "b" * 40]):
                heads = status.read_heads()
            self.calls.clear()
            svg = status.render_snapshot(*status.collect("repo", lambda: heads, self.lookup))
            self.assertEqual(len(self.calls), (len(status.LINES) - len(retired)) * 2)
            self.assertEqual(len(svg), 37)
            data = json.loads(ET.fromstring(svg[status.FILENAME]).findtext("{*}metadata"))
            for line in status.LINES:
                self.assertEqual(data[line], None if line in retired else self.refs[line])
                for name in status.badge_names([line]):
                    value = ET.fromstring(svg[name]).findall(".//{*}text")[-1].text
                    self.assertEqual(value == "N/A", line in retired)

    def test_filenames_preserve_published_urls_and_split_orders(self):
        assets = status.render_snapshot(*status.collect("repo", lambda: self.refs, self.lookup))
        self.assertEqual(len(assets), 37)
        self.assertEqual(len(status.THREE_LINE_FILES), 13)
        self.assertTrue(all("/" not in name for name in assets))
        for stem, line, count in (("compact", status.UPSTREAM, 56), ("compact-first", status.COMPACT, 55),
                                  ("fix505", status.LINES[7], 51), ("fixmp", status.LINES[8], 50)):
            badge = ET.fromstring(assets[stem + "-missionmain-behind.svg"])
            self.assertEqual(badge.findtext("{*}title"), f"{line} 相对 ArduPilot/MissionPlanner master：落后 {count}")

    def test_same_counts_different_sha_or_time(self):
        heads, counts = status.collect("repo", lambda: self.refs, self.lookup)
        old = status.render(heads, counts, "first")
        same = status.render(heads, counts, "second")
        different = status.render({**heads, "missionmain": "b" * 39 + "a"}, counts, "first")
        self.assertTrue(status.unchanged(status.FILENAME, old, same))
        self.assertFalse(status.unchanged(status.FILENAME, old, different))
        self.assertFalse(status.unchanged(status.FILENAME, b"broken", old))

    def test_moving_input_aborts_whole_snapshot(self):
        changed = {**self.refs, "zh-CN-dev": "new"}
        refs = iter((self.refs, changed))
        with self.assertRaisesRegex(RuntimeError, "changed during refresh"):
            status.collect("repo", lambda: next(refs), self.lookup)

    def test_api_schema_or_failure_does_not_return_snapshot(self):
        for body in (b'{"base_commit":{"sha":"a"},"ahead_by":74,"behind_by":false}', b'{"ahead_by":74}',
                     b'{"base_commit":{"sha":"a"},"ahead_by":-1,"behind_by":0}',
                     b'{"base_commit":{"sha":"other"},"ahead_by":1,"behind_by":0}'):
            with self.subTest(body=body), patch.object(status.subprocess, "check_output", return_value=body):
                with self.assertRaises((ValueError, KeyError)):
                    status.compare("repo", "a", "b")
        with patch.object(status.subprocess, "check_output", side_effect=subprocess.CalledProcessError(1, "gh")):
            with self.assertRaises(subprocess.CalledProcessError):
                status.compare("repo", "a", "b")

    def test_orphan_status_branch_and_unchanged_tree_skip_write(self):
        for previous_files in ({status.FILENAME}, status.PREVIOUS_FILES, status.THREE_LINE_FILES):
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
                heads, counts = status.collect("repo", lambda: self.refs, self.lookup)
                svg = status.render_snapshot(heads, counts)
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
                status.publish(status.render_snapshot(heads, counts, "next scheduled run"))
                self.assertEqual(status.git("ls-remote", "--heads", "origin", status.STATUS_REF), first)
                counts[6][1] = (730, 1)
                status.publish(status.render_snapshot(heads, counts))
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
        heads, counts = status.collect("repo", lambda: self.refs, self.lookup)
        assets = status.render_snapshot(heads, counts)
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
            self.assertIn(f"{line} 相对 {status.OFFICIAL[base]} master：", badge.findtext(ns + "title"))
            self.assertTrue(badge.findtext(ns + "title").endswith(f" {count}"))
            self.assertEqual([node.text for node in badge.iter(ns + "text")], [direction, str(count)])
        self.assertGreater(int(ET.fromstring(status.render_badge(
            "line", "Titanmain", "ahead", "领先", "#0969da", 100000)).get("width")),
            int(ET.fromstring(assets[status.BADGE_NAMES[0]]).get("width")))

    def test_incomplete_snapshot_fails_before_git_write(self):
        with patch.object(status, "git") as git:
            with self.assertRaisesRegex(ValueError, "incomplete"):
                status.publish({status.FILENAME: b"partial"})
            git.assert_not_called()
