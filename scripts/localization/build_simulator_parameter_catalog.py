"""Compile reviewed parameter notes for complete PDEF generated from fixed simulation builds."""
import argparse
from collections import Counter, defaultdict
import hashlib
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('checkout', type=Path)
parser.add_argument('generation', type=Path)
parser.add_argument('output', type=Path)
args = parser.parse_args()
sys.path.insert(0, str(args.checkout/'scripts/localization'))
from build_parameter_catalog import (bundle_resource, equivalent_record, read_formal_bundle,
                                     record_fingerprint, records_by_key, sha)  # noqa: E402

published = {
    '7881f7523ec89641bd8b12da40573f7bf38ea9d1': ('4.7.3', 255),
    'fe7540b4117ba6d4a7e56a2fa1969888643f27c3': ('4.8.0', 0),
    '373b86e8b5bf4c7ea267c0d54dd0e1f74544a50a': ('4.8.0', 0),
}
params = args.checkout/'localization/parameters'
available = read_formal_bundle()
translations = ET.parse(params/'zh-CN.xml').getroot()
directory = {}
eligible = defaultdict(lambda: defaultdict(dict))
library_notes = defaultdict(set)
wording = json.loads((args.checkout/'localization/zh-Hans/simulator-parameter-description-review.json').read_text())
assert wording['schema'] == 1
reviewed_wording = {}
for item in wording['entries']:
    for target in item['targets']:
        identity = tuple(target[name] for name in ('commit','family','section','group','key','recordSha256'))
        assert identity not in reviewed_wording
        basis = 'unreviewed_documentation' if item.get('fromOfficialSource') else 'different_reviewed_translations'
        reviewed_wording[identity] = item['englishSha256'], item['chinese'], basis


numeral = re.compile(r'(?<!\w)[+-]?\d+(?:\.\d+)?(?!\w)')
reboot = re.compile(r'\b(?:reboot|restart|boot)\b|重启|重新启动|上电', re.IGNORECASE)
excluded = re.compile(r'\b(?:weapon|munition|bomb|attack|payload deployment|payload release)\b', re.IGNORECASE)
ranges = {'Range', 'Increment'}
choices = {'values', 'bitmask', 'Bitmask'}


def display_fields(record):
    fields = {name: tuple(f.text for f in record.findall('field') if f.get('name') == name)
              for name in {f.get('name') for f in record.findall('field')}}
    fields.update(('attr:' + k, v) for k, v in record.attrib.items())
    for section in ('values', 'bitmask'):
        fields[section] = tuple((x.get('code'), x.text) for x in record.findall('./' + section + '/*'))
    return fields


def description_changes(before, after, english, chinese):
    changed = {name for name in before.keys() | after.keys() if before.get(name) != after.get(name)}
    if not changed or changed - ranges - choices - {'RebootRequired'}:
        return None
    if changed & (ranges | choices) and (numeral.search(english) or re.search(r'\d', chinese)):
        return None
    if 'RebootRequired' in changed and (reboot.search(english) or reboot.search(chinese)):
        return None
    if changed & choices and re.search(r'\bfailsafe\b|\bwhat action\b|失效保护|失控保护', english + ' ' + chinese, re.IGNORECASE):
        return None
    # Adding or removing choices can leave a generic description intact. Keep a changed
    # label for an existing number under review, along with any cited choice label.
    for field in changed & {'values', 'bitmask'}:
        prior = dict(before[field])
        target = dict(after[field])
        if any(prior[code] != target[code] for code in prior.keys() & target.keys()):
            return None
        for label in (prior.get(code) or target.get(code) for code in prior.keys() ^ target.keys()):
            if label and re.search(r'(?<!\w)' + re.escape(label) + r'(?!\w)', english, re.IGNORECASE):
                return None
    return sorted(changed)


def find_note(family, key, section, group, digest, english, record):
    by_digest = eligible.get((family, key, section, group, english), {})
    exact = by_digest.get(digest, {})
    if len(exact) == 1:
        return 'exact_record', next(iter(exact)), []
    if exact:
        return 'different_reviewed_translations', None, []
    if group == 'Lua Script':
        return 'dynamic_lua_documentation', None, []
    if excluded.search(english):
        return 'outside_civil_scope', None, []
    if section == 'libraries':
        exact_shared = library_notes.get((key, group, digest, english), set())
        if len(exact_shared) == 1:
            return 'exact_common_library_record', next(iter(exact_shared)), []
        if exact_shared:
            return 'different_reviewed_translations', None, []

    target = display_fields(record)
    compatible = {}
    for donors in by_digest.values():
        for chinese, old in donors.items():
            changed = description_changes(old, target, english, chinese)
            if changed is not None:
                compatible.setdefault(chinese, set()).update(changed)
    if len(compatible) == 1:
        chinese, fields = next(iter(compatible.items()))
        return 'same_description_different_fields', chinese, sorted(fields)
    if compatible:
        return 'different_reviewed_translations', None, []
    return ('dependent_or_changed_fields' if by_digest else 'unreviewed_documentation'), None, []
for release in available:
    family, version = release.get('family'), release.get('version')
    if family not in ('Copter','Plane','Rover') or release.get('sourceKind'):
        continue
    directory[family, version] = records_by_key(release.find('paramfile'))

