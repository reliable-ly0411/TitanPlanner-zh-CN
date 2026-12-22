"""Exercise the development-only gate with real receipts and tiny packages."""
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import promote as p
import promote_development
import publish as publisher
import receipt
from release_artifacts import write_manifest

SHA = 'a' * 40
RUN = '143'
VERSION = '1.3.83'


class DevelopmentPromotionTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.base = Path(temporary.name)
        self.root = self.base / 'original'
        self.root.mkdir()
        with zipfile.ZipFile(self.root / p.PACKAGE_NAMES[0], 'w') as package:
            package.writestr('BUILD-INFO.json', json.dumps({'commit': SHA, 'version': VERSION}))
        (self.root / p.PACKAGE_NAMES[1]).write_bytes(b'original MSI bytes')
        write_manifest(self.root, SHA, VERSION)
        self.files = receipt.files(self.root)
        self.qa = ':'.join(self.files[name]['sha256'] for name in p.PACKAGE_NAMES)
        self.run = {'repository': {'full_name': p.REPO}, 'id': int(RUN), 'run_attempt': 2,
                    'head_sha': SHA, 'head_branch': p.BRANCH, 'path': p.WORKFLOW,
                    'event': 'workflow_dispatch', 'status': 'completed', 'conclusion': 'success'}
        data = {'schema': 1, 'repository': p.REPO, 'source_sha': SHA, 'run_id': RUN,
                'run_attempt': '2', 'event': 'workflow_dispatch', 'target': 'windows',
                'workflow_sha': SHA, 'workflow_ref': p.REPO + '/' + p.WORKFLOW + '@' + p.REF,
                'files': self.files}
        (self.root / 'provenance.json').write_text(json.dumps(data))
        self.jobs = {'total_count': 2, 'jobs': [{'name': name, 'conclusion': 'success'}
                                                for name in ('validate', 'windows')]}
        self.records = [{'id': 6218, 'name': 'windows-release'}]
        self.run_path = f'repos/{p.REPO}/actions/runs/{RUN}'
        self.git = self.enterContext(patch.object(p, 'git', side_effect=self.git_result))
        self.api = self.enterContext(patch.object(p, 'api', side_effect=self.api_result))
        self.archives = self.enterContext(patch.object(p, 'artifacts', return_value=self.records))
        self.archive = self.enterContext(patch.object(p, 'archive', side_effect=self.zip_artifact))

    def api_result(self, path):
        if path == self.run_path:
            return self.run
        self.assertEqual(path, self.run_path + '/attempts/2/jobs?per_page=100')
        return self.jobs

    def git_result(self, *args):
        if args == ('rev-parse', 'HEAD'):
            return SHA
        if args == ('fetch', '--no-tags', 'origin', 'refs/heads/' + self.run['head_branch']):
            return ''
        self.assertEqual(args, ('merge-base', '--is-ancestor', SHA, 'FETCH_HEAD'))
        return ''

    def zip_artifact(self, repo, record):
        self.assertEqual(repo, p.REPO)
        self.assertEqual(record, self.records[0])
        buffer = io.BytesIO()
        with zipfile.ZipFile(buffer, 'w') as archive:
            for file in self.root.iterdir():
                archive.write(file, file.name)
        return buffer.getvalue()

    def verify(self, qa=None):
        with tempfile.TemporaryDirectory(dir=self.base) as path:
            return p.verified_candidate(RUN, SHA, self.qa if qa is None else qa, Path(path))

    def test_same_original_run_and_gpd_hashes(self):
        self.assertEqual(self.verify(), VERSION)
        self.archive.assert_called_once()
        self.assertTrue(all('push' not in call.args for call in self.git.call_args_list))

    def test_stable_topic_other_repo_and_pr_runs_are_rejected(self):
        original = self.run
        for changed in ({'head_branch': 'zh-CN'}, {'head_branch': 'master'},
                        {'head_branch': 'topic'}, {'event': 'pull_request'},
                        {'event': 'push'}, {'head_sha': 'b' * 40},
                        {'repository': {'full_name': 'other/repo'}}):
            with self.subTest(changed=changed), self.assertRaises(ValueError):
                self.run = {**original, **changed}
                self.verify()
        self.archive.assert_not_called()

    def test_windows_must_pass_in_exact_attempt(self):
        self.jobs['jobs'][1]['conclusion'] = 'failure'
        with self.assertRaisesRegex(ValueError, 'Windows/GUI/MSI'):
            self.verify()
        self.archive.assert_not_called()

    def test_unique_artifact_and_checkout_history(self):
        self.archives.return_value = self.records * 2
        with self.assertRaisesRegex(ValueError, 'one original'):
            self.verify()
        def non_ancestor(*args):
            if args[0] == 'merge-base':
                raise subprocess.CalledProcessError(1, 'merge-base')
            return self.git_result(*args)
        self.git.side_effect = non_ancestor
        with self.assertRaisesRegex(ValueError, 'branch history'):
            self.verify()
        self.archive.assert_not_called()

    def test_desktop_bytes_and_receipt_cannot_be_replaced(self):
        with self.assertRaisesRegex(ValueError, 'desktop-tested'):
            self.verify('b' * 64 + ':' + 'c' * 64)
        with self.assertRaisesRegex(ValueError, 'SHA-256'):
            self.verify('')
        (self.root / p.PACKAGE_NAMES[1]).write_bytes(b'rebuilt')
        with self.assertRaisesRegex(ValueError, 'Artifact bytes'):
            self.verify()

    def test_archive_refuses_unexpected_member(self):
        (self.root / 'extra').write_bytes(b'not a release asset')
        with self.assertRaisesRegex(ValueError, 'artifact paths'):
            self.verify()

    def test_only_exact_manual_development_workflow_can_publish(self):
        with patch.dict(os.environ, {'GITHUB_REPOSITORY': p.REPO, 'GITHUB_REF': 'refs/heads/zh-CN',
                                     'GITHUB_WORKFLOW_REF': p.REPO + '/.github/workflows/promote-release.yml@' + p.REF,
                                     'GITHUB_EVENT_NAME': 'workflow_dispatch'}), \
                patch.object(p, 'verified_candidate') as candidate:
            with self.assertRaisesRegex(ValueError, 'restricted'):
                promote_development.main()
            candidate.assert_not_called()

    def test_upstream_first_binds_workflow_run_and_checkout_to_one_line(self):
        ref = 'refs/heads/' + p.UPSTREAM_FIRST
        env = {'GITHUB_REPOSITORY': p.REPO, 'GITHUB_REF': ref,
               'GITHUB_WORKFLOW_REF': p.REPO + '/.github/workflows/promote-release.yml@' + ref,
               'GITHUB_EVENT_NAME': 'workflow_dispatch', 'CANDIDATE_RUN_ID': RUN,
               'SOURCE_SHA': SHA, 'DESKTOP_PACKAGE_HASHES': self.qa}
        self.enterContext(patch.object(p, 'application_version', return_value=VERSION))
        with patch.dict(os.environ, env), patch.object(p, 'publish') as publish:
            with self.assertRaises(ValueError):
                promote_development.main()  # The selected run belongs to zh-CN-dev.
            self.run['head_branch'] = p.UPSTREAM_FIRST
            path = self.root / 'provenance.json'
            data = json.loads(path.read_text())
            data['workflow_ref'] = p.REPO + '/' + p.WORKFLOW + '@' + ref
            path.write_text(json.dumps(data))
            promote_development.main()
            self.assertEqual(publish.call_args.args[-1], p.UPSTREAM_FIRST)
            self.git.assert_any_call('fetch', '--no-tags', 'origin', ref)
            with patch.dict(os.environ, {'GITHUB_WORKFLOW_REF': p.REPO + '/.github/workflows/promote-release.yml@' + p.REF}):
                with self.assertRaises(ValueError):
                    promote_development.main()
            publish.assert_called_once()

    def test_only_regular_development_uses_a_commit_suffix(self):
        sha = '09db06b282b7d49778bda066dc9931ae2133d831'
        self.assertEqual('v1.3.83-zh2-dev-09db06b282b7', publisher.development_tag(VERSION, sha, p.BRANCH))
        self.assertNotEqual(publisher.development_tag(VERSION, sha, p.BRANCH), publisher.development_tag(VERSION, SHA, p.BRANCH))
        with self.assertRaisesRegex(ValueError, 'metadata'):
            publisher.development_tag(VERSION, sha, p.UPSTREAM_FIRST)
        with self.assertRaises(ValueError):
            publisher.development_tag(VERSION, sha, 'zh-CN')

    def test_stable_attempt_uses_same_verified_archive_and_forbids_branch_substitution(self):
        ref = 'refs/heads/zh-CN'
        env = {'GITHUB_REPOSITORY': p.REPO, 'GITHUB_REF': ref,
               'GITHUB_WORKFLOW_REF': p.REPO + '/.github/workflows/promote-release.yml@' + ref,
               'GITHUB_EVENT_NAME': 'workflow_dispatch', 'CANDIDATE_RUN_ID': RUN, 'SOURCE_SHA': SHA}
        with patch.dict(os.environ, env), patch.object(p, 'publish') as publish, \
                patch.object(p, 'application_version', return_value=VERSION) as source_version:
            with self.assertRaisesRegex(ValueError, 'head_branch'):
                p.promote(p.STABLE)
            self.run['head_branch'] = 'zh-CN'
            path = self.root / 'provenance.json'
            data = json.loads(path.read_text())
            data['workflow_ref'] = p.REPO + '/' + p.WORKFLOW + '@' + ref
            path.write_text(json.dumps(data))
            p.promote(p.STABLE)
            self.archive.assert_called_once()
            self.api.assert_any_call(self.run_path + '/attempts/2/jobs?per_page=100')
            self.assertEqual(publish.call_args.args[-1], 'zh-CN')
            source_version.return_value = '1.3.84'
            with self.assertRaisesRegex(ValueError, 'source version'):
                p.promote(p.STABLE)
            publish.assert_called_once()


if __name__ == '__main__':
    unittest.main()
