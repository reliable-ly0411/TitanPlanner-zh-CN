#!/usr/bin/env python3
"""Generate reference-only Lua help. Run --check offline from the repository.

For initial import use --review FILE.json.gz (repeat for independent reviewed
sets), --originals DIR containing <sourceSha256>.xml.gz and --output DIR.
After import the checked-in excerpts and review inputs suffice for regeneration.
"""
import argparse
from collections import Counter, defaultdict
import gzip
import hashlib
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

from build_parameter_catalog import (check_formal_bundle_size, equivalent_record,
                                     record_fingerprint, records_by_key, sha,
                                     write_formal_bundle, write_reproducible_gzip)

DIRECTORY = Path(__file__).resolve().parents[2] / 'localization/parameters'
BUNDLE = 'official-first-batch.xml.gz'
RESOURCE = 'lua-reference.zh-CN.xml.gz'


def require(ok, key):
    if not ok:
        raise ValueError('Invalid or ambiguous Lua documentation binding: ' + str(key))


def bindings(paths):
    result = defaultdict(dict)
    for path in paths:
        with gzip.open(path) as f:
            data = json.load(f)
        require(data['bindingColumns'] == ['family', 'version', 'commit', 'scriptBlob'], path)
        for row in data['records']:
            name = row['parameter']
            script = row['script']
            require((row['section'], row['group'], row['field']) == ('libraries', 'Lua Script', 'Description')
                    and row['scope'] in ('formal', 'simulator') and name.startswith(row['prefix'])
                    and re.fullmatch(r'libraries/AP_Scripting/[\w./-]+\.lua', script)
                    and '..' not in script and row['english'] and sha(row['english']) == row['englishSha256']
                    and re.search('[一-龥]', row['chinese']) and row['bindings'], name)
            for family, version, git, blob in row['bindings']:
                key = row['scope'], family, version, git
                source = data['sources']['/'.join(key)]
                require(name not in result[key] and re.fullmatch('[0-9a-f]{40}', git)
                        and re.fullmatch('[0-9a-f]{40}', blob)
                        and re.fullmatch('[0-9a-f]{64}', data['scriptSha256'][blob])
                        and re.fullmatch('[0-9a-f]{64}', source), (key, name))
                result[key][name] = source, row
    return result


def validate_record(entries, row):
    item = equivalent_record(entries)
    require(item and item[:2] == ('libraries', 'Lua Script')
            and record_fingerprint(item[2]) == row['recordSha256']
            and item[2].get('documentation') == row['english'], row['parameter'])
    return item[2]


def enrich(release, notes, originals):
    file = release.find('paramfile')
    index = records_by_key(file)
    missing = sorted(set(notes) - index.keys())
    if not missing:
        return 0
    digest = release.get('sourceSha256')
    require(originals, 'missing formal PDEF ' + digest)
    with gzip.open(originals / (digest + '.xml.gz')) as f:
        raw = f.read()
    require(hashlib.sha256(raw).hexdigest() == digest, digest)
    full = records_by_key(ET.fromstring(raw))
    libraries = file.find('libraries')
    if libraries is None:
        libraries = ET.SubElement(file, 'libraries')
    group = libraries.find("parameters[@name='Lua Script']")
    if group is None:
        group = ET.SubElement(libraries, 'parameters', name='Lua Script')
    for name in missing:
        record = validate_record(full[name], notes[name][1])
        record.tail = '\n'
        group.append(record)
    return len(missing)


def generate(args):
    directory = args.directory
    output = args.output or directory
    paths = args.review or sorted(directory.glob('lua-reference-*.json.gz'))
    require(paths, 'no review inputs')
    pending = bindings(paths)
    registry = json.loads((directory / 'sources.json').read_bytes())
    sources = {(s['family'], s['version']): s for s in registry['releases']}
    root = ET.Element('luaReferences')
    counts = Counter()
    with gzip.open(directory / BUNDLE) as stream:
        original = stream.read()
    check_formal_bundle_size(original)
    bundle = ET.fromstring(original)
    for scope, releases in [('formal', bundle), ('simulator', ET.parse(directory / 'simulator-first-batch.xml').getroot())]:
        for release in releases:
            family, version, git = (release.get(k) for k in ('family', 'version', 'gitSha'))
            key = scope, family, version, git
            notes = pending.pop(key, None)
            if notes is None:
                continue
            digest = release.get('sourceSha256')
            ft = release.get('firmwareType', '')
            if scope == 'formal':
                source = sources[family, version]
                require(not ft and source['gitSha'] == git and source['sourceSha256'] == digest, key)
                added = enrich(release, notes, args.originals)
                if added:
                    source['parameters'] = sum(1 for _ in release.iter('param'))
                    counts['addedRecords'] += added
            else:
                # Pinned beta builds use type 128. Field-derived excerpts retain their origin.
                kind = release.get('sourceKind')
                require((kind == 'simulator-from-source' and ft in ('0', '128', '255')) or
                        (kind == 'field-from-source' and ft == '128' and release.get('partial') == 'true'), key)
            index = records_by_key(release.find('paramfile'))
            group = ET.SubElement(root, 'release', scope=scope, family=family, version=version,
                                  git=git, source=digest, ft=ft)
            for name, (expected, row) in sorted(notes.items()):
                require(digest == expected, key)
                validate_record(index[name], row)
                ET.SubElement(group, 'note', name=name, script=Path(row['script']).name,
                              fingerprint=row['recordSha256'], englishSha256=row['englishSha256']).text = row['chinese']
                counts[scope] += 1
    require(not pending, list(pending))
    xml = ET.tostring(root, encoding='utf-8', xml_declaration=True)
    require(len(xml.decode().encode('utf-16-le')) <= 2 * 24 * 1024 * 1024, RESOURCE)
    if args.check:
        require(not counts['addedRecords'] and gzip.decompress((output / RESOURCE).read_bytes()) == xml, RESOURCE)
    else:
        output.mkdir(parents=True, exist_ok=True)
        if counts['addedRecords']:
            from build_parameter_catalog import bundle_resource
            write_formal_bundle(bundle_resource(bundle), output / BUNDLE)
            (output / 'sources.json').write_bytes((json.dumps(registry, ensure_ascii=False, indent=2) + '\n').encode())
        write_reproducible_gzip(xml, output / RESOURCE)
    print(json.dumps(counts))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--directory', type=Path, default=DIRECTORY)
    parser.add_argument('--output', type=Path)
    parser.add_argument('--originals', type=Path)
    parser.add_argument('--review', type=Path, action='append')
    parser.add_argument('--check', action='store_true')
    generate(parser.parse_args())
