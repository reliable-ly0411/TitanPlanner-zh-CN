#!/usr/bin/env python3
"""Report version-scoped parameter description evidence without changing catalogs."""
import argparse
from collections import Counter, defaultdict
import gzip
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

from audit_parameter_coverage import audit
from build_parameter_catalog import (ROOT, equivalent_record, record_fingerprint, record_signature,
                                     records_by_key, sha)

PARAMETERS = ROOT / 'localization/parameters'
AP_MINIMUM = (4, 4, 0)
PX4_MINIMUM = (1, 14, 0)
VERSION = re.compile(r'(?:v)?(\d+)\.(\d+)\.(\d+)')


def stable_version(value):
    match = VERSION.fullmatch(value or '')
    return tuple(map(int, match.groups())) if match else None


def xml_releases(path):
    """Drop each parsed release from its parent before reading the next large release."""
    opener = gzip.open if path.suffix == '.gz' else open
    with opener(path, 'rb') as source:
        events = ET.iterparse(source, events=('start', 'end'))
        _, root = next(events)
        for event, node in events:
            if event == 'end' and node.tag == 'release':
                yield node
                root.remove(node)


def notes_by_scope(path):
    notes = defaultdict(list)
    with path.open('rb') as source:
        events = ET.iterparse(source, events=('start', 'end'))
        _, root = next(events)
        occupied = set()
        for event, node in events:
            if event != 'end' or node.tag != 'translation':
                continue
            note = node.attrib.copy()
            if note['field'] == 'Description':
                note['english'] = node.findtext('english')
                if not (node.findtext('chinese') or '').strip():
                    raise ValueError('Empty Chinese description for ' + note['parameter'])
                note['versions'] = note['versions'].split(',')
                for version in note['versions']:
                    scope = note['family'], version
                    identity = (*scope, note['parameter'])
                    if identity in occupied:
                        raise ValueError(f'Duplicate description identity: {identity}')
                    occupied.add(identity)
                    notes[scope].append(note)
            root.remove(node)
    return notes


def common_keys(release, records):
    """Validate shared prose without counting an ambiguous key once per definition."""
    keys = set()
    for note in release.findall('note'):
        key = note.attrib['name']
        rows = records.get(key, ())
        signatures = sorted({record_signature(p) for _, _, p in rows})
        texts = dict.fromkeys(p.get('documentation', '') for _, _, p in rows)
        if (key in keys or len(rows) != 2 or len(signatures) != 2 or not (note.text or '').strip()
                or any(s != 'libraries' or g != note.get('group') for s, g, _ in rows)
                or sha('\x1d'.join(signatures)) != note.get('fingerprint')
                or sha('\n\n'.join(texts)) != note.get('englishSha256')):
            raise ValueError(f'Unverified common description: {key}')
        keys.add(key)
    return keys


def common_by_build(path, scope):
    result = {}
    if path is not None:
        for r in xml_releases(path):
            if r.attrib['scope'] != scope:
                continue
            key = tuple(r.attrib[k] for k in ('family', 'version', 'git', 'source', 'ft'))
            if key in result:
                raise ValueError(f'Duplicate common description build: {key}')
            result[key] = r
    return result


def ap_report(sources_path, catalog_path, pdef_dir=None, common_path=None):
    registry = json.loads(sources_path.read_text(encoding='utf-8'))['releases']
    notes = notes_by_scope(catalog_path)
    common = common_by_build(common_path, 'formal')
    shared = {}
    if common:
        for r in xml_releases(catalog_path.with_name('official-first-batch.xml.gz')):
            key = tuple(r.attrib[k] for k in ('family', 'version', 'gitSha', 'sourceSha256')) + ('',)
            if key in common:
                note_set = common.pop(key)
                shared[key] = note_set, common_keys(note_set, records_by_key(r.find('paramfile')))
        if common:
            raise ValueError('Common descriptions lack a matching AP bundle')
    seen = set()
    results = []
    for source in registry:
        scope = source['family'], source['version']
        if scope in seen:
            raise ValueError(f'Duplicate AP release: {scope}')
        seen.add(scope)
        parsed = stable_version(scope[1])
        if not parsed or parsed < AP_MINIMUM:
            continue
        note_set, extra = shared.pop((*scope, source['gitSha'], source['sourceSha256'], ''), (None, set()))
        if extra.intersection(note['parameter'] for note in notes[scope]):
            raise ValueError(f'Duplicate common and single descriptions: {scope}')
        row = dict(family=scope[0], version=scope[1], commit=source['gitSha'],
                   embedded_chinese_descriptions=len(notes[scope]) + len(extra),
                   common_descriptions=len(extra), official_unique_keys=None,
                   source_checked=False, source_sha256=source['sourceSha256'])
        lookup = pdef_dir / f'{scope[0]}-{scope[1]}.xml' if pdef_dir else None
        if lookup and lookup.is_file():
            raw = lookup.read_bytes()
            summary = audit(raw, *scope, source, notes[scope])
            if extra:
                common_keys(note_set, records_by_key(ET.fromstring(raw)))
            row.update(official_unique_keys=summary['official_parameter_keys'],
                       source_verified_chinese=summary['exact_descriptions'] + len(extra),
                       source_not_localized=summary['not_localized'] - len(extra),
                       source_conflicting_keys=summary['conflicting_record_keys'],
                       source_checked=True)
        results.append(row)
    if shared:
        raise ValueError('Common descriptions lack a matching registry entry')
    unknown_scopes = set(notes) - seen
    if unknown_scopes:
        raise ValueError(f'Descriptions lack a registered AP release: {sorted(unknown_scopes)}')
    return results


