"""Exercise the mirror CLI against local Git remotes, without live credentials."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

SCRIPT = Path(__file__).resolve().parents[1] / 'mirror_upstreams.py'


class MirrorTests(unittest.TestCase):
    def setUp(self):
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        root = Path(workspace.name)
        self.origin = root / 'origin.git'
        titan = root / 'titan.git'
        mission = root / 'mission.git'
        self.work = root / 'work'
        for remote in (self.origin, titan, mission):
            self.git('init', '--bare', str(remote), cwd=root)
        self.git('init', '--initial-branch=main', str(self.work), cwd=root)
        self.git('config', 'user.name', 'Mirror test')
        self.git('config', 'user.email', 'mirror-test@example.invalid')
        self.git('config', 'commit.gpgsign', 'false')
        self.git('remote', 'add', 'origin', self.origin.as_uri())
        self.git('config', 'url.' + titan.as_uri() + '.insteadOf',
                 'https://github.com/Titan-Dynamics/TitanPlanner.git')
        self.git('config', 'url.' + mission.as_uri() + '.insteadOf',
                 'https://github.com/ArduPilot/MissionPlanner.git')
        # Distinct histories expose an accidental fetch/push of the other mirror.
        self.titan_base = self.commit('Titan old')
        self.git('push', 'origin', 'HEAD:refs/heads/Titanmain')
        self.titan_head = self.commit('Titan new')
        self.git('push', titan.as_uri(), 'HEAD:refs/heads/master')
        self.git('checkout', '--orphan', 'mission')
        self.mission_base = self.commit('MP old')
        self.git('push', 'origin', 'HEAD:refs/heads/missionmain')
        workflow = self.work / '.github/workflows/example.yml'
        workflow.parent.mkdir(parents=True)
        workflow.write_text('name: upstream workflow\n')
        self.git('add', '.github')
        self.mission_head = self.commit('MP new')
        self.git('push', mission.as_uri(), 'HEAD:refs/heads/master')

    def git(self, *args, cwd=None):
        result = subprocess.run(['git', '-c', 'protocol.file.allow=always', *args],
                                cwd=cwd or self.work, capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        return result.stdout.strip()

    def commit(self, description):
        self.git('commit', '--allow-empty', '-m', description)
        return self.git('rev-parse', 'HEAD')

    def remote(self, branch):
        return self.git('ls-remote', '--refs', 'origin', 'refs/heads/' + branch).split()[0]

    def mirror(self, *args):
        env = dict(os.environ, GITHUB_EVENT_NAME='schedule')
        env.pop('GITHUB_STEP_SUMMARY', None)
        return subprocess.run([sys.executable, str(SCRIPT), *args], cwd=self.work, env=env,
                              capture_output=True, text=True)

    def reject_mission_push(self):
        hook = self.origin / 'hooks' / 'pre-receive'
        hook.write_bytes(b"""#!/bin/sh
while read old new ref; do
  if [ "$ref" = refs/heads/missionmain ]; then
    echo "simulated workflow write permission denied" >&2
    exit 1
  fi
done
""")
        hook.chmod(0o755)

    def test_mission_push_failure_is_visible_and_titan_can_still_advance(self):
        self.reject_mission_push()
        mission = self.mirror('missionmain')
        self.assertNotEqual(mission.returncode, 0)
        self.assertIn('workflow write permission denied', mission.stderr)
        self.assertIn('missionmain:', mission.stderr)
        self.assertEqual(self.remote('missionmain'), self.mission_base)
        self.assertEqual(self.remote('Titanmain'), self.titan_base)

        titan = self.mirror('Titanmain')
        self.assertEqual(titan.returncode, 0, titan.stdout + titan.stderr)
        self.assertEqual(self.remote('Titanmain'), self.titan_head)
        self.assertEqual(self.remote('missionmain'), self.mission_base)

    def test_scheduled_workflow_change_advances_mission_without_changing_titan(self):
        mission = self.mirror('missionmain')
        self.assertEqual(mission.returncode, 0, mission.stdout + mission.stderr)
        self.assertEqual(self.remote('missionmain'), self.mission_head)
        self.assertEqual(self.remote('Titanmain'), self.titan_base)

    def test_exact_ref_needs_no_write(self):
        self.git('push', 'origin', 'HEAD:refs/heads/missionmain')
        self.reject_mission_push()
        result = self.mirror('missionmain')
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertIn('already exact', result.stdout)
        self.assertEqual(self.remote('missionmain'), self.mission_head)
        self.assertEqual(self.remote('Titanmain'), self.titan_base)

    def test_diverged_ref_is_not_force_pushed(self):
        self.git('checkout', '--detach', self.mission_base)
        divergent = self.commit('Independent mirror change')
        self.git('push', 'origin', 'HEAD:refs/heads/missionmain')
        result = self.mirror('missionmain')
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('not a fast-forward', result.stderr)
        self.assertEqual(self.remote('missionmain'), divergent)
        self.assertEqual(self.remote('Titanmain'), self.titan_base)

    def test_legacy_sync_call_only_updates_titan(self):
        self.reject_mission_push()
        result = self.mirror()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertEqual(self.remote('Titanmain'), self.titan_head)
        self.assertEqual(self.remote('missionmain'), self.mission_base)

    def test_github_mode_checks_the_actual_remote_after_a_non_forced_patch(self):
        # Route both reads and the API write to the local Git fixture.
        self.git('config', 'url.' + self.origin.as_uri() + '.insteadOf',
                 'https://github.com/reliable-ly0411/TitanPlanner-zh-CN.git')
        tool = self.work / 'gh'
        tool.write_text("""#!/bin/sh
