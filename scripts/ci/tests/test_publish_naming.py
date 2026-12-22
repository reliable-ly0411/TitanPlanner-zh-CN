"""Offline presentation, revision and immutable publication checks for both lines."""
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import publish as p
from release_artifacts import artifact_names, write_manifest

SHA = 'a' * 40
VERSION = '1.3.83'
UPSTREAM = 'Original upstream release note\n\n### TitanPlanner\n\n- Changes'
NOTES = '本仓变更\n\n# 上游发行说明\n\n' + UPSTREAM


class PublishNamingTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.names = artifact_names(SHA, VERSION) + ['SHA256SUMS', 'build-info.json']
        for name in self.names[:2]:
            (self.root / name).write_bytes(name.encode())
        write_manifest(self.root, SHA, VERSION)
        self.release = {'id': 23, 'draft': False, 'prerelease': True, 'html_url': 'url',
                        'published_at': '2026-12-20T04:43:31Z', 'assets': []}
        for name in self.names:
            data = (self.root / name).read_bytes()
            self.release['assets'].append({'name': name, 'size': len(data),
                                           'digest': 'sha256:' + hashlib.sha256(data).hexdigest()})
        self.git = self.enterContext(patch.object(p, 'git', return_value=NOTES))
        self.mapping = (Path(__file__).resolve().parents[3] / p.DISTRIBUTION_FILE).read_text(encoding='utf-8')
        self.tag = self.enterContext(patch.object(p, 'tag_target', return_value=SHA))
        self.history = self.enterContext(patch.object(p.subprocess, 'check_output', return_value='[[]]'))
        self.gh = self.enterContext(patch.object(p.subprocess, 'run'))
        self.api = self.enterContext(patch.object(p, 'api', side_effect=self.response))

    def response(self, path, *args):
        if path == 'latest':
            return {'id': 1}
        if path == '23':
            self.assertEqual(args[:3], ('-X', 'PATCH', '-f'))
            return {'name': args[3].removeprefix('name=')}
        if self.gh.called:
            cmd = self.gh.call_args.args[0]
            self.release['name'] = cmd[cmd.index('--title') + 1]
            self.release['tag_name'] = cmd[3]
            self.release['body'] = (self.root / 'release-notes.md').read_text()
        return self.release

    def test_historical_count_skips_drafts_terrain_and_wrong_version(self):
        def entry(i, suffix, name='', draft=False):
            return dict(id=i, name=name, draft=draft, published_at='2026-12-21T01:00:00Z',
                        tag_name='v2.0.0-zh2-' + suffix)
        rows = [entry(1, 'a' * 12), entry(2, 'dev-' + 'b' * 12), entry(3, 'c' * 12, draft=True),
                entry(4, 'dev-upstream.1'), dict(entry(5, ''), tag_name='terrain-cn30')]
        self.assertEqual(p.next_revision('2.0.0', rows + rows), 3)
        self.assertEqual(p.next_revision('2.0.1', rows), 1)
        self.assertEqual(p.next_revision('1.3.83', rows), 10)
        rows[1]['name'] = 'TitanPlanner 中文版 v2.0.0 · 开发预发布 · R12'
        self.assertEqual(p.next_revision('2.0.0', rows), 13)

    def test_new_prerelease_uses_exact_source_four_assets_and_calibrates_only_new_title(self):
        for branch, suffix, channel in (('zh-CN', '', '测试预发布（稳定维护线）'),
                                        ('zh-CN-dev', 'dev-', '开发预发布（常规开发线）')):
            with self.subTest(branch=branch), patch.object(p, 'datetime', wraps=datetime) as clock:
                clock.now.return_value = datetime(2026, 12, 20, 4, 42, tzinfo=timezone.utc)
                self.tag.side_effect = [None, SHA]
                p.publish('123', SHA, VERSION, self.root, branch)
                cmd = self.gh.call_args.args[0]
                self.assertEqual(cmd[:4], ['gh', 'release', 'create', f'v1.3.83-zh2-{suffix}aaaaaaaaaaaa'])
                self.assertEqual([Path(arg).name for arg in cmd[4:8]], self.names)
                self.assertIn('--prerelease', cmd)
                self.assertIn('--latest=false', cmd)
                self.assertEqual(cmd[cmd.index('--target') + 1], SHA)
                self.git.assert_called_with('show', SHA + ':docs/releases/upstream-sync.md')
                actual = f'TitanPlanner 中文版 v1.3.83 · 2026-12-20 12:43 · {channel} · R10'
                self.api.assert_called_with('23', '-X', 'PATCH', '-f', 'name=' + actual)
                notes = (self.root / 'release-notes.md').read_text()
                for value in (branch, SHA, 'actions/runs/123', '本仓变更', '## 安装与兼容',
                              '## 已知问题', '## 验证范围', '## 下载校验', '## 上游发行说明'):
                    self.assertIn(value, notes)
                for item in self.release['assets'][:2]:
                    self.assertIn(item['digest'][7:], notes)
                self.assertTrue(notes.endswith(UPSTREAM + '\n'))

    def test_ordered_distribution_binds_manifest_source_notes_and_readback(self):
        write_manifest(self.root, SHA, VERSION, ref='refs/heads/' + p.UPSTREAM_FIRST, msi_version='1.0.42')
        data = (self.root / 'build-info.json').read_bytes()
        info = json.loads(data)
        dist = json.loads(self.mapping)['distribution_version']
        self.assertEqual((info['version'], info['msi_version'], info['distribution_version']),
                         (VERSION, '1.0.42', dist))
        self.release['assets'][-1].update(size=len(data), digest='sha256:' + hashlib.sha256(data).hexdigest())
        self.git.side_effect = [self.mapping, NOTES, '']
        self.tag.side_effect = [None, SHA]
        with patch.object(p, 'datetime', wraps=datetime) as clock:
            clock.now.return_value = datetime(2026, 12, 20, 4, 43, tzinfo=timezone.utc)
            p.publish('123', SHA, VERSION, self.root, p.UPSTREAM_FIRST)
        self.git.assert_any_call('show', SHA + ':' + p.DISTRIBUTION_FILE)
        cmd = self.gh.call_args.args[0]
        self.assertEqual(cmd[3], 'v' + dist)
        self.assertEqual([Path(arg).name for arg in cmd[4:8]], self.names)
        self.assertEqual(cmd[cmd.index('--target') + 1], SHA)
        self.assertIn('--prerelease', cmd)
        self.assertIn('--latest=false', cmd)
        self.assertEqual(self.release['name'], 'TitanPlanner 中文版 v1.3.83 · 2026-12-20 12:43 · 开发预发布（上游优先） · R10')
        self.assertEqual(p.next_revision(VERSION, [self.release]), 11)
        self.assertEqual(p.next_revision('1.3.84', [self.release]), 1)
        body = self.release['body']
        self.assertIn('程序版本 1.3.83 · 衍生预发布 ' + dist, body)
        self.assertTrue(body.endswith(UPSTREAM + '\n'))
        self.gh.reset_mock()
        self.git.side_effect = [self.mapping] * 3
        self.tag.side_effect = None
        p.publish('123', SHA, VERSION, self.root, p.UPSTREAM_FIRST)
        self.release['body'] = body.replace('衍生预发布 ' + dist, '旧版')
        with self.assertRaisesRegex(ValueError, 'metadata'):
            p.publish('123', SHA, VERSION, self.root, p.UPSTREAM_FIRST)
        self.release.update(body=body, tag_name='v1.4.0-zh2-dev-upstream.1')
        with self.assertRaisesRegex(ValueError, 'tag'):
            p.publish('123', SHA, VERSION, self.root, p.UPSTREAM_FIRST)
        self.gh.assert_not_called()

    def test_upstream_order_is_numeric_and_respects_existing_tags_and_releases(self):
        prefix = '1.4.0-zh2-dev-upstream.'
        for bad in ('1', '0', '02', '2+new', '2\n', '２'):
            with self.subTest(bad=bad), self.assertRaises(ValueError):
                p.upstream_metadata(json.dumps({'distribution_version': prefix + bad}))
        self.git.return_value = SHA + '\trefs/tags/v' + prefix + '9'
        p.check_upstream_order('v' + prefix + '10', [])
        for n in ('8', '9'):
            with self.assertRaisesRegex(ValueError, 'increase'):
                p.check_upstream_order('v' + prefix + n, [])
        with self.assertRaisesRegex(ValueError, 'increase'):
            p.check_upstream_order('v' + prefix + '10', [dict(self.release, tag_name='v' + prefix + '11')])

    def test_upstream_requires_matching_original_distribution_before_tag_lookup(self):
        self.git.return_value = self.mapping
        for extra in ({}, {'distribution_version': '1.4.0-zh2-dev-upstream.1'}):
            write_manifest(self.root, SHA, VERSION, **extra)
            with self.assertRaisesRegex(ValueError, 'metadata'):
                p.publish('123', SHA, VERSION, self.root, p.UPSTREAM_FIRST)
        self.tag.assert_not_called()
        self.gh.assert_not_called()

    def test_no_creation_for_incomplete_notes(self):
        self.tag.return_value = None
        for body in ('', 'local only', '# 上游发行说明\nupstream only'):
            self.git.return_value = body
            with self.assertRaisesRegex(ValueError, 'upstream release notes'):
                p.publish('123', SHA, VERSION, self.root, 'zh-CN')
        self.gh.assert_not_called()

    def existing(self, branch='zh-CN-dev'):
        tag = ('v1.3.83-zh2-' + ('' if branch in p.STABLE else 'dev-') + SHA[:12])
        self.release['name'] = f'TitanPlanner 中文版 v1.3.83 · 2026-12-20 12:43 · {p.CHANNELS[branch]} · R10'
        self.release['body'] = p.notes_text('123', SHA, VERSION, branch, tag, self.root)

    def test_development_artifact_cannot_cross_lines_or_runs(self):
        self.existing()
        body = self.release['body']
        self.git.return_value = self.mapping
        for run, branch in (('123', 'integration/upstream-first'), ('124', 'zh-CN-dev')):
            with self.subTest(run=run, branch=branch), self.assertRaisesRegex(ValueError, 'metadata'):
                p.publish(run, SHA, VERSION, self.root, branch)
        for before, after in (('zh-CN-dev', 'integration/upstream-first'),
                              ('/runs/123', '/runs/999'),
                              ('工作流提交 `' + SHA, '工作流提交 `' + 'b' * 40)):
            # A matching link in upstream text cannot override the introduction.
            self.release['body'] = body.replace(before, after, 1) + body
            with self.subTest(field=before), self.assertRaisesRegex(ValueError, 'metadata'):
                p.publish('123', SHA, VERSION, self.root, 'zh-CN-dev')
        self.gh.assert_not_called()
        self.assertTrue(all(len(call.args) == 1 for call in self.api.call_args_list))

    def test_retry_rejects_uncalibrated_title_wrong_channel_history_and_latest(self):
        self.existing()
        actual = self.release['name']
        for wrong in (actual.replace('12:43', '12:42'), actual.replace('常规开发线', '上游优先'),
                      actual.replace('1.3.83', '1.3.84'), actual.split(' · R')[0]):
            self.release['name'] = wrong
            with self.subTest(title=wrong), self.assertRaisesRegex(ValueError, 'title'):
                p.publish('123', SHA, VERSION, self.root, 'zh-CN-dev')
        self.release.update(name=actual, id=1)
        with self.assertRaisesRegex(ValueError, 'Latest'):
            p.publish('123', SHA, VERSION, self.root, 'zh-CN-dev')
        self.gh.assert_not_called()
        self.assertTrue(all(len(call.args) == 1 for call in self.api.call_args_list))

    def test_extract_only_changes_and_preserve_upstream_verbatim(self):
        for local in (
                '## 上游优先版 · Windows 开发预发布\n\n适用于 64 位 Windows。\n\n'
                '### 这次更新了什么\n\n- 改动\n\n### 版本和验证范围\n\n该版在 Windows 10 离线检查了 ZIP 与 MSI。',
                '本版简介\n\n## 本版变化\n- 改动\n## 安装与兼容\n旧安装说明\n## 已知问题\n旧问题\n'
                '## 验证范围\n旧结论\n## 下载校验\n旧摘要',
                '## 本次同步与汉化差异\n- 改动'):
            with self.subTest(local=local):
                full = UPSTREAM + '\n\n## 验证范围\nUpstream only.'
                self.git.return_value = local + '\n\n## 上游发行说明\n\n' + full
                self.existing('zh-CN')
                body = self.release['body']
                self.assertEqual(body.split('## 本版变化\n')[1].split('\n## 安装与兼容')[0].strip(), '- 改动')
                self.assertTrue(body.endswith(full + '\n'))
                self.assertNotIn('上游优先版', body)
                self.assertNotIn('该版在 Windows 10', body)
        with self.assertRaisesRegex(ValueError, 'Missing reviewed changes'):
            p.source_sections('## 版本和验证范围\n旧结论\n# 上游发行说明\ntext')

    def test_existing_release_is_immutable_and_mismatches_are_rejected(self):
        for branch in ('zh-CN', 'zh-CN-dev'):
            self.existing(branch)
            self.release['body'] = self.release['body'].replace('\n', '\r\n')
            p.publish('123', SHA, VERSION, self.root, branch)
        self.release['assets'].pop()
        with self.assertRaisesRegex(ValueError, 'refusing to replace'):
            p.publish('123', SHA, VERSION, self.root, 'zh-CN-dev')
        self.tag.return_value = 'b' * 40
        with self.assertRaisesRegex(ValueError, 'another commit'):
            p.publish('123', SHA, VERSION, self.root, 'zh-CN')
        self.gh.assert_not_called()
        self.history.assert_not_called()
        self.assertTrue(all(len(call.args) == 1 for call in self.api.call_args_list))