def px4_report(path):
    versions = defaultdict(Counter)
    seen = set()
    excluded_versions = Counter()
    for release in xml_releases(path):
        tag = release.get('tag', '')
        version = stable_version(tag)
        if not version or version < PX4_MINIMUM:
            excluded_versions[tag] += 1
            continue
        code = int(release.attrib['versionCode'])
        encoded = tuple((code >> shift) & 0xFF for shift in (24, 16, 8))
        if code & 0xFF != 0xFF or encoded != version:
            raise ValueError(f'PX4 formal tag has inconsistent encoded identity: {tag}')
        identity = tuple(release.get(k, '') for k in
                         ('versionCode', 'git', 'vendorId', 'productId', 'boardVersion',
                          'generalCrc', 'parameterCrc', 'target'))
        if not identity[-1] or identity in seen:
            raise ValueError(f'Duplicate or missing PX4 package identity: {identity}')
        seen.add(identity)
        rows = release.findall('param')
        names = {row.get('name') for row in rows}
        if None in names or len(names) != len(rows):
            raise ValueError(f'Duplicate or missing PX4 record names: {identity}')
        counts = versions[tag]
        counts['registered_catalog_identities'] += 1
        counts['catalog_rows'] += len(rows)
        counts['catalog_chinese_descriptions'] += sum(
            bool((row.findtext('chinese') or '').strip()) for row in rows)
    return dict(versions={tag: dict(counts) for tag, counts in sorted(versions.items())},
                official_package_denominator=None, excluded_catalog_versions=dict(excluded_versions))


def simulator_report(path, common_path=None):
    common = common_by_build(common_path, 'simulator')
    results = []
    seen = set()
    for release in xml_releases(path):
        family, version, commit = (release.attrib[k] for k in ('family', 'version', 'gitSha'))
        parsed = stable_version(version)
        if not parsed or parsed < AP_MINIMUM:
            continue
        identity = family, version, int(release.attrib['firmwareType']), commit
        if identity in seen:
            raise ValueError(f'Duplicate simulator build: {identity}')
        seen.add(identity)
        records = records_by_key(release.find('paramfile'))
        shared = common.pop((family, version, commit, release.get('sourceSha256'), str(identity[2])), None)
        covered = common_keys(shared, records) if shared is not None else set()
        count = len(covered)
        for note in release.findall('parameterTranslations/translation'):
            key = note.attrib['parameter']
            original = equivalent_record(records.get(key, ()))
            if (key in covered or original is None or note.get('field') != 'Description'
                    or note.get('family') != family or note.get('versions') != version
                    or note.get('englishSha256') != sha(note.findtext('english') or '')
                    or not (note.findtext('chinese') or '').strip()
                    or original[2].get('documentation') != note.findtext('english')
                    or record_fingerprint(original[2]) != note.get('recordSha256')):
                raise ValueError(f'Unverified simulator description: {identity}, {key}')
            covered.add(key)
        results.append(dict(family=family, version=version, commit=commit, firmware_type=identity[2],
                            embedded_unique_keys=len(records), chinese_descriptions=len(covered),
                            common_descriptions=count, untouched_keys=len(records)-len(covered),
                            ambiguous_keys=sum(equivalent_record(r) is None for r in records.values())))
    if common:
        raise ValueError('Common descriptions lack a matching simulator build')
    return results


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--ap-source-dir', type=Path,
                        help='Local registry-pinned complete PDEFs named FAMILY-VERSION.xml')
    args = parser.parse_args()
    common = PARAMETERS / 'common-descriptions.zh-CN.xml'
    report = dict(
        ap=dict(registered_releases=ap_report(PARAMETERS / 'sources.json', PARAMETERS / 'zh-CN.xml',
                                              args.ap_source_dir, common), total_official_build_denominator=None),
        px4=px4_report(PARAMETERS / 'px4-sd-logging.zh-CN.xml.gz'),
        mp_simulator=dict(embedded_builds=simulator_report(PARAMETERS / 'simulator-first-batch.xml', common),
                          total_mp_published_build_denominator=None),
    )
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
