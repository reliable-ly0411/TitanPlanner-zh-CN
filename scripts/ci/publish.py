#!/usr/bin/env python3
"""Present the verified Windows pair without changing branches or historical releases."""
from datetime import datetime, timedelta, timezone
import hashlib
import json
import os
import sys
from pathlib import Path
import re
import subprocess

from release_artifacts import (DISTRIBUTION_FILE, UPSTREAM_FIRST, artifact_names, release_tag,
                               upstream_metadata, upstream_number, validate_version)
from upstream import git

REPO = 'reliable-ly0411/TitanPlanner-zh-CN'
STABLE = ('zh-CN', 'master')
DEVELOPMENT = ('zh-CN-dev', UPSTREAM_FIRST)
CHANNELS = {
    'zh-CN': '测试预发布（稳定维护线）',
    'master': '测试预发布（稳定维护线）',
    'zh-CN-dev': '开发预发布（常规开发线）',
    UPSTREAM_FIRST: '开发预发布（上游优先）',
}
BEIJING = timezone(timedelta(hours=8))
# First adoption counts nine published Windows pairs, including unnumbered titles.
# Preserve the high-water mark here before withdrawing a highest-numbered release.
RESERVED = {'1.3.83': 9}


def development_tag(version, sha, branch, metadata=None):
    if branch not in DEVELOPMENT:
        raise ValueError('Unsupported development line')
    artifact_names(sha, version)
    if branch == UPSTREAM_FIRST:
        if not metadata:
            raise ValueError('Upstream-first distribution metadata required')
        return 'v' + metadata['distribution_version']
    return f'v{version}-zh2-dev-{sha[:12]}'


def tag_target(tag):
    ref = 'refs/tags/' + tag
    refs = {name: sha for sha, name in (line.split() for line in
            git('ls-remote', 'origin', ref, ref + '^{}').splitlines())}
    return refs.get(ref + '^{}', refs.get(ref))


def check_upstream_order(tag, releases):
    # Include tags without a Release and published versions whose tag disappeared.
    refs = git('ls-remote', '--tags', '--refs', 'origin', 'refs/tags/v*-zh2-dev-upstream.*')
    used = [line.split('refs/tags/')[-1] for line in refs.splitlines()]
    used.extend(r['tag_name'] for r in releases if not r['draft'] and r['published_at'])
    proposed = upstream_number(tag[1:])
    for previous in used:
        if previous.startswith('v'):
            current = upstream_number(previous[1:].split('+')[0])
            if current and current >= proposed:
                raise ValueError('Distribution version must increase beyond ' + previous)


def next_revision(version, releases):
    pattern = re.compile(rf'v{re.escape(validate_version(version))}-zh2-(?:dev-)?[0-9a-f]{{12}}')
    ids = set()
    maximum = RESERVED.get(version, 0)
    for release in releases:
        tag, name = release['tag_name'], release['name'] or ''
        ordered = (tag.startswith('v') and upstream_number(tag[1:]) and
                   name.startswith(f'TitanPlanner 中文版 v{version} · '))
        if release['draft'] or not release['published_at'] or not (pattern.fullmatch(tag) or ordered):
            continue
        ids.add(release['id'])
        match = re.search(r' · R([1-9][0-9]*)$', name)
        if match:
            maximum = max(maximum, int(match[1]))
    return max(len(ids), maximum) + 1


def title(version, branch, revision, when):
    local = when.astimezone(BEIJING)
    return f'TitanPlanner 中文版 v{version} · {local:%Y-%m-%d %H:%M} · {CHANNELS[branch]} · R{revision}'


def release_header(run_id, sha, version, branch, tag):
    # receipt.verify requires the build workflow SHA to equal the tested source.
    url = f'https://github.com/{REPO}'
    distribution = f' · 衍生预发布 {tag[1:]}' if branch == UPSTREAM_FIRST else ''
    return f"""- 程序版本 {version}{distribution} · {CHANNELS[branch]} · Windows x64
- 来源 `{branch}` · 标签 `{tag}` · [源码 `{sha}`]({url}/commit/{sha})
- [原始构建]({url}/actions/runs/{run_id}) · 工作流提交 `{sha}`"""


def source_sections(body):
    sections = re.split(r'^#{1,2} 上游发行说明[ \t]*$', body, maxsplit=1, flags=re.M)
    if len(sections) != 2 or not all(part.strip() for part in sections):
        raise ValueError('Reviewed local changes and full upstream release notes are required')
    local, upstream = sections
    # Accept the repository template and the original introductions on all
    # three lines. Never copy a page title or historical acceptance section.
    headings = list(re.finditer(r'^(#{1,3})[ \t]+(.+?) *$', local, re.M))
    changes = []
    for i, heading in enumerate(headings):
        if heading[2] not in ('本版变化', '这次更新了什么', '本次同步与汉化差异', '本仓 Windows 预发布改动'):
            continue
        end = headings[i + 1].start() if i + 1 < len(headings) else len(local)
        section = local[heading.end():end].strip()
        if section:
            changes.append(section)
    if not headings:
        changes.append(local.strip())
    if not changes:
        raise ValueError('Missing reviewed changes before upstream release notes')
    return '\n\n'.join(changes), upstream.strip('\n')


