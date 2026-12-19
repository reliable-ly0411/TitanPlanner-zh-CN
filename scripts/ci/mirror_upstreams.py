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
REPOSITORY = 'reliable-ly0411/TitanPlanner-zh-CN'


def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()


def remote_sha(remote, ref):
    result = git('ls-remote', '--refs', remote, ref)
    return result.split()[0] if result else None


def github_update(branch, target):
    # Both sources share this fork network. GitHub verifies ancestry atomically.
    # Only update an existing ref. Never check out or execute upstream code.
    subprocess.run([
        'gh', 'api', '--hostname', 'github.com', '--silent',
        f'repos/{REPOSITORY}/git/refs/heads/{branch}', '-X', 'PATCH',
        '-f', 'sha=' + target, '-F', 'force=false',
    ], check=True)


def sync(branch, github=False):
    upstream = MIRRORS[branch]
    ref = 'refs/heads/' + branch
    destination = f'https://github.com/{REPOSITORY}.git' if github else 'origin'
    current = remote_sha(destination, ref)
    target = remote_sha(upstream, UPSTREAM_REF)
    if target is None:
        raise RuntimeError(f'upstream {UPSTREAM_REF} is missing')
    if current != target:
        print(branch, current, '->', target, flush=True)
        if github:
            github_update(branch, target)
        else:
            git_update(upstream, ref, current, target)
        if remote_sha(destination, ref) != target:
            raise RuntimeError(f'{branch} did not match {target} after the update')
        if remote_sha(upstream, UPSTREAM_REF) != target:
            raise RuntimeError('upstream master moved during synchronization')
    result = 'already exact' if current == target else 'fast-forwarded'
    message = f'{branch} {result} at {target} ({upstream} master)'
    print(message)
    if summary := os.environ.get('GITHUB_STEP_SUMMARY'):
        with open(summary, 'a', encoding='utf-8') as output:
            print(message, file=output)


def git_update(upstream, ref, current, target):
    # The mirror advances the superproject ref; it does not fetch submodule objects.
    git('fetch', '--no-tags', '--no-recurse-submodules', upstream, UPSTREAM_REF)
    if git('rev-parse', 'FETCH_HEAD') != target:
        raise RuntimeError('upstream master moved before fetch')
    if current:
        # Re-read the tip after fetching; the normal push also protects against a race later.
        git('fetch', '--no-tags', '--no-recurse-submodules', 'origin', ref)
        old = git('rev-parse', 'FETCH_HEAD')
        if old == target:
            return
        ancestor = subprocess.run(['git', 'merge-base', '--is-ancestor', old, target], check=False)
        if ancestor.returncode == 1:
            raise RuntimeError(f'{old} -> {target} is not a fast-forward; no ref changed')
        ancestor.check_returncode()

    git('push', '--no-follow-tags', '--recurse-submodules=no', 'origin', target + ':' + ref)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    # Older in-flight sync runs may still call the development helper without an argument.
    parser.add_argument('mirror', nargs='?', default='Titanmain', choices=tuple(MIRRORS))
    parser.add_argument('--github', action='store_true',
                        help='update the official fork via the GitHub reference API')
    args = parser.parse_args(argv)
    try:
        sync(args.mirror, args.github)
    except (RuntimeError, OSError, subprocess.CalledProcessError) as exc:
        if args.github:
            print(f'::error::{args.mirror} sync failed. Check upstream ancestry and workflow write permissions.')
        parser.exit(1, f'{args.mirror}: {exc}\n')


if __name__ == '__main__':
    main()
