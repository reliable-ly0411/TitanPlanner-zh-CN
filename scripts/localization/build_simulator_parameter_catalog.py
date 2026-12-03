"""Compile reviewed parameter notes for complete PDEF generated from fixed simulation builds."""
import argparse
from collections import defaultdict
from copy import deepcopy
import hashlib
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('checkout', type=Path)
parser.add_argument('generation', type=Path)
parser.add_argument('output', type=Path)
args = parser.parse_args()
sys.path.insert(0, str(args.checkout/'scripts/localization'))
from build_parameter_catalog import bundle_resource, record_fingerprint, records_by_key, sha  # noqa: E402

published = {
    '7881f7523ec89641bd8b12da40573f7bf38ea9d1': ('4.7.3', 255),
    'fe7540b4117ba6d4a7e56a2fa1969888643f27c3': ('4.8.0', 0),
    '373b86e8b5bf4c7ea267c0d54dd0e1f74544a50a': ('4.8.0', 0),
}
params = args.checkout/'localization/parameters'
available = ET.parse(params/'official-first-batch.xml').getroot()
translations = ET.parse(params/'zh-CN.xml').getroot()
directory = {}
eligible = defaultdict(dict)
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
        defs = directory.get((family, version), {}).get(key, ())
        if len(defs) != 1:
            continue
        section, group, record = defs[0]
        digest = record_fingerprint(record)
        assert digest == note.get('recordSha256') and sha(english) == note.get('englishSha256')
        assert record.get('documentation') == english
        eligible[family, key].setdefault((section, group, digest, english), set()).add(chinese)

rows = json.loads(args.generation.read_text())
assert len(rows) == 9
output = ET.Element('releases')
report = []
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
    catalog = ET.SubElement(release, 'parameterTranslations', schemaVersion='1', locale='zh-CN', license='GPL-3.0-or-later')
    definitions = records_by_key(paramfile)
    for key, records in sorted(definitions.items()):
        if len(records) != 1:
            continue
        section, group, record = records[0]
        english = record.get('documentation')
        if not english:
            continue
        digest = record_fingerprint(record)
        notes = eligible[family, key].get((section, group, digest, english), set())
        if len(notes) != 1:
            continue
        note = ET.SubElement(catalog,'translation',family=family,parameter=key,field='Description',
                             versions=version,englishSha256=sha(english),recordSha256=digest)
        ET.SubElement(note,'english').text = english
        ET.SubElement(note,'chinese').text = next(iter(notes))
    report.append({'commit':commit,'family':family,'version':version,'firmwareType':revision,
                   'rawRecords':row['allRecords'],'dictionaryKeys':len(definitions),'chinese':len(catalog),
                   'duplicateKeys':len([1 for defs in definitions.values() if len(defs)>1]),
                   'sourceSha256':row['sha256'],'inputClosureSha256':row['inputClosureSha256']})
assert len({(x['commit'],x['family']) for x in report}) == 9

data=bundle_resource(output)
assert len(data.decode()) < 64 * 1024 * 1024
args.output.write_bytes(data)
summary={'sourceEntries':report,'bytes':len(data),'characters':len(data.decode()),
         'sha256':hashlib.sha256(data).hexdigest()}
args.output.with_suffix('.assembly.json').write_text(json.dumps(summary,indent=2)+'\n')
print(json.dumps(summary,indent=2))
