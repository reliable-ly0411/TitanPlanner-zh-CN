#!/usr/bin/env python3
"""Compile scoped Chinese parameter notes. No network and no automatic source reapproval."""
import argparse
import gzip
from collections import defaultdict
import hashlib
import json
from pathlib import Path
from tempfile import NamedTemporaryFile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
# Match ParameterDescriptionSnapshot.MaxFormalBundleCharacters in the application.
MAX_FORMAL_BUNDLE_CHARACTERS = 160 * 1024 * 1024
FORMAL_BUNDLE_PATH = ROOT / 'localization/parameters/official-first-batch.xml.gz'
PX4_AUDIT_PATH = ROOT / 'localization/parameters/px4-sd-logging.zh-CN.xml.gz'


def sha(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()


def generated_matches(actual, expected):
    """Git may check text resources out with CRLF. Allow only that EOL difference.

    This is never used for official source digests or authored English/record hashes.
    Whitespace, content, field ordering and bare carriage returns still have to agree.
    """
    return actual.replace(b'\r\n', b'\n') == expected.replace(b'\r\n', b'\n')


def record_signature(param):
    parts = ['attr:' + key + '\x1f' + value for key, value in sorted(param.attrib.items())]
    parts += ['field:' + field.get('name', '') + '\x1f' + (field.text or '')
              for field in sorted(param.findall('field'), key=lambda field: field.get('name', ''))]
    for path, prefix in (('./values/value', 'value:'), ('./bitmask/bit', 'bit:')):
        parts += [prefix + value.get('code', '') + '\x1f' + (value.text or '') for value in param.findall(path)]
    return '\0'.join(parts)


def record_fingerprint(param):
    return sha(record_signature(param))


def equivalent_record(records):
    """Return one display record when the source context and definition agree."""
    if not records:
        return None
    if len(records) == 1:
        return records[0]
    section, group, record = records[0]
    signature = record_signature(record)
    if not group or any((other_section, other_group) != (section, group) or record_signature(other) != signature
           for other_section, other_group, other in records[1:]):
        return None
    return records[0]


def records_by_key(paramfile):
    """Keep the original section and group alongside each parameter record."""
    records = defaultdict(list)
    for section in paramfile:
        if section.tag in ('vehicles', 'libraries'):
            for group in section.findall('parameters'):
                for record in group.findall('param'):
                    key = record.get('name', '').rsplit(':', 1)[-1]
                    records[key].append((section.tag, group.get('name'), record))
    return records


def index_bundle(bundle):
    return {(release.get('family'), release.get('version')): records_by_key(release.find('paramfile'))
            for release in bundle}


def unique_record(releases, family, version, key):
    record = equivalent_record(releases.get((family, version), {}).get(key, ()))
    if record is None:
        raise ValueError(f'Changed/ambiguous source record requires manual review: {family} {version} {key}')
    return record


def expanded_descriptions(catalog, releases):
    """Resolve explicit reuse from authored descriptions. Runtime entries stay version-scoped."""
    direct = catalog['translations']
    reuse = catalog.get('descriptionReuse', ())
    if not reuse:
        return direct

    authored = {}
    occupied = set()
    for note in direct:
        if note['field'] != 'Description':
            continue
        for version in note['versions']:
            identity = (note['family'], version, note['parameter'])
            if identity in authored:
                raise ValueError(f'Duplicate translation scope: {identity}')
            authored[identity] = note
            occupied.add(identity)

    expanded = list(direct)
    for item in reuse:
        family, key = item['family'], item['parameter']
        donor_family, donor_version = item['from']['family'], item['from']['version']
        donor = authored.get((donor_family, donor_version, key))
        if donor is None or item['recordSha256'] != donor['recordSha256'] or not item['versions']:
            raise ValueError(f'No matching authored description for reuse: {family} {key}')
        source_section, source_group, _ = unique_record(releases, donor_family, donor_version, key)
        for version in item['versions']:
            identity = (family, version, key)
            if identity in occupied:
                raise ValueError(f'Duplicate translation scope: {identity}')
            occupied.add(identity)
            section, group, record = unique_record(releases, *identity)
            if (not group or (section, group) != (source_section, source_group)
                    or (family != donor_family and section != 'libraries')
                    or record_fingerprint(record) != item['recordSha256']
                    or record.get('documentation') != donor['english']):
                raise ValueError(f'Reuse source fields or parameter group changed: {identity}')
        expanded.append(dict(donor, family=family, versions=item['versions']))
    return expanded


def check_formal_bundle_size(data):
    # XmlReader counts UTF-16 code units, not bytes or Unicode code points.
    characters = len(data.decode('utf-8').encode('utf-16-le')) // 2
    if characters > MAX_FORMAL_BUNDLE_CHARACTERS:
        raise ValueError(f'Embedded official parameter XML is {characters:,} UTF-16 code units; '
                         f'limit is {MAX_FORMAL_BUNDLE_CHARACTERS:,}')


def bundle_resource(bundle):
    """Serialize embedded PDEF with one line per parameter and exact leaf text."""
    line_endings = {'release', 'paramfile', 'firmware', 'parameters', 'param'}
    for element in bundle.iter():
        if len(element) and element.text is not None and not element.text.strip():
            element.text = None
        if element.tail is None or not element.tail.strip():
            element.tail = '\n' if element.tag in line_endings else None
    return ET.tostring(bundle, encoding='utf-8', xml_declaration=True) + b'\n'


def read_formal_bundle(path=FORMAL_BUNDLE_PATH):
    with gzip.open(path, 'rb') as source:
        data = source.read()
    check_formal_bundle_size(data)
    return ET.fromstring(data)


def write_reproducible_gzip(data, path):
    """Store the exact bytes with a fixed timestamp, header and no embedded filename."""
    temporary = None
    try:
        with NamedTemporaryFile(dir=path.parent, delete=False) as output:
            temporary = Path(output.name)
            with gzip.GzipFile(filename='', mode='wb', compresslevel=6, fileobj=output, mtime=0) as compressed:
                compressed.write(data)
            output.seek(9)  # OS byte: use the same 'unknown' value on every platform.
            output.write(b'\xff')
        temporary.replace(path)
    finally:
        if temporary is not None:
            temporary.unlink(missing_ok=True)


def write_formal_bundle(data, path=FORMAL_BUNDLE_PATH):
    check_formal_bundle_size(data)
    write_reproducible_gzip(data, path)


def resource(catalog, bundle):
    result = ET.Element('parameterTranslations', schemaVersion='1', locale='zh-CN', license='GPL-3.0-or-later')
    releases = index_bundle(bundle)
    seen = set()
    for note in expanded_descriptions(catalog, releases):
        if note['field'] not in ('Description', 'Value', 'Bitmask'):
            raise ValueError('Only display descriptions and labels may be translated')
        if not note['chinese'].strip() or note['englishSha256'] != sha(note['english']):
            raise ValueError('Missing Chinese or changed English fingerprint: ' + note['parameter'])
        for version in note['versions']:
            key = (note['family'], version, note['parameter'], note['field'], note.get('code', ''), note['englishSha256'])
            if key in seen:
                raise ValueError('Duplicate translation scope: ' + repr(key))
            seen.add(key)
            _, _, param = unique_record(releases, note['family'], version, note['parameter'])
            if note['recordSha256'] != record_fingerprint(param):
                raise ValueError('Changed/ambiguous source record requires manual review: ' + repr(key))
            if note['field'] == 'Description':
                english = param.get('documentation', '')
            else:
                path = './values/value' if note['field'] == 'Value' else './bitmask/bit'
                english = next(v.text for v in param.findall(path) if v.get('code') == note['code'])
            if note['english'] != english:
                raise ValueError('Source English does not match: ' + repr(key))
        attrs = {key: str(note[key]) for key in ('family', 'parameter', 'field')}
        attrs.update(versions=','.join(note['versions']), englishSha256=note['englishSha256'], recordSha256=note['recordSha256'])
        if 'code' in note:
            attrs['code'] = note['code']
        translation = ET.SubElement(result, 'translation', **attrs)
        ET.SubElement(translation, 'english').text = note['english']
        ET.SubElement(translation, 'chinese').text = note['chinese']
    ET.indent(result, space='  ')
    return ET.tostring(result, encoding='utf-8', xml_declaration=True) + b'\n'


def ap_periph_resource():
    directory = ROOT / 'localization/parameters'
    release = ET.parse(directory / 'ap-periph-cubenode-4.7.3.xml').getroot()
    catalog = json.loads((ROOT / 'localization/zh-Hans/ap-periph-parameter-translations.json')
                         .read_text(encoding='utf-8'))
    bundle = ET.Element('releases')
    bundle.append(release)
    output = ET.Element('apPeriphParameterDescriptions', release.attrib)
    output.append(release.find('paramfile'))
    output.append(ET.fromstring(resource(catalog, bundle)))
    ET.indent(output, space='  ')
    return ET.tostring(output, encoding='utf-8', xml_declaration=True) + b'\n'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group()
    action.add_argument('--check', action='store_true')
    action.add_argument('--pack-formal-bundle', type=Path, metavar='XML',
                        help='Pack the official bundle XML byte-for-byte into the tracked gzip')
    action.add_argument('--pack-px4-audit', type=Path, metavar='XML',
                        help='Pack inline PX4 audit XML (.xml or .xml.gz) into tracked schema 5')
    action.add_argument('--expand-px4-audit', type=Path, metavar='XML',
                        help='Expand the tracked PX4 dictionary to a new inline XML file')
    args = parser.parse_args()
    if args.pack_px4_audit is not None:
        from px4_audit import pack
        pack(args.pack_px4_audit, PX4_AUDIT_PATH, PX4_AUDIT_PATH.with_name('px4-component-crcs.xml'))
        print('Packed PX4 parameter audit input')
        return
    if args.expand_px4_audit is not None:
        from px4_audit import expand
        expand(PX4_AUDIT_PATH, args.expand_px4_audit)
        print('Expanded PX4 parameter audit input')
        return
    if args.pack_formal_bundle is not None:
        data = args.pack_formal_bundle.read_bytes()
        check_formal_bundle_size(data)
        if ET.fromstring(data).tag != 'parameterDescriptionBundle':
            parser.error('expected a parameterDescriptionBundle XML document')
        write_formal_bundle(data)
        print('Packed official parameter bundle')
        return
    catalog = json.loads((ROOT / 'localization/zh-Hans/parameter-translations.json').read_text(encoding='utf-8'))
    bundle = read_formal_bundle()
    expected = resource(catalog, bundle)
    output = ROOT / 'localization/parameters/zh-CN.xml'
    periph = ap_periph_resource()
    periph_output = ROOT / 'localization/parameters/ap-periph-cubenode.zh-CN.xml'
    if args.check:
        if not generated_matches(output.read_bytes(), expected):
            raise SystemExit('Parameter translation resource needs regeneration')
        if not generated_matches(periph_output.read_bytes(), periph):
            raise SystemExit('AP_Periph parameter translation resource needs regeneration')
    else:
        output.write_bytes(expected)
        periph_output.write_bytes(periph)
    print(f'Parameter catalog: {len(catalog["translations"])} authored entries, '
          f'{len(catalog.get("descriptionReuse", ()))} reuse entries. '
          + ('Check passed' if args.check else 'Generated'))


if __name__ == '__main__':
    main()
