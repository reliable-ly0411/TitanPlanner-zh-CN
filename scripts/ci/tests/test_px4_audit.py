"""Small offline fixtures for the tracked display resource and its audit CLI."""
import gzip
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
SCRIPTS = ROOT / 'scripts/localization'
sys.path.insert(0, str(SCRIPTS))

from audit_firmware_parameter_scope import px4_report
from px4_audit import canonical, expand, pack, read_releases


class Px4AuditTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        resources = self.root / 'localization/parameters'
        resources.mkdir(parents=True)
        self.output = resources / 'px4-sd-logging.zh-CN.xml.gz'
        self.checksums = resources / 'px4-component-crcs.xml'
        self.checksums.write_text('<componentChecksums><crc compressed="123" parameters="456" '
                                  'wire="789"/></componentChecksums>', encoding='utf-8')
        self.xml = self.root / 'inline.xml'
        catalog = ET.Element('px4ParameterDescriptions', schemaVersion='1')
        for target, units in [('first', 'ms'), ('second', 'ms'), ('third', 's')]:
            release = ET.SubElement(catalog, 'release', tag='v1.14.0', target=target,
                                    versionCode=str(0x010e00ff), generalCrc='123', parameterCrc='456',
                                    sourceUrl='https://example.invalid/' + target, metadataSha256='f' * 64)
            for name, unit in [('DISPLAY', ''), ('INTERVAL', units)]:
                row = ET.SubElement(release, 'param', units=unit, name=name, recordSha256='a' * 64)
                ET.SubElement(row, 'english').text = 'Line 1\n<Line 2> & "text"'
                ET.SubElement(row, 'chinese').text = '显示文字'
                ET.SubElement(row, 'options').text = '0: A\n1: B' if unit else ''
        ET.ElementTree(catalog).write(self.xml, encoding='utf-8')

    def test_cli_round_trip_preserves_sources_order_and_display_fields(self):
        scripts = self.root / 'scripts/localization'
        scripts.mkdir(parents=True)
        for script in ('build_parameter_catalog.py', 'px4_audit.py'):
            shutil.copyfile(SCRIPTS / script, scripts / script)
        command = [sys.executable, '-B', str(scripts / 'build_parameter_catalog.py')]
        subprocess.run([*command, '--pack-px4-audit', self.xml], check=True)
        first = self.output.read_bytes()
        self.assertEqual(bytes.fromhex('1f8b08000000000000ff'), first[:10])
        root = ET.fromstring(gzip.decompress(first))
        self.assertEqual('5', root.get('schemaVersion'))
        self.assertEqual(['0:DISPLAY'] * 2, [r.text for r in root.findall('parameterSets/parameterSet/r')])
        self.assertEqual(['789'] * 3, [release.get('wireCrc') for release in root.findall('release')])
        self.assertEqual(2, len(root.find('parameterSets')))
        self.assertEqual(1, len(root.find('parameterRecords')))
        self.assertEqual(px4_report(self.xml), px4_report(self.output))

        expanded = self.root / 'expanded.xml'
        subprocess.run([*command, '--expand-px4-audit', expanded], check=True)
        with self.assertRaises(FileExistsError):
            expand(self.output, expanded)
        for expected, actual in zip(ET.parse(self.xml).getroot(), ET.parse(expanded).getroot(), strict=True):
            self.assertEqual(expected.attrib, actual.attrib)
            self.assertEqual(list(map(canonical, expected)), list(map(canonical, actual)))
        subprocess.run([*command, '--pack-px4-audit', expanded], check=True)
        self.assertEqual(first, self.output.read_bytes())

    def test_reject_damaged_dictionary_references_and_order(self):
        pack(self.xml, self.output, self.checksums)
        data = gzip.decompress(self.output.read_bytes())
        for damage in ('record', 'reference', 'id', 'nested', 'extra', 'order', 'missing'):
            with self.subTest(damage=damage):
                root = ET.fromstring(data)
                group = root.find('parameterSets/parameterSet')
                if damage == 'record':
                    root.find('parameterRecords/record/param/chinese').text = '已更改'
                elif damage == 'reference':
                    group[0].text = '0:DIFFERENT'
                elif damage == 'id':
                    group[0].text = '00:DISPLAY'
                elif damage == 'nested':
                    group[0].text = '0:'
                    ET.SubElement(group[0], 'name').text = 'DISPLAY'
                elif damage == 'extra':
                    group[0].set('unexpected', '1')
                elif damage == 'order':
                    group[:] = reversed(group[:])
                else:
                    root[0].set('parametersRef', 'unknown')
                broken = self.root / 'broken.xml'
                ET.ElementTree(root).write(broken, encoding='utf-8')
                with self.assertRaises(ValueError):
                    list(read_releases(broken))

    def test_schema_4_and_5_reference_names_are_exact(self):
        doc = ET.parse(self.xml)
        for release in doc.getroot():
            release[0].set('name', 'SAMPLE:TEXT & <value>')
        doc.write(self.xml, encoding='utf-8')
        pack(self.xml, self.output, self.checksums)
        root = ET.fromstring(gzip.decompress(self.output.read_bytes()))
        root.set('schemaVersion', '4')
        for token in root.findall('parameterSets/parameterSet/r'):
            ref, _, name = token.text.partition(':')
            token.tag = 'param'
            token.text = None
            token.attrib.update(name=name, recordRef=ref)
        legacy = self.root / 'old.xml'
        ET.ElementTree(root).write(legacy, encoding='utf-8')
        for path in (legacy, self.output):
            for original, actual in zip(doc.getroot(), read_releases(path), strict=True):
                self.assertEqual(list(map(canonical, original)), list(map(canonical, actual)))
        root.find('parameterSets/parameterSet/param').set('name', 'SAMPLE')
        ET.ElementTree(root).write(legacy, encoding='utf-8')
        with self.assertRaises(ValueError):
            list(read_releases(legacy))

    def test_utf16_limit_is_inclusive_and_pack_is_atomic(self):
        doc = ET.parse(self.xml)
        doc.getroot()[0][1].find('chinese').text += '\U00020000'
        doc.write(self.xml, encoding='utf-8')
        pack(self.xml, self.output, self.checksums)
        original = self.output.read_bytes()
        text = gzip.decompress(original).decode()
        units = len(text.encode('utf-16-le')) // 2
        self.assertGreater(units, len(text))
        with patch('px4_audit.LIMIT', units):
            pack(self.xml, self.output, self.checksums)
        with patch('px4_audit.LIMIT', units - 1), self.assertRaisesRegex(ValueError, 'limit'):
            pack(self.xml, self.output, self.checksums)
        self.assertEqual(original, self.output.read_bytes())

    def test_pack_failure_leaves_previous_resource_intact(self):
        self.output.write_bytes(b'previous')
        for damage in ('crc', 'duplicate', 'unexpected'):
            with self.subTest(damage=damage):
                doc = ET.parse(self.xml)
                release = doc.getroot()[0]
                if damage == 'crc':
                    release.set('generalCrc', '000')
                elif damage == 'duplicate':
                    release.append(release[0])
                else:
                    release[0].set('extra', 'do not lose')
                bad = self.root / 'bad.xml'
                doc.write(bad, encoding='utf-8')
                with self.assertRaises(ValueError):
                    pack(bad, self.output, self.checksums)
                self.assertEqual(b'previous', self.output.read_bytes())
