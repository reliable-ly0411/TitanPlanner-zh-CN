"""Offline schema 1 <-> schema 5 conversion (also reads schema 4) for the reviewed PX4 display catalog."""
from collections import Counter
import gzip
from hashlib import sha256
from pathlib import Path
from tempfile import NamedTemporaryFile
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

# Match Px4ParameterDescriptionCatalog.MaxBundledXmlCharacters (UTF-16 code units).
LIMIT = 35 * 1024 * 1024
ATTRIBUTES = ('name', 'recordSha256', 'units')
LEAVES = ('english', 'chinese', 'options')


def attribute(value):
    return escape(value, {'"': '&quot;', '\n': '&#xA;', '\r': '&#xD;', '\t': '&#x9;'})


def canonical(row):
    """Match XElement.ToString(DisableFormatting) with LF and normalized attribute order."""
    if (row.tag != 'param' or set(row.attrib) != set(ATTRIBUTES) or not row.get('name')
            or tuple(child.tag for child in row) != LEAVES or (row.text or '').strip()
            or any(len(child) or child.attrib or (child.tail or '').strip()
                   or '\r' in (child.text or '') for child in row)):
        raise ValueError('Unexpected PX4 display record layout')
    attrs = ''.join(f' {key}="{attribute(row.attrib[key])}"' for key in ATTRIBUTES)
    leaves = ''.join(f'<{child.tag}>{escape(child.text)}</{child.tag}>' if child.text
                     else f'<{child.tag} />' for child in row)
    return f'<param{attrs}>{leaves}</param>'.encode()


def read_checksums(path):
    result = {}
    for crc in ET.parse(path).getroot().findall('crc'):
        key = crc.attrib['compressed'], crc.attrib['parameters']
        if key in result:
            raise ValueError(f'Duplicate component checksum {key}')
        result[key] = crc.attrib['wire']
    return result


def read_inline(source):
    events = ET.iterparse(source, events=('start', 'end'))
    _, root = next(events)
    if root.tag != 'px4ParameterDescriptions' or root.attrib != {'schemaVersion': '1'}:
        raise ValueError('Expected inline PX4 schema 1')
    for event, node in events:
        if event == 'end' and len(root) and root[0] is node:
            if node.tag != 'release' or not len(node) or (node.text or '').strip() or (node.tail or '').strip():
                raise ValueError('Expected a nonempty PX4 release')
            yield node
            root.remove(node)
    if (root.text or '').strip():
        raise ValueError('Unexpected PX4 root text')


def compact(source, checksums):
    # Intern only distinct full records. Each ordered set is a tuple of small integer indices.
    records, names, sets, releases = {}, [], {}, []
    for release in read_inline(source):
        attrs = release.attrib.copy()
        if 'parametersRef' in attrs or 'wireCrc' in attrs:
            raise ValueError('Unexpected generated PX4 release attribute')
        if 'autopilotVersionBytes' not in attrs:
            key = attrs['generalCrc'], attrs['parameterCrc']
            if key not in checksums:
                raise ValueError(f'Missing component checksum {key}')
            attrs['wireCrc'] = checksums[key]
        seen, slots = set(), []
        digest = sha256()
        for row in release:
            data = canonical(row)
            name = row.attrib['name']
            if name in seen or (row.tail or '').strip():
                raise ValueError(f'Duplicate or malformed parameter {name}')
            seen.add(name)
            index = records.setdefault(data, len(records))
            if index == len(names):
                names.append(escape(name))
            slots.append(index)
            digest.update(data)
        order = tuple(slots)
        attrs['parametersRef'] = sets.setdefault(order, digest.hexdigest())
        releases.append(ET.tostring(ET.Element('release', attrs), encoding='utf-8'))
    if not releases:
        raise ValueError('Empty PX4 catalog')

    # Keep single-use records inline. Short references point only at shared full records.
    rows = list(records)
    counts = Counter(index for order in sets for index in order)
    yield b'<px4ParameterDescriptions schemaVersion="5">'
    yield from releases
    yield b'<parameterRecords>'
    for ref, (index, count) in enumerate(counts.most_common()):
        if count == 1:
            break
        data = rows[index]
        yield f'<record id="{ref}" sha256="{sha256(data).hexdigest()}">'.encode() + data + b'</record>'
        # Only shorten the XML wrapper. Keep the full original name as a second check.
        rows[index] = f'<r>{ref}:{names[index]}</r>'.encode()
    yield b'</parameterRecords><parameterSets>'
    for order, digest in sets.items():
        yield f'<parameterSet id="{digest}">'.encode()
        yield b''.join(rows[index] for index in order)
        yield b'</parameterSet>'
    yield b'</parameterSets></px4ParameterDescriptions>'