set -eu
test "$*" = "api --hostname github.com --silent repos/reliable-ly0411/TitanPlanner-zh-CN/git/refs/heads/missionmain -X PATCH -f sha=$EXPECTED -F force=false"
if test -f simulate-no-write; then exit 0; fi
git push origin "$EXPECTED:refs/heads/missionmain"
""")
        tool.chmod(0o755)
        from unittest.mock import patch
        with patch.dict(os.environ, PATH=str(self.work) + os.pathsep + os.environ['PATH'],
                        EXPECTED=self.mission_head):
            marker = self.work / 'simulate-no-write'
            marker.touch()
            result = self.mirror('missionmain', '--github')
            self.assertNotEqual(result.returncode, 0)
            self.assertIn('did not match', result.stderr)
            marker.unlink()
            self.reject_mission_push()
            result = self.mirror('missionmain', '--github')
            self.assertNotEqual(result.returncode, 0)
            self.assertIn('workflow write permission denied', result.stderr)
            (self.origin / 'hooks' / 'pre-receive').unlink()
            result = self.mirror('missionmain', '--github')
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertEqual(self.remote('missionmain'), self.mission_head)
            self.assertEqual(self.remote('Titanmain'), self.titan_base)

    def test_late_upstream_advance_requires_exact_readback_and_forward_history(self):
        import runpy
        from unittest.mock import patch
        sync = runpy.run_path(str(SCRIPT))['sync']
        old, target, latest = self.titan_base, self.titan_head, 'b' * 40
        for readback, tip, status in ((target, latest, 'ahead'), (old, latest, 'ahead'),
                                      (target, latest, 'diverged'), (target, None, '')):
            with self.subTest(readback=readback, tip=tip, status=status), \
                    patch.dict(os.environ, GITHUB_STEP_SUMMARY=''), \
                    patch.dict(sync.__globals__, github_update=lambda *args: None), \
                    patch('subprocess.check_output', side_effect=[old, target, readback, tip or '', status]), \
                    patch('builtins.print') as log:
                if readback == target and status == 'ahead':
                    sync('Titanmain', True)
                    self.assertIn('::warning::', str(log.call_args_list))
                else:
                    with self.assertRaises(RuntimeError):
                        sync('Titanmain', True)

    def test_only_permission_errors_can_use_the_scoped_key(self):
        import runpy
        from unittest.mock import Mock, patch
        update = runpy.run_path(str(SCRIPT))['github_update']
        fallback = Mock()
        with patch.dict(update.__globals__, deploy=fallback), patch('subprocess.run') as api:
            api.return_value = subprocess.CompletedProcess([], 1, stderr='not a fast-forward (HTTP 422)')
            with self.assertRaises(RuntimeError):
                update('Titanmain', self.titan_head, 'test-only')
            fallback.assert_not_called()
            api.return_value = subprocess.CompletedProcess(
                [], 1, stderr='refusing to allow a GitHub App to create or update workflow')
            update('Titanmain', self.titan_head, 'test-only')
            fallback.assert_called_once_with('Titanmain', self.titan_head, 'test-only')

    def test_cli_rejects_unknown_or_multiple_mirrors(self):
        for args in (('unknown',), ('Titanmain', 'missionmain')):
            with self.subTest(args=args):
                self.assertEqual(self.mirror(*args).returncode, 2)
        self.assertEqual(self.remote('missionmain'), self.mission_base)
        self.assertEqual(self.remote('Titanmain'), self.titan_base)
