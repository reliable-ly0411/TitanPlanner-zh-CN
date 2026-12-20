#!/usr/bin/env python3
"""Publish only an accepted Windows artifact from the development line."""
import hashlib
import io
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import zipfile

from evidence import api, archive, artifacts
from receipt import validate_run, verify

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'scripts/ci'))
from release_artifacts import artifact_names, verify_manifest

REPO = 'reliable-ly0411/TitanPlanner-zh-CN'
BRANCH = 'zh-CN-dev'
UPSTREAM_FIRST = 'integration/upstream-first'
REF = 'refs/heads/' + BRANCH
WORKFLOW = '.github/workflows/main.yml'
PROMOTION = REPO + '/.github/workflows/promote-release.yml@' + REF
PACKAGE_NAMES = artifact_names('0' * 40, '0.0.0')
METADATA_NAMES = ['SHA256SUMS', 'build-info.json']
WINDOWS_ARTIFACT = {*PACKAGE_NAMES, *METADATA_NAMES, 'provenance.json'}


def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()


def tag_target(tag):
    ref = 'refs/tags/' + tag
    refs = {name: sha for sha, name in (line.split() for line in
            git('ls-remote', 'origin', ref, ref + '^{}').splitlines())}
    return refs.get(ref + '^{}', refs.get(ref))


def verified_candidate(run_id, sha, accepted, root, branch=BRANCH):
    if not re.fullmatch(r'[0-9]+', run_id):
        raise ValueError('Numeric candidate run ID required')
    if not re.fullmatch(r'[0-9a-f]{64}:[0-9a-f]{64}', accepted):
        raise ValueError('Enter the accepted ZIP and MSI SHA-256 values as zip:msi')
    run = api(f'repos/{REPO}/actions/runs/{run_id}')
    validate_run(run, REPO, sha, branch, WORKFLOW)
    if str(run['id']) != run_id or git('rev-parse', 'HEAD') != sha:
        raise ValueError('Requested run or checked-out source does not match')
    git('fetch', '--no-tags', 'origin', 'refs/heads/' + branch)
    try:
        git('merge-base', '--is-ancestor', sha, 'FETCH_HEAD')
    except subprocess.CalledProcessError as exc:
        raise ValueError('Candidate is not in the development branch history') from exc
    jobs = api(f'repos/{REPO}/actions/runs/{run_id}/attempts/{run["run_attempt"]}/jobs?per_page=100')
    if (jobs['total_count'] != len(jobs['jobs']) or
            not {'validate', 'windows'} <= {job['name'] for job in jobs['jobs']
                                           if job['conclusion'] == 'success'}):
        raise ValueError('Complete localization and Windows/GUI/MSI test evidence is required')
    records = [item for item in artifacts(REPO, run_id) if item['name'] == 'windows-release']
    if len(records) != 1:
        raise ValueError('Expected one original windows-release artifact')
    with zipfile.ZipFile(io.BytesIO(archive(REPO, records[0]))) as original:
        # Consume only the expected flat, unique files from the verified archive.
        if len(original.namelist()) != len(WINDOWS_ARTIFACT) or set(original.namelist()) != WINDOWS_ARTIFACT:
            raise ValueError('Unexpected Windows artifact paths')
        original.extractall(root)
    receipt = verify(root, run, sha, 'windows')
    packages = verify_manifest(root, sha)
    if [p.name for p in packages] != PACKAGE_NAMES:
        raise ValueError('Expected the current Windows ZIP and MSI names')
    if ':'.join(receipt['files'][name]['sha256'] for name in PACKAGE_NAMES) != accepted:
        raise ValueError('ZIP or MSI does not match the desktop-tested candidate')
    return json.loads((root / 'build-info.json').read_text(encoding='utf-8'))['version']


def development_tag(version, sha, branch):
    if branch == BRANCH:
        return f'v{version}-zh2-dev-{sha[:12]}'
    if branch != UPSTREAM_FIRST:
        raise ValueError('Unsupported development line')
    # Read from the checked-out candidate, not a later workflow revision.
    label = Path('docs/releases/upstream-first-version.txt').read_text(encoding='ascii').strip()
    if not re.fullmatch(re.escape(version) + r'-zh2-dev-upstream\.[1-9][0-9]*', label):
        raise ValueError('Invalid upstream-first prerelease version for this package')
    return 'v' + label


def publish(run_id, sha, version, root, branch=BRANCH):
    tag = development_tag(version, sha, branch)
    target = tag_target(tag)
    if target is not None:
        if target != sha:
            raise ValueError('Existing development tag points to another commit')
        existing = api(f'repos/{REPO}/releases/tags/{tag}')
        local = {name: (root / name).read_bytes() for name in PACKAGE_NAMES + METADATA_NAMES}
        remote = {entry['name']: (entry['digest'], entry['size']) for entry in existing['assets']}
        if (existing['draft'] or not existing['prerelease']
                or remote != {name: ('sha256:' + hashlib.sha256(data).hexdigest(), len(data))
                              for name, data in local.items()}):
            raise ValueError('Existing development release differs; refusing to replace it')
        print('Existing immutable development prerelease: ' + existing['html_url'])
        return
    upstream_body = Path('docs/releases/upstream-sync.md').read_text(encoding='utf-8')
    if not upstream_body.strip():
        raise ValueError('Reviewed upstream release notes are required')
    notes = root / 'release-notes.md'
    notes.write_text(
        f'**{tag}** 来自 `{branch}`，是 Windows 开发预发布。程序版本为 {version}。\n\n'
        '- 含两套简体中文界面、安装版 MSI 和便携版 ZIP。解压完整 ZIP 后启动 MissionPlanner.exe。\n'
        '- 使用通过 Windows CI 与桌面验收的原包。程序未签名，未连接实体飞控。\n'
        '- 附件可用 SHA256SUMS 核对。\n\n'
        f'构建提交：`{sha}` · [原始构建](https://github.com/{REPO}/actions/runs/{run_id})\n\n'
        + upstream_body, encoding='utf-8')
    subprocess.run(['gh', 'release', 'create', tag,
                    *(str(root / name) for name in PACKAGE_NAMES + METADATA_NAMES),
                    '--repo', REPO, '--target', sha,
                    '--title', f'TitanPlanner-zh-CN {tag}（开发预发布 · {sha[:12]}）',
                    '--prerelease', '--latest=false', '--notes-file', str(notes)], check=True)
    if tag_target(tag) != sha:
        raise ValueError('Published development tag does not match the candidate')


def main():
    ref = os.environ.get('GITHUB_REF')
    branches = {REF: BRANCH, 'refs/heads/' + UPSTREAM_FIRST: UPSTREAM_FIRST}
    if (ref not in branches or os.environ.get('GITHUB_REPOSITORY') != REPO
            or os.environ.get('GITHUB_WORKFLOW_REF') != REPO + '/.github/workflows/promote-release.yml@' + ref
            or os.environ.get('GITHUB_EVENT_NAME') != 'workflow_dispatch'):
        raise ValueError('Development publication is restricted to its manual workflow on the candidate line')
    branch = branches[ref]
    run_id = os.environ['CANDIDATE_RUN_ID']
    sha = os.environ['SOURCE_SHA']
    with tempfile.TemporaryDirectory(prefix='titan-dev-release-') as directory:
        root = Path(directory)
        version = verified_candidate(run_id, sha, os.environ['DESKTOP_PACKAGE_HASHES'], root, branch)
        publish(run_id, sha, version, root, branch)


if __name__ == '__main__':
    main()
