#!/usr/bin/env python3
"""Fast-forward exactly one upstream mirror; report divergence and write failures."""
import argparse
import os
import subprocess

MIRRORS = {
    'Titanmain': 'https://github.com/Titan-Dynamics/TitanPlanner.git',
    'missionmain': 'https://github.com/ArduPilot/MissionPlanner.git',
}
UPSTREAM_REF = 'refs/heads/master'


def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()


def remote_sha(remote, ref):
    result = git('ls-remote', '--refs', remote, ref)
    return result.split()[0] if result else None


def requires_manual_workflow_sync(branch, old, target):
    """Leave workflow-bearing history for explicit maintenance, not a cron push."""
    if branch != 'missionmain' or os.environ.get('GITHUB_EVENT_NAME') != 'schedule':
        return False
    # Check the whole incoming history, including workflow changes later reverted.
    commits = f'{old}..{target}' if old else target
    return bool(git('log', '-1', '--full-history', '--format=%H', commits, '--', '.github/workflows/'))


def sync(branch):
    upstream = MIRRORS[branch]
    ref = 'refs/heads/' + branch
    current = remote_sha('origin', ref)
    advertised = remote_sha(upstream, UPSTREAM_REF)
    if advertised is None:
        raise RuntimeError(f'upstream {UPSTREAM_REF} is missing')
    if current == advertised:
        print(branch, current, 'already exact')
        return

    # The mirror advances the superproject ref; it does not fetch submodule objects.
    git('fetch', '--no-tags', '--no-recurse-submodules', upstream, UPSTREAM_REF)
    target = git('rev-parse', 'FETCH_HEAD')
    old = None
    if current:
        # Re-read the tip after fetching; the normal push also protects against a race later.
        git('fetch', '--no-tags', '--no-recurse-submodules', 'origin', ref)
        old = git('rev-parse', 'FETCH_HEAD')
        if old == target:
            print(branch, target, 'already exact')
            return
        ancestor = subprocess.run(['git', 'merge-base', '--is-ancestor', old, target], check=False)
        if ancestor.returncode == 1:
            raise RuntimeError(f'{old} -> {target} is not a fast-forward; no ref changed')
        ancestor.check_returncode()

    if requires_manual_workflow_sync(branch, old, target):
        message = (f'{branch}: manual workflow review required; '
                   f'exact mirror unchanged ({old or "not created"} -> {target})')
        print(f'::notice::{message}')
        if summary := os.environ.get('GITHUB_STEP_SUMMARY'):
            with open(summary, 'a', encoding='utf-8') as output:
                output.write(message + '\n')
        return

    git('push', 'origin', target + ':' + ref)
    if remote_sha('origin', ref) != target:
        raise RuntimeError(f'mirror changed concurrently after pushing {target}')
    print(branch, target, 'exact upstream commit')


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    # Older in-flight sync runs may still call the development helper without an argument.
    parser.add_argument('mirror', nargs='?', default='Titanmain', choices=tuple(MIRRORS))
    args = parser.parse_args(argv)
    try:
        sync(args.mirror)
    except (RuntimeError, subprocess.CalledProcessError) as exc:
        parser.exit(1, f'{args.mirror}: {exc}\n')


if __name__ == '__main__':
    main()