def notes_text(run_id, sha, version, branch, tag, root, metadata=None):
    # Read the committed blob, never follow symlinks or use the policy checkout.
    changes, upstream = source_sections(git('show', f'{sha}:docs/releases/upstream-sync.md'))
    info = json.loads((root / 'build-info.json').read_text(encoding='utf-8'))
    compatibility = issues = ''
    if metadata:
        compatibility = '\n- ' + metadata['compatibility']
        issues = ''.join('\n- ' + issue for issue in metadata['known_issues'])
    sums = '\n'.join(f"- {e['name']} · {e['size']} 字节 · SHA-256 `{e['sha256']}`"
                     for e in reversed(info['artifacts']))
    return f"""本版提供原版简中和增强简中两套 Windows 界面，可选择安装版或便携版。

{release_header(run_id, sha, version, branch, tag)}

## 本版变化
{changes}

## 安装与兼容
- MSI 适用于 64 位 Windows 和 .NET Framework 4.7.2 或更新版本，按当前用户安装。
- 将 ZIP 完整解压到新目录，运行 MissionPlanner.exe。选择「中文(简体)2」并重启可使用增强汉化。{compatibility}

## 已知问题
程序未签名。离线检查不涵盖实体设备和全部外部服务。{issues}

## 验证范围
中文资源和 Windows 检查的详细结果见[原始构建记录](https://github.com/{REPO}/actions/runs/{run_id})。

## 下载校验
用同一发布的 SHA256SUMS 核对下载文件。构建信息见 build-info.json。
{sums}

## 上游发行说明
{upstream}
"""


def api(path, *options):
    return json.loads(subprocess.check_output(['gh', 'api', f'repos/{REPO}/releases/{path}', *options],
                                              text=True))


def check_release(tag, sha, paths, header):
    if tag_target(tag) != sha:
        raise ValueError('Release tag points to another commit')
    release = api('tags/' + tag)
    if upstream_number(tag[1:]) and release.get('tag_name') != tag:
        raise ValueError('Release tag differs from verified version')
    assets = {item['name']: (item['digest'], item['size']) for item in release['assets']}
    expected = {path.name: ('sha256:' + hashlib.sha256(path.read_bytes()).hexdigest(),
                            path.stat().st_size) for path in paths}
    if (release['draft'] or not release['prerelease'] or len(release['assets']) != len(paths)
            or assets != expected):
        raise ValueError('Existing release differs; refusing to replace it')
    # Only the generated metadata block counts. The upstream text may itself
    # contain links to other builds, or even a copy of an older release.
    intro = (release.get('body') or '').replace('\r\n', '\n').partition('\n## 本版变化')[0]
    if intro.strip().split('\n\n')[1:] != [header]:
        raise ValueError('Release source, channel or build metadata differs; review manually')
    if api('latest')['id'] == release['id']:
        raise ValueError('Prerelease is marked Latest; review manually')
    return release


def check_title(release, version, branch):
    match = re.search(r' · R([1-9][0-9]*)$', release.get('name') or '')
    if not match or not release.get('published_at'):
        raise ValueError('Missing current title format or publication time; review manually')
    actual = title(version, branch, int(match[1]), datetime.fromisoformat(release['published_at']))
    if release['name'] != actual:
        raise ValueError('Release title differs from its publication time or channel; review manually')


def publish(run_id, sha, version, root, branch):
    metadata = None
    if branch == UPSTREAM_FIRST:
        metadata = upstream_metadata(git('show', f'{sha}:{DISTRIBUTION_FILE}'))
        info = json.loads((root / 'build-info.json').read_text(encoding='utf-8'))
        if info.get('distribution_version') != metadata['distribution_version']:
            raise ValueError('Distribution metadata differs from tested source')
    tag = release_tag(sha, version) if branch in STABLE else development_tag(version, sha, branch, metadata)
    paths = [root / name for name in artifact_names(sha, version) + ['SHA256SUMS', 'build-info.json']]
    header = release_header(run_id, sha, version, branch, tag)
    if tag_target(tag) is not None:
        existing = check_release(tag, sha, paths, header)
        check_title(existing, version, branch)
        print('Existing immutable prerelease: ' + existing['html_url'])
        return
    notes = root / 'release-notes.md'
    notes.write_text(notes_text(run_id, sha, version, branch, tag, root, metadata), encoding='utf-8')
    pages = json.loads(subprocess.check_output(
        ['gh', 'api', '--paginate', '--slurp', f'repos/{REPO}/releases?per_page=100'], text=True))
    releases = [item for page in pages for item in page]
    if branch == UPSTREAM_FIRST:
        check_upstream_order(tag, releases)
    revision = next_revision(version, releases)
    planned = title(version, branch, revision, datetime.now(BEIJING))
    subprocess.run(['gh', 'release', 'create', tag, *map(str, paths),
                    '--repo', REPO, '--target', sha, '--title', planned,
                    '--prerelease', '--latest=false', '--notes-file', str(notes)], check=True)
    created = check_release(tag, sha, paths, header)
    actual = title(version, branch, revision, datetime.fromisoformat(created['published_at']))
    if created['name'] != planned:
        raise ValueError('New release title changed concurrently; review it manually')
    if actual != planned:
        # Calibrate only this newly created release. Existing tags returned above.
        updated = api(str(created['id']), '-X', 'PATCH', '-f', 'name=' + actual)
        if updated['name'] != actual:
            raise ValueError('Check the publication time against the new release title')


if __name__ == '__main__':
    # Compatibility entry point for the stable workflow. Reuse the same gates
    # and original archive even if a stale release/ directory is present.
    source = os.environ['SOURCE_SHA']
    if os.environ.get('BUILD_SHA', source) != source or os.environ.get('BASE_SHA', source) != source:
        raise ValueError('Publication cannot move a branch or substitute a different source')
    policy = Path(__file__).resolve().parents[2] / '.github/release_policy/promote.py'
    subprocess.run([sys.executable, str(policy)], check=True)