for note in translations:
    if note.get('field') != 'Description':
        continue
    family, key = note.get('family'), note.get('parameter')
    english, chinese = note.findtext('english'), note.findtext('chinese')
    for version in note.get('versions').split(','):
        definition = equivalent_record(directory.get((family, version), {}).get(key, ()))
        if definition is None:
            continue
        section, group, record = definition
        digest = record_fingerprint(record)
        assert digest == note.get('recordSha256') and sha(english) == note.get('englishSha256')
        assert record.get('documentation') == english
        eligible[family, key, section, group, english][digest].setdefault(chinese, display_fields(record))
        if section == 'libraries':
            library_notes[key, group, digest, english].add(chinese)

rows = json.loads(args.generation.read_text())
assert len(rows) == 9
output = ET.Element('releases')
report = []
keys = []
matched_wording = set()
for row in rows:
    assert row['status'] == 0
    commit, family = row['git'], row['vehicle']
    version, revision = published[commit]
    source = Path(row['outputFile']).read_bytes()
    assert hashlib.sha256(source).hexdigest() == row['sha256']
    paramfile = ET.fromstring(source)
    assert paramfile.tag == 'paramfile'
    firmware = paramfile.find('firmware')
    if revision == 0:
        assert firmware is not None and firmware.get('git_sha') == commit
    else:
        assert firmware is None
    release = ET.SubElement(output, 'release', family=family, version=version, firmwareType=str(revision),
                            gitSha=commit, sourceKind='simulator-from-source',
                            sourceUrl='https://github.com/ArduPilot/ardupilot/tree/'+commit,
                            sourceSha256=row['sha256'], inputClosureSha256=row['inputClosureSha256'])
    release.append(paramfile)
    # The pinned PDEF in this release already contains the exact English text.
    catalog = ET.SubElement(release, 'parameterTranslations', schemaVersion='1', locale='zh-CN',
                            license='GPL-3.0-or-later', englishSource='documentation')
    definitions = records_by_key(paramfile)
    statuses = Counter()
    lua_keys = 0
    for key, records in sorted(definitions.items()):
        scope = {'commit': commit, 'family': family, 'key': key}
        definition = equivalent_record(records)
        if definition is None:
            status = 'duplicate_definitions'
            statuses[status] += 1
            keys.append(dict(scope, status=status, definitions=[
                {'section': section, 'group': group, 'recordSha256': record_fingerprint(record)}
                for section, group, record in records]))
            continue
        section, group, record = definition
        lua_keys += group == 'Lua Script'
        english = record.get('documentation')
        digest = record_fingerprint(record)
        status, chinese, fields = find_note(family, key, section, group, digest, english, record) if english else (
            'missing_english', None, [])
        identity = commit, family, section, group, key, digest
        if identity in reviewed_wording:
            english_hash, reviewed_chinese, basis = reviewed_wording[identity]
            # The review is tied to this target record even if new official donors change its classification.
            assert status in {'exact_record', 'exact_common_library_record', 'same_description_different_fields',
                              'different_reviewed_translations', 'dependent_or_changed_fields', 'unreviewed_documentation'}
            assert sha(english) == english_hash
            chinese = reviewed_chinese
            status = 'reviewed_original_description' if basis == 'unreviewed_documentation' else 'reviewed_wording'
            matched_wording.add(identity)
        statuses[status] += 1
        if status != 'exact_record':
            keys.append(dict(scope, status=status, section=section, group=group,
                             recordSha256=digest, english=english, changedFields=fields))
        if chinese is None:
            continue
        note = ET.SubElement(catalog, 'translation', family=family, parameter=key, field='Description',
                             versions=version, englishSha256=sha(english), recordSha256=digest)
        ET.SubElement(note, 'chinese').text = chinese
    assert sum(statuses.values()) == len(definitions)
    report.append({'commit': commit, 'family': family, 'version': version, 'firmwareType': revision,
                   'rawRecords': row['allRecords'], 'dictionaryKeys': len(definitions), 'chinese': len(catalog),
                   'duplicateKeys': statuses['duplicate_definitions'], 'dynamicLuaKeys': lua_keys,
                   'statusCounts': dict(sorted(statuses.items())), 'sourceSha256': row['sha256'],
                   'inputClosureSha256': row['inputClosureSha256']})
assert len({(x['commit'],x['family']) for x in report}) == 9
assert matched_wording == reviewed_wording.keys()

data=bundle_resource(output)
# XmlReader counts UTF-16 units. Leave room for Windows checkout line endings.
assert len(data.decode().encode('utf-16-le')) // 2 + data.count(b'\n') - data.count(b'\r\n') < 64 * 1024 * 1024
args.output.write_bytes(data)
summary={'sourceEntries':report,'bytes':len(data),'characters':len(data.decode()),
         'sha256':hashlib.sha256(data).hexdigest()}
args.output.with_suffix('.assembly.json').write_text(json.dumps(summary,indent=2)+'\n')
args.output.with_suffix('.key-review.json').write_text(json.dumps(keys, ensure_ascii=False, indent=2)+'\n')
print(json.dumps(summary,indent=2))
