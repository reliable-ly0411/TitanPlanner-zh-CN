#!/usr/bin/env python3
"""Fast-forward exactly one upstream mirror; report divergence and write failures."""
import argparse
import os
import subprocess
from pathlib import Path
import shlex
import tempfile

MIRRORS = {
    'Titanmain': 'https://github.com/Titan-Dynamics/TitanPlanner.git',
    'missionmain': 'https://github.com/ArduPilot/MissionPlanner.git',
}
UPSTREAM_REF = 'refs/heads/master'
REPOSITORY = 'reliable-ly0411/TitanPlanner-zh-CN'


def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()


def remote_sha(remote, ref, *options):
    result = git(*options, 'ls-remote', '--refs', remote, ref)
    return result.split()[0] if result else None


# Public GitHub Ed25519 host key from docs.github.com/authentication.
HOST_KEY = ("github.com ssh-ed25519 "
            "AAAAC3NzaC1lZDI1NTE5AAAAIOMqqnkVzrm0SdG6UOoqKLsabgH5C9okWi0dh2l9GKJl")


def deploy(branch, target, key, *, verify_only=False):
    """Use a dedicated SSH identity only with this fork, never with upstream."""
    if not key:
        raise RuntimeError('missing upstream-mirrors deployment key')
    ref = 'refs/heads/' + branch
    url = f'git@github.com:{REPOSITORY}.git'
    with tempfile.TemporaryDirectory() as tmp:
        identity = Path(tmp) / 'id'
        hosts = Path(tmp) / 'known_hosts'
        identity.touch(mode=0o600)
        identity.write_text(key.rstrip() + '\n')
        hosts.write_text(HOST_KEY + '\n')
        ssh = shlex.join(['ssh', '-F', '/dev/null', '-i', str(identity),
                          '-o', 'IdentitiesOnly=yes', '-o', 'BatchMode=yes',
                          '-o', 'StrictHostKeyChecking=yes', '-o', 'ConnectTimeout=15',
                          '-o', 'UserKnownHostsFile=' + str(hosts)])
        destination = ['-c', 'core.sshCommand=' + ssh]
        if verify_only:
            if remote_sha(url, ref, *destination) != target:
                raise RuntimeError('SSH readback did not match upstream')
            print(branch, 'deploy key verified via SSH')
            return
        # Do not check out a single file from upstream. Use an isolated bare
        # repository and fetch only git objects, without tags or submodules.
        git('init', '--bare', '--quiet', tmp + '/sync.git')
        bare = ['-C', tmp + '/sync.git']
        git(*bare, 'remote', 'add', 'upstream', MIRRORS[branch])
        git(*bare, 'fetch', '--filter=blob:none', '--no-tags', '--no-recurse-submodules',
            'upstream', UPSTREAM_REF)
        if git(*bare, 'rev-parse', 'FETCH_HEAD') != target:
            raise RuntimeError('upstream moved before SSH push')
        git(*bare, *destination, 'push', '--no-follow-tags', '--recurse-submodules=no',
            url, target + ':' + ref)


def github_update(branch, target, key):
    # Both sources share this fork network. GitHub verifies ancestry atomically.
    # Only update an existing ref. Never check out or execute upstream code.
    result = subprocess.run([
        'gh', 'api', '--hostname', 'github.com', '--silent',
        f'repos/{REPOSITORY}/git/refs/heads/{branch}', '-X', 'PATCH',
        '-f', 'sha=' + target, '-F', 'force=false',
    ], stderr=subprocess.PIPE, text=True)
    if result.returncode:
        reason = result.stderr.lower()
        if key and ('refusing to allow' in reason and 'workflow' in reason or
                    'resource not accessible by integration' in reason and '403' in reason):
            print(branch, 'API permission denied, attempting the same fast-forward via SSH')
            deploy(branch, target, key)
        else:
            raise RuntimeError(result.stderr.strip() or 'GitHub reference update failed')


def sync(branch, github=False):
    # Strip the secret from the environment before spawning any child.
    key = os.environ.pop('UPSTREAM_MIRROR_DEPLOY_KEY', '')
    upstream = MIRRORS[branch]
    ref = 'refs/heads/' + branch
    destination = f'https://github.com/{REPOSITORY}.git' if github else 'origin'
    current = remote_sha(destination, ref)
    target = remote_sha(upstream, UPSTREAM_REF)
    if target is None:
        raise RuntimeError(f'upstream {UPSTREAM_REF} is missing')
    if current == target and github and os.environ.get('GITHUB_EVENT_NAME') == 'workflow_dispatch':
        deploy(branch, target, key, verify_only=True)
    if current != target:
        print(branch, current, '->', target, flush=True)
        if github:
            github_update(branch, target, key)
        else:
            git_update(upstream, ref, current, target)
        if remote_sha(destination, ref) != target:
            raise RuntimeError(f'{branch} did not match {target} after the update')
        latest = remote_sha(upstream, UPSTREAM_REF)
        if latest != target:
            # Only a confirmed forward move after successful readback can wait.
            if not latest:
                raise RuntimeError('upstream master disappeared during synchronization')
            if github:
                project = upstream.removeprefix('https://github.com/').removesuffix('.git')
                status = subprocess.check_output([
                    'gh', 'api', f'repos/{project}/compare/{target}...{latest}?per_page=1',
                    '--jq', '.status'], text=True).strip()
                forward = status == 'ahead'
            else:
                git('fetch', '--no-tags', '--no-recurse-submodules', upstream, UPSTREAM_REF)
                forward = (git('rev-parse', 'FETCH_HEAD') == latest and
                           subprocess.run(['git', 'merge-base', '--is-ancestor', target, latest]).returncode == 0)
            if not forward:
                raise RuntimeError('upstream history changed during synchronization')
            print(f'::warning::{branch} verified at {target}; upstream advanced to {latest}. '
                  'The next sync will pick it up.')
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
