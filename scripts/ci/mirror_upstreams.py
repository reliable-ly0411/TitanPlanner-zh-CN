#!/usr/bin/env python3
"""Fast-forward exactly one upstream mirror; report divergence and write failures."""
import argparse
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