def pack(path, output, crc_path):
    checksums = read_checksums(crc_path)
    opener = gzip.open if path.suffix == '.gz' else open
    with NamedTemporaryFile(dir=output.parent, delete=False) as tmp:
        temporary = Path(tmp.name)
    try:
        with opener(path, 'rb') as source, temporary.open('wb') as raw:
            with gzip.GzipFile(filename='', mode='wb', fileobj=raw, mtime=0, compresslevel=6) as stream:
                units = 0
                for part in compact(source, checksums):
                    units += len(part.decode().encode('utf-16-le')) // 2
                    if units > LIMIT:
                        raise ValueError('PX4 catalog exceeds the embedded XML limit')
                    stream.write(part)
        if output.exists():
            temporary.chmod(output.stat().st_mode & 0o777)
        temporary.replace(output)
    finally:
        temporary.unlink(missing_ok=True)


def read_releases(path):
    """Read inline fixtures or resolve the shared dictionary once for all audit consumers."""
    opener = gzip.open if path.suffix == '.gz' else open
    with opener(path, 'rb') as source:
        events = ET.iterparse(source, events=('start', 'end'))
        _, root = next(events)
        if root.tag != 'px4ParameterDescriptions':
            raise ValueError('Expected PX4 catalog')
        version = root.get('schemaVersion', '1')
        if version == '1':
            for event, node in events:
                if event == 'end' and node.tag == 'release':
                    yield node
                    root.remove(node)
            return
        if version not in ('4', '5'):
            raise ValueError('Unsupported PX4 catalog version')
        records, sets, releases = {}, {}, []
        for event, node in events:
            if event != 'end':
                continue
            if node.tag == 'release':
                if len(node) or not node.get('parametersRef'):
                    raise ValueError('Expected a PX4 set reference')
                releases.append(node)
            elif node.tag == 'record':
                key = node.get('id')
                if key != str(len(records)) or len(node) != 1:
                    raise ValueError('Invalid PX4 record id or content')
                data = canonical(node[0])
                if sha256(data).hexdigest() != node.get('sha256'):
                    raise ValueError('Invalid PX4 record digest')
                records[key] = node[0], data
                node.clear()
            elif node.tag == 'parameterSet':
                key = node.get('id')
                rows, digest = [], sha256()
                for slot in node:
                    if slot.tag == 'param' and 'recordRef' not in slot.attrib:
                        row, data = slot, canonical(slot)
                    else:
                        if version == '5':
                            if slot.tag != 'r' or slot.attrib or len(slot):
                                raise ValueError('Expected a compact PX4 reference')
                            ref, _, name = (slot.text or '').partition(':')
                        else:
                            if slot.tag != 'param' or len(slot) or slot.text or len(slot.attrib) != 2:
                                raise ValueError('Expected a schema 4 PX4 reference')
                            ref, name = slot.get('recordRef'), slot.get('name')
                        if ref not in records or name != records[ref][0].get('name'):
                            raise ValueError('Invalid PX4 record reference')
                        row, data = records[ref]
                    rows.append(row)
                    digest.update(data)
                if not rows or key in sets or digest.hexdigest() != key:
                    raise ValueError('Invalid PX4 set digest or duplicate set')
                sets[key] = rows
                node.clear()
        if not releases:
            raise ValueError('Empty PX4 catalog')
        for release in releases:
            key = release.attrib.pop('parametersRef')
            if key not in sets:
                raise ValueError('Missing PX4 parameter set')
            release.attrib.pop('wireCrc', None)
            expanded = ET.Element('release', release.attrib)
            expanded.extend(sets[key])
            yield expanded


def expand(path, output):
    # Use exclusive creation so that an existing edited audit document cannot be overwritten.
    with output.open('xb') as stream:
        try:
            stream.write(b'<px4ParameterDescriptions schemaVersion="1">\n')
            for release in read_releases(path):
                ET.indent(release, space='  ', level=1)
                stream.write(b'  ' + ET.tostring(release, encoding='utf-8') + b'\n')
            stream.write(b'</px4ParameterDescriptions>\n')
        except BaseException:
            stream.close()
            output.unlink(missing_ok=True)
            raise
