import gzip
import hashlib
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'scripts/localization'))

from audit_firmware_parameter_scope import ap_report, px4_report, simulator_report
from build_parameter_catalog import record_fingerprint, record_signature, sha


class FirmwareParameterScopeTests(unittest.TestCase):
    def setUp(self):
        self.directory = TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.path = Path(self.directory.name)

    def write_xml(self, filename, root):
        path = self.path / filename
        contents = ET.tostring(root)
        if path.suffix == '.gz':
            with gzip.open(path, 'wb') as dest:
                dest.write(contents)
        else:
            path.write_bytes(contents)
        return path

    @staticmethod
    def paramfile():
        paramfile = ET.Element('paramfile')
        group = ET.SubElement(ET.SubElement(paramfile, 'libraries'), 'parameters', name='Display')
        p = ET.SubElement(group, 'param', name='DISPLAY_UNITS', documentation='Measurement units')
        ET.SubElement(p, 'field', name='ReadOnly').text = 'True'
        ET.SubElement(group, 'param', name='DISPLAY_THEME', documentation='Display theme')
        return paramfile

    @staticmethod
    def annotate(catalog, version, p, chinese='计量单位'):
        name, english = p.attrib['name'], p.attrib['documentation']
        note = ET.SubElement(catalog, 'translation', family='Copter', versions=version,
                             parameter=name, field='Description', recordSha256=record_fingerprint(p),
                             englishSha256=sha(english))
        ET.SubElement(note, 'english').text = english
        ET.SubElement(note, 'chinese').text = chinese
        return note

    def test_ap_requires_pinned_pdef_before_reporting_denominator(self):
        source = self.paramfile()
        release_sha = 'b' * 40
        pinned = b'<!-- Generated from git tag Copter-4.4.4 (' + release_sha.encode() + b') -->\n'
        pinned += ET.tostring(source)
        registry = self.path / 'sources.json'
        entries = [dict(family='Copter', version=v, gitTag=f'Copter-{v}', gitSha=release_sha,
                        sourceSha256=hashlib.sha256(pinned).hexdigest())
                   for v in ('4.4.4', '4.3.9', '4.7.0-rc1')]
        registry.write_text(json.dumps(dict(releases=entries)))
        catalog = ET.Element('parameterTranslations')
        self.annotate(catalog, '4.4.4', source.find('.//param'))
        generated = self.write_xml('chinese.xml', catalog)
        missing, = ap_report(registry, generated, self.path)
        self.assertFalse(missing['source_checked'])
        self.assertIsNone(missing['official_unique_keys'])
        pdef = self.path / 'Copter-4.4.4.xml'
        pdef.write_bytes(pinned)
        verified, = ap_report(registry, generated, self.path)
        self.assertEqual((True, 2, 1, 1), tuple(verified[k] for k in (
            'source_checked', 'official_unique_keys', 'source_verified_chinese', 'source_not_localized')))
        pdef.write_bytes(pinned + b' ')
        with self.assertRaisesRegex(ValueError, 'SHA-256'):
            ap_report(registry, generated, self.path)

    def test_common_text_counts_once_and_keeps_conflict(self):
        root = ET.Element('releases')
        source = self.paramfile()
        group = source.find('.//parameters')
        first = group.find('param')
        second = ET.SubElement(group, 'param', first.attrib)
        ET.SubElement(second, 'field', name='ReadOnly').text = 'False'
        attrs = dict(family='Copter', version='4.7.3')
        ET.SubElement(root, 'release', **attrs, firmwareType='255', gitSha='b'*40,
                      sourceSha256='a'*64).append(source)
        common = ET.Element('commonDescriptions')
        release = ET.SubElement(common, 'release', **attrs, scope='simulator', ft='255',
                                git='b'*40, source='a'*64)
        digest = sha('\x1d'.join(sorted(map(record_signature, [first, second]))))
        ET.SubElement(release, 'note', name='DISPLAY_UNITS', group='Display', fingerprint=digest,
                      englishSha256=sha('Measurement units')).text = '计量单位'
        notes = self.write_xml('common.xml', common)
        path = self.write_xml('simulator.xml', root)
        row, = simulator_report(path, notes)
        self.assertEqual((1, 1, 1, 1), tuple(row[k] for k in (
            'common_descriptions', 'chinese_descriptions', 'ambiguous_keys', 'untouched_keys')))
        group.append(first)
        with self.assertRaisesRegex(ValueError, 'Unverified common'):
            simulator_report(self.write_xml('third.xml', root), notes)
        del group[-1]
        second.set('documentation', 'Other units')
        with self.assertRaisesRegex(ValueError, 'Unverified common'):
            simulator_report(self.write_xml('changed.xml', root), notes)
        release.set('ft', '0')
        with self.assertRaisesRegex(ValueError, 'matching simulator'):
            simulator_report(path, self.write_xml('wrong.xml', common))

    def test_lua_reference_requires_the_official_script_group_and_exact_record(self):
        root = ET.Element('releases')
        source = self.paramfile()
        group = source.find('.//parameters')
        group.set('name', 'Lua Script')
        param = group.find('param')
        ET.SubElement(root, 'release', family='Copter', version='4.7.3', firmwareType='255',
                      gitSha='b'*40, sourceSha256='a'*64).append(source)
        notes = ET.Element('luaReferences')
        binding = ET.SubElement(notes, 'release', scope='simulator', family='Copter', version='4.7.3',
                                ft='255', git='b'*40, source='a'*64)
        ET.SubElement(binding, 'note', name='DISPLAY_UNITS', script='display.lua',
                      fingerprint=record_fingerprint(param), englishSha256=sha('Measurement units')).text = '计量单位'
        lua = self.write_xml('lua.xml.gz', notes)
        row, = simulator_report(self.write_xml('sim.xml', root), lua_path=lua)
        self.assertEqual((1, 1, 0), (row['lua_references'], row['chinese_descriptions'], row['ambiguous_keys']))
        group.set('name', 'Display')
        with self.assertRaisesRegex(ValueError, 'Unverified Lua'):
            simulator_report(self.write_xml('other.xml', root), lua_path=lua)
        group.set('name', 'Lua Script')
        param.find('field').text = 'False'
        with self.assertRaisesRegex(ValueError, 'Unverified Lua'):
            simulator_report(self.write_xml('changed.xml', root), lua_path=lua)

    def test_paired_definitions_require_the_reviewed_order(self):
        source = self.paramfile()
        group = source.find('.//parameters')
        first = group.find('param')
        second = ET.SubElement(group, 'param', name='DISPLAY_UNITS', documentation='Alternate units')
        root = ET.Element('releases')
        release = ET.SubElement(root, 'release', family='Copter', version='4.7.3', firmwareType='255',
                                gitSha='b'*40, sourceSha256='a'*64)
        release.append(source)
        notes = ET.Element('pairedDescriptions')
        binding = ET.SubElement(notes, 'release', scope='simulator', family='Copter', version='4.7.3',
                                ft='255', git='b'*40, source='a'*64)
        signatures = [record_signature(first), record_signature(second)]
        ET.SubElement(binding, 'note', name='DISPLAY_UNITS', group='Display',
                      fingerprint=sha('\x1d'.join(sorted(signatures))),
                      orderedSha256=sha('\x1d'.join(signatures)),
                      englishSha256=sha('Measurement units\n\nAlternate units')).text = '计量单位\n其他单位'
        paired = self.write_xml('paired.xml', notes)
        row, = simulator_report(self.write_xml('sim.xml', root), paired_path=paired)
        self.assertEqual((1, 1, 1), (row['paired_descriptions'], row['chinese_descriptions'], row['ambiguous_keys']))
        group.remove(first)
        group.append(first)
        with self.assertRaisesRegex(ValueError, 'Unverified'):
            simulator_report(self.write_xml('reordered.xml', root), paired_path=paired)

    def test_px4_keeps_board_variants_separate_without_claiming_a_total(self):
        root = ET.Element('px4ParameterDescriptions')
        for tag, code, target in (('v1.14.0', 0x010e00ff, 'board_default'),
                                  ('v1.14.0', 0x010e00ff, 'board_alt'),
                                  ('v1.14.1-rc1', 0x010e01c0, 'board_default'),
                                  ('v1.13.9', 0x010d09ff, 'board_default')):
            r = ET.SubElement(root, 'release', tag=tag, versionCode=str(code), target=target,
                              git='b'*40, vendorId='1', productId='3', boardVersion='2',
                              generalCrc='123', parameterCrc='456')
            p = ET.SubElement(r, 'param', name='DISPLAY_UNITS')
            ET.SubElement(p, 'chinese').text = '计量单位'
        path = self.write_xml('px4.xml.gz', root)
        result = px4_report(path)
        self.assertIsNone(result['official_package_denominator'])
        self.assertEqual({'v1.14.1-rc1': 1, 'v1.13.9': 1}, result['excluded_catalog_versions'])
        self.assertEqual(2, result['versions']['v1.14.0']['registered_catalog_identities'])
        root[1].set('target', 'board_default')
        with self.assertRaisesRegex(ValueError, 'Duplicate'):
            px4_report(self.write_xml('px4.xml.gz', root))
        root[1].set('versionCode', str(0x010e00c0))
        with self.assertRaisesRegex(ValueError, 'encoded identity'):
            px4_report(self.write_xml('px4.xml.gz', root))

    def test_simulator_shares_english_only_with_its_own_pinned_record(self):
        root = ET.Element('releases')
        release = ET.SubElement(root, 'release', family='Copter', version='4.8.0',
                                firmwareType='0', gitSha='b'*40)
        source = self.paramfile()
        release.append(source)
        catalog = ET.SubElement(release, 'parameterTranslations', englishSource='documentation')
        note = self.annotate(catalog, '4.8.0', source.find('.//param'))
        note.remove(note.find('english'))
        row, = simulator_report(self.write_xml('simulator.xml', root))
        self.assertEqual(row['chinese_descriptions'], 1)
        for attr in ('englishSha256', 'recordSha256'):
            original = note.get(attr)
            note.set(attr, '0' * 64)
            with self.assertRaisesRegex(ValueError, 'Unverified'):
                simulator_report(self.write_xml('invalid.xml', root))
            note.set(attr, original)
        catalog.attrib.pop('englishSource')
        with self.assertRaisesRegex(ValueError, 'Unverified'):
            simulator_report(self.write_xml('missing.xml', root))

    def test_simulator_fingerprints_and_ambiguity_preserve_untranslated_count(self):
        root = ET.Element('releases')
        r = ET.SubElement(root, 'release', family='Copter', version='4.8.0',
                          firmwareType='0', gitSha='b'*40)
        source = self.paramfile()
        r.append(source)
        group = source.find('.//parameters')
        p = group.find('param')
        ET.SubElement(group, 'param', name='DISPLAY_THEME', documentation='Different theme')
        translation = self.annotate(ET.SubElement(r, 'parameterTranslations'), '4.8.0', p)
        path = self.write_xml('simulator.xml', root)
        row, = simulator_report(path)
        self.assertEqual((2, 1, 1, 1), tuple(row[k] for k in (
            'embedded_unique_keys', 'chinese_descriptions', 'untouched_keys', 'ambiguous_keys')))
        translation.set('versions', '4.7.3')
        with self.assertRaisesRegex(ValueError, 'Unverified'):
            simulator_report(self.write_xml('simulator.xml', root))
        translation.set('versions', '4.8.0')
        p.find('field').text = 'False'
        with self.assertRaisesRegex(ValueError, 'Unverified'):
            simulator_report(self.write_xml('simulator.xml', root))


if __name__ == '__main__':
    unittest.main()
