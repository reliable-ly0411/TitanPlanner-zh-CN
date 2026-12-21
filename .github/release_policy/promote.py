#!/usr/bin/env python3
"""Publish verified Windows artifacts from the selected manual workflow."""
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
from release_artifacts import artifact_names, verify_manifest, application_version
from publish import publish, REPO, STABLE, DEVELOPMENT

BRANCH, UPSTREAM_FIRST = DEVELOPMENT
REF = 'refs/heads/' + BRANCH
WORKFLOW = '.github/workflows/main.yml'
PACKAGE_NAMES = artifact_names('0' * 40, '0.0.0')
METADATA_NAMES = ['SHA256SUMS', 'build-info.json']
WINDOWS_ARTIFACT = {*PACKAGE_NAMES, *METADATA_NAMES, 'provenance.json'}


def git(*args):
    return subprocess.check_output(['git', *args], text=True).strip()


def verified_candidate(run_id, sha, accepted, root, branch=BRANCH):
    if not re.fullmatch(r'[0-9]+', run_id):
        raise ValueError('Numeric candidate run ID required')
    if branch not in STABLE + DEVELOPMENT:
        raise ValueError('Unsupported publication line')
    if branch in DEVELOPMENT and not re.fullmatch(r'[0-9a-f]{64}:[0-9a-f]{64}', accepted):
        raise ValueError('Enter the accepted ZIP and MSI SHA-256 values as zip:msi')
    run = api(f'repos/{REPO}/actions/runs/{run_id}')
    validate_run(run, REPO, sha, branch, WORKFLOW)
    if str(run['id']) != run_id or git('rev-parse', 'HEAD') != sha:
        raise ValueError('Requested run or checked-out source does not match')
    git('fetch', '--no-tags', 'origin', 'refs/heads/' + branch)
    try:
        git('merge-base', '--is-ancestor', sha, 'FETCH_HEAD')
    except subprocess.CalledProcessError as exc:
        raise ValueError('Candidate is not in the publication branch history') from exc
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
    if branch in DEVELOPMENT and ':'.join(receipt['files'][name]['sha256'] for name in PACKAGE_NAMES) != accepted:
        raise ValueError('ZIP or MSI does not match the desktop-tested candidate')
    return json.loads((root / 'build-info.json').read_text(encoding='utf-8'))['version']


def promote(lines):
    ref = os.environ.get('GITHUB_REF')
    branches = {'refs/heads/' + branch: branch for branch in lines}
    if (ref not in branches or os.environ.get('GITHUB_REPOSITORY') != REPO
            or os.environ.get('GITHUB_WORKFLOW_REF') != REPO + '/.github/workflows/promote-release.yml@' + ref
            or os.environ.get('GITHUB_EVENT_NAME') != 'workflow_dispatch'):
        raise ValueError('Publication is restricted to the manual workflow on the candidate line')
    branch = branches[ref]
    run_id = os.environ['CANDIDATE_RUN_ID']
    sha = os.environ['SOURCE_SHA']
    with tempfile.TemporaryDirectory(prefix='titan-release-') as directory:
        root = Path(directory)
        version = verified_candidate(run_id, sha, os.environ.get('DESKTOP_PACKAGE_HASHES', ''), root, branch)
        if application_version(Path.cwd()) != version:
            raise ValueError('Tested source version differs from the original Windows package')
        publish(run_id, sha, version, root, branch)


if __name__ == '__main__':
    promote(STABLE)
