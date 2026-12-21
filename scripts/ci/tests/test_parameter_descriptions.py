import copy
import gzip
import importlib.util
import json
import re
from collections import Counter
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location('parameter_catalog', ROOT / 'scripts/localization/build_parameter_catalog.py')
OSD_MESSAGE_TIME_HELP_KEYS = {'OSD_MSG_TIME'}
LOG_STORAGE_HELP_KEYS = {'LOG_MAX_FILES', 'LOG_FILE_MB_FREE'}
ONBOARD_DISPLAY_HELP_KEYS = {'NTF_DISPLAY_TYPE'}
SIDEBAR_GEOMETRY_KEYS = {'OSD_SB_H_OFS', 'OSD_SB_V_EXT'}
IMU_DIAGNOSTIC_HELP_KEYS = {'INS_LOG_BAT_CNT', 'INS_LOG_BAT_LGIN', 'INS_LOG_BAT_LGCT'}
INS_DEVICE_ID_KEYS = (
    {f'INS_{sensor}{instance}_ID' for sensor in ('ACC', 'GYR') for instance in ('', '2', '3')}
    | {f'INS{instance}_{sensor}_ID' for sensor in ('ACC', 'GYR') for instance in (4, 5)}
)
OSD_SCREEN_FONT_KEYS = [f'OSD{screen}_FONT' for screen in range(1, 5)]
OSD_FONT_KEYS = {'OSD_FONT', *OSD_SCREEN_FONT_KEYS}
LOGGER_BACKEND_HELP_KEYS = {
    'LOG_BACKEND_TYPE', 'LOG_FILE_DSRMROT', 'LOG_MAV_BUFSIZE', 'LOG_FILE_TIMEOUT',
    'LOG_FILE_RATEMAX', 'LOG_MAV_RATEMAX', 'LOG_BLK_RATEMAX', 'LOG_DARM_RATEMAX',
}
SITL_ENVIRONMENT_HELP_KEYS = {'SIM_THML_SCENARI', 'SIM_TIDE_DIR', 'SIM_TIDE_SPEED', 'SIM_WAVE_AMP', 'SIM_WAVE_DIR', 'SIM_WAVE_ENABLE', 'SIM_WAVE_LENGTH', 'SIM_WAVE_SPEED', 'SIM_WIND_DIR', 'SIM_WIND_DIR_Z', 'SIM_WIND_SPD', 'SIM_WIND_T', 'SIM_WIND_TC', 'SIM_WIND_TURB', 'SIM_WIND_T_ALT', 'SIM_WIND_T_COEF'}
OSD_DISPLAY_HELP_KEYS = {
    'OSD_OPTIONS', 'OSD_UNITS', 'OSD_ARM_SCR', 'OSD_DSARM_SCR', 'OSD_FS_SCR', 'OSD_CELL_COUNT',
    'OSD_W_RSSI', 'OSD_W_NSAT', 'OSD_W_BATVOLT', 'OSD_W_TERR', 'OSD_W_AVGCELLV',
    'OSD_W_RESTVOLT', 'OSD_W_ACRVOLT', 'OSD_W_LQ', 'OSD_W_SNR',
    *(f'OSD{screen}_{item}_{field}' for screen in range(1, 5)
      for item in ('WIND', 'FLTMODE', 'MESSAGE', 'CLK', 'FLTIME', 'TEMP', 'BTEMP') for field in ('EN', 'X', 'Y')),
}
DISPLAY_AND_LOG_HELP_KEYS = (
    SIDEBAR_GEOMETRY_KEYS | IMU_DIAGNOSTIC_HELP_KEYS | OSD_MESSAGE_TIME_HELP_KEYS
    | SITL_ENVIRONMENT_HELP_KEYS | LOG_STORAGE_HELP_KEYS | OSD_FONT_KEYS | ONBOARD_DISPLAY_HELP_KEYS | LOGGER_BACKEND_HELP_KEYS
    | OSD_DISPLAY_HELP_KEYS
    | {'LOG_BITMASK', 'LOG_FILE_BUFSIZE', 'OSD_H_OFFSET', 'OSD_V_OFFSET', 'SCHED_DEBUG'}
)
catalog_module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(catalog_module)


LOCAL_DIAGNOSTIC_LOG_HELP_KEYS = {'INS_RAW_LOG_OPT','EK3_LOG_LEVEL','TEMP_LOG','PRX_LOG_RAW'}

VFR_HUD_RATE_HELP_KEYS = {f"SR{i}_EXTRA2" for i in range(7)} | {f"MAV{i}_EXTRA2" for i in range(1, 33)}

RAW_SENSOR_RATE_HELP_KEYS = {f"SR{i}_RAW_SENS" for i in range(7)} | {f"MAV{i}_RAW_SENS" for i in range(1, 33)}

OSD_BATTERY_BAR_POSITION_KEYS = {f'OSD{screen}_BATTBAR_{axis}' for screen in range(1, 5) for axis in ('X', 'Y')}

OSD_BATTERY_BAR_ENABLE_KEYS = {f'OSD{screen}_BATTBAR_EN' for screen in range(1, 5)}

OSD_MSP_CELL_VOLTAGE_HELP_KEYS = {f'OSD{screen}_CELLVOLT_{field}' for screen in range(1, 5) for field in ('EN', 'X', 'Y')}

OSD_BASIC_SPEED_HELP_KEYS = {f"OSD{i}_{kind}_{field}" for i in range(1, 5) for kind in ("GSPEED", "VSPEED", "ASPD1", "ASPD2") for field in ("EN", "X", "Y")}

OSD_ATTITUDE_DISPLAY_HELP_KEYS = {
    f'OSD{screen}_{item}_EN' for screen in range(1, 5)
    for item in ('COMPASS', 'HORIZON', 'SIDEBARS', 'ROLL', 'PITCH')
}

OSD_GPS_DISPLAY_HELP_KEYS = {
    f'OSD{screen}_{item}_EN' for screen in range(1, 5)
    for item in ('GPSLAT', 'GPSLONG', 'SATS', 'HDOP')
}

OSD_POWER_DISPLAY_HELP_KEYS = {
    f'OSD{screen}_{item}_EN' for screen in range(1, 5)
    for item in ('BAT_VOLT', 'BAT2_VLT', 'RESTVOLT', 'CURRENT', 'CURRENT2', 'POWER')
}

EXTENDED_DISPLAY_AND_LOG_KEYS = {
    'EK3_LOG_LEVEL', 'FORMAT_VERSION', 'INS_RAW_LOG_OPT', 'MAV10_EXTRA2', 'MAV10_RAW_SENS',
    'MAV11_EXTRA2', 'MAV11_RAW_SENS', 'MAV12_EXTRA2', 'MAV12_RAW_SENS', 'MAV13_EXTRA2',
    'MAV13_RAW_SENS', 'MAV14_EXTRA2', 'MAV14_RAW_SENS', 'MAV15_EXTRA2', 'MAV15_RAW_SENS',
    'MAV16_EXTRA2', 'MAV16_RAW_SENS', 'MAV17_EXTRA2', 'MAV17_RAW_SENS', 'MAV18_EXTRA2',
    'MAV18_RAW_SENS', 'MAV19_EXTRA2', 'MAV19_RAW_SENS', 'MAV1_EXTRA2', 'MAV1_RAW_SENS',
    'MAV20_EXTRA2', 'MAV20_RAW_SENS', 'MAV21_EXTRA2', 'MAV21_RAW_SENS', 'MAV22_EXTRA2',
    'MAV22_RAW_SENS', 'MAV23_EXTRA2', 'MAV23_RAW_SENS', 'MAV24_EXTRA2', 'MAV24_RAW_SENS',
    'MAV25_EXTRA2', 'MAV25_RAW_SENS', 'MAV26_EXTRA2', 'MAV26_RAW_SENS', 'MAV27_EXTRA2',
    'MAV27_RAW_SENS', 'MAV28_EXTRA2', 'MAV28_RAW_SENS', 'MAV29_EXTRA2', 'MAV29_RAW_SENS',
    'MAV2_EXTRA2', 'MAV2_RAW_SENS', 'MAV30_EXTRA2', 'MAV30_RAW_SENS', 'MAV31_EXTRA2',
    'MAV31_RAW_SENS', 'MAV32_EXTRA2', 'MAV32_RAW_SENS', 'MAV3_EXTRA2', 'MAV3_RAW_SENS',
    'MAV4_EXTRA2', 'MAV4_RAW_SENS', 'MAV5_EXTRA2', 'MAV5_RAW_SENS', 'MAV6_EXTRA2',
    'MAV6_RAW_SENS', 'MAV7_EXTRA2', 'MAV7_RAW_SENS', 'MAV8_EXTRA2', 'MAV8_RAW_SENS',
    'MAV9_EXTRA2', 'MAV9_RAW_SENS', 'PRX_LOG_RAW', 'TEMP_LOG',
}


def is_display_or_log_help_key(key):
    return (key in DISPLAY_AND_LOG_HELP_KEYS or key in EXTENDED_DISPLAY_AND_LOG_KEYS
            or re.fullmatch(r'(?:MAV|SR)\d+_.+', key)
            or key.startswith(('OSD1_', 'OSD2_', 'OSD3_', 'OSD4_', 'SR0_', 'SR1_', 'SR2_', 'SR3_', 'SR4_', 'SR5_', 'SR6_', 'SR7_', 'SR8_', 'SR9_')))


class FormalBundlePackingTests(unittest.TestCase):
    def test_gzip_metadata_and_exact_xml_round_trip(self):
        # No filename/comment, mtime zero, default XFL for level six, OS unknown.
        header = bytes.fromhex('1f8b08000000000000ff')
        with catalog_module.FORMAL_BUNDLE_PATH.open('rb') as tracked:
            self.assertEqual(header, tracked.read(len(header)))
        xml = b'<parameterDescriptionBundle>\r\n<release/>\r\n</parameterDescriptionBundle>\r\n'
        with TemporaryDirectory() as directory:
            first = Path(directory) / 'first.xml.gz'
            second = Path(directory) / 'different name.xml.gz'
            catalog_module.write_formal_bundle(xml, first)
            catalog_module.write_formal_bundle(xml, second)
            packed = first.read_bytes()
            self.assertEqual(header, packed[:len(header)])
            self.assertEqual(packed, second.read_bytes())
            self.assertEqual(xml, gzip.decompress(packed))


class ParameterCatalogTests(unittest.TestCase):
    paired_battery_keys = {f'BATT{i}_{suffix}' for i in ('', *range(2, 10))
                           for suffix in ('I2C_ADDR', 'MAX_AMPS', 'AMP_OFFSET', 'AMP_PERVLT',
                                          'CURR_PIN', 'VOLT_MULT', 'VOLT_PIN')}

    @classmethod
    def setUpClass(cls):
        # Reuse the parsed read-only inputs. Mutation tests load or copy their own input.
        cls.catalog = json.loads((ROOT / 'localization/zh-Hans/parameter-translations.json').read_text(encoding='utf-8'))
        cls.bundle = catalog_module.read_formal_bundle()
        cls._generated_xml = cls._expanded_notes = None
        cls.addClassCleanup(cls.release_catalog_inputs)
        fixture = Path(__file__).with_name('fixtures') / 'parameter_expanded_review.json'
        cls.expanded_review = json.loads(fixture.read_text(encoding='utf-8'))['groups']

        with gzip.open(ROOT / 'localization/parameters/lua-reference.zh-CN.xml.gz') as f:
            cls.script_references = {
                (r.get('family'), r.get('version')): {n.get('name') for n in r.findall('note')}
                for r in ET.parse(f).getroot() if r.get('scope') == 'formal'
            }

    @classmethod
    def release_catalog_inputs(cls):
        cls.catalog = cls.bundle = cls._generated_xml = cls._expanded_notes = None

    # Cache only the two read-only products of the original inputs. Modified inputs
    # always go through the normal generator, including all other releases and notes.
    @classmethod
    def generated_xml(cls):
        if cls._generated_xml is None:
            cls._generated_xml = catalog_module.resource(cls.catalog, cls.bundle)
        return cls._generated_xml

    @classmethod
    def expanded_notes(cls):
        if cls._expanded_notes is None:
            cls._expanded_notes = catalog_module.expanded_descriptions(cls.catalog, catalog_module.index_bundle(cls.bundle))
        return cls._expanded_notes

    def bundle_for_change(self, path):
        """Copy the release containing the first matching node, preserving catalog order."""
        target = self.bundle.find(path)
        self.assertIsNotNone(target, path)
        for index, release in enumerate(self.bundle):
            if any(node is target for node in release.iter(target.tag)):
                changed = copy.copy(self.bundle)
                changed[index] = copy.deepcopy(release)
                editable = changed.find(path)
                self.assertIsNot(editable, target)
                self.assertIs(self.bundle.find(path), target)
                return changed, editable
        self.fail('No release contains ' + path)

    def script_keys(self, release):
        # Older reviewed Lua translations still belong to the original fingerprint sets.
        return self.script_references.get((release.get('family'), release.get('version')), set())

    def original_review_records(self, group, release, records):
        """Check both source-verified scopes before applying the original targeted assertions."""
        scripts = self.script_keys(release)
        records = {k: p for k, p in records.items() if k not in scripts}
        scope = f"{release.get('family')}/{release.get('version')}"
        expected = self.expanded_review[group][scope]
        added_keys = set(expected['additionalKeys'])
        self.assertLessEqual(added_keys, records.keys(), (group, scope))
        after_fixture = {
            'gps': {'GPS_COM_PORT2', *(f'GPS2_POS_{axis}' for axis in 'XYZ')},
            'ins': {f'INS{imu}_{field}' for imu in (4, 5) for field in ('USE', 'POS_X', 'POS_Y', 'POS_Z')},
            'read-only': {'STAT_RESET'},
            'attitude': {'AHRS_ORIENTATION'},
            'battery': {'BATT_WATT_MAX', *(f'BATT{i}_WATT_MAX' for i in range(2, 10)),
                        'BATT_VLT_OFFSET', *(f'BATT{i}_VLT_OFFSET' for i in range(2, 10)), *self.paired_battery_keys},
            'compass': {'COMPASS_CAL_FIT', 'COMPASS_LEARN', *(f'COMPASS_ORIENT{s}' for s in ('', '2', '3'))},
        }
        original_records = {key: record for key, record in records.items()
                            if key not in added_keys and key not in after_fixture.get(group, ())}
        added_records = {key: records[key] for key in added_keys}

        for selected, digest in ((original_records, expected['existingFingerprintSet']),
                                 (added_records, expected['additionalFingerprintSet'])):
            fingerprints = '\n'.join(
                f'{key}:{catalog_module.record_fingerprint(record)}'
                for key, record in sorted(selected.items())
            )
            self.assertEqual(digest, catalog_module.sha(fingerprints), (group, scope))
        return original_records

    def test_committed_resource_is_current_and_scoped(self):
        self.assertTrue(catalog_module.generated_matches((ROOT / 'localization/parameters/zh-CN.xml').read_bytes(), self.generated_xml()))
        sources = json.loads((ROOT / 'localization/parameters/sources.json').read_text(encoding='utf-8'))['releases']
        by_scope = {(source['family'], source['version']): source for source in sources}
        self.assertEqual(len(sources), len(by_scope))
        self.assertEqual(set(by_scope), {(release.get('family'), release.get('version')) for release in self.bundle})
        for release in self.bundle:
            source = by_scope[release.get('family'), release.get('version')]
            self.assertEqual(source['parameters'], len(list(release.iter('param'))))
            self.assertEqual(source['sourceSha256'], release.get('sourceSha256'))
            self.assertEqual(source['sourceUrl'], release.get('sourceUrl'))
            firmware = release.find('paramfile/firmware')
            self.assertEqual(source['gitSha'], release.get('gitSha'))
            self.assertEqual(source.get('sourceKind'), release.get('sourceKind'))
            if source.get('sourceKind') == 'reconstructed':
                self.assertIsNone(firmware)
                proof = source['reconstruction']
                self.assertTrue(proof['tags'] or proof['boards'])
                self.assertTrue(all(pair['gitSha'] == source['gitSha'] for pair in proof['boards']))
                self.assertRegex(proof['sourceArchiveSha256'], r'^[0-9a-f]{64}$')
                self.assertEqual(proof['vehicleGroup'], release.find('paramfile/vehicles/parameters').get('name'))
                self.assertEqual(proof['uniqueKeys'], len({p.get('name').rsplit(':', 1)[-1] for p in release.iter('param')}))
            else:
                self.assertEqual(source['gitSha'], firmware.get('git_sha'))
                self.assertEqual(source['gitTag'], firmware.get('git_tag'))

    def test_description_reuse_requires_exact_scope_record_and_library_group(self):
        bundle = ET.fromstring("""<parameterDescriptionBundle>
          <release family="Copter" version="4.7.3">
            <paramfile><libraries><parameters name="SERIAL">
              <param name="SERIAL1_BAUD" documentation="Serial speed"><field name="Range">1 9</field></param>
            </parameters></libraries></paramfile>
          </release>
          <release family="Plane" version="4.7.3">
            <paramfile><libraries><parameters name="SERIAL">
              <param name="SERIAL1_BAUD" documentation="Serial speed"><field name="Range">1 9</field></param>
            </parameters></libraries></paramfile>
          </release>
        </parameterDescriptionBundle>""")
        digest = catalog_module.record_fingerprint(bundle.find('.//param'))
        original = dict(family='Copter', parameter='SERIAL1_BAUD', field='Description',
                        versions=['4.7.3'], english='Serial speed', chinese='串口速率',
                        englishSha256=catalog_module.sha('Serial speed'), recordSha256=digest)
        reused = {'family': 'Plane', 'parameter': 'SERIAL1_BAUD', 'versions': ['4.7.3'], 'recordSha256': digest,
                  'from': {'family': 'Copter', 'version': '4.7.3'}}
        catalog = {'translations': [original], 'descriptionReuse': [reused]}
        resource = ET.fromstring(catalog_module.resource(catalog, bundle))
        candidate = resource.find("translation[@family='Plane']")
        self.assertEqual(('4.7.3', digest, '串口速率'),
                         (candidate.get('versions'), candidate.get('recordSha256'), candidate.findtext('chinese')))
        target = bundle.find("release[@family='Plane']/paramfile/libraries/parameters")
        target.set('name', 'ANOTHER_GROUP')
        with self.assertRaisesRegex(ValueError, 'parameter group changed'):
            catalog_module.resource(catalog, bundle)
        target.set('name', 'SERIAL')
        field = target.find('param/field')
        field.text = '1 8'
        with self.assertRaisesRegex(ValueError, 'source fields'):
            catalog_module.resource(catalog, bundle)
        field.text = '1 9'
        reused['versions'] = ['4.7.2']
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(catalog, bundle)
        reused['versions'] = ['4.7.3', '4.7.3']
        with self.assertRaisesRegex(ValueError, 'Duplicate translation scope'):
            catalog_module.resource(catalog, bundle)

    def test_stable_473_names_and_fingerprints_cover_all_four_osd_groups(self):
        for family in ('Copter', 'Plane'):
            scope = self.bundle.find(f"release[@family='{family}'][@version='4.7.3']")
            groups = scope.find('paramfile/libraries')
            notes = {n['parameter']: n for n in self.catalog['translations']
                     if n['family'] == family and '4.7.3' in n['versions'] and n['field'] == 'Description'}
            for screen in range(1, 5):
                records = groups.findall(f"parameters[@name='OSD{screen}_']/param")
                self.assertEqual(201, len(records))
                for record in records:
                    note = notes[record.get('name')]
                    self.assertEqual(note['english'], record.get('documentation'))
                    self.assertEqual(note['recordSha256'], catalog_module.record_fingerprint(record))

    def test_latest_plane_and_copter_have_all_channel_telemetry_descriptions(self):
        kinds = ('RAW_SENS', 'EXT_STAT', 'RC_CHAN', 'RAW_CTRL', 'POSITION', 'EXTRA1', 'EXTRA2', 'EXTRA3',
                 'PARAMS', 'ADSB', 'OPTIONS')
        expected = {f'MAV{channel}_{kind}' for channel in range(1, 33) for kind in kinds}
        for family in ('Copter', 'Plane'):
            notes = {n['parameter']: n for n in self.catalog['translations']
                     if n['family'] == family and '4.7.3' in n['versions'] and n['field'] == 'Description'}
            self.assertTrue(expected <= notes.keys())
            self.assertIn('GLOBAL_POSITION_INT', notes['MAV32_POSITION']['chinese'])
            self.assertIn('LOCAL_POSITION_NED', notes['MAV32_POSITION']['chinese'])
            self.assertIn('遥测选项', notes['MAV32_OPTIONS']['chinese'])

    def test_legacy_field_descriptions_keep_release_and_build_boundaries(self):
        for family, version, build in (('Plane', '4.3.4', 'f73e812f'),
                                       ('Plane', '4.3.7', '2d1a8a28'),
                                       ('Copter', '4.3.8', '60ebf6fb')):
            release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
            self.assertTrue(release.get('gitSha').startswith(build))
            record = catalog_module.records_by_key(release.find('paramfile'))['INS_FAST_SAMPLE']
            param = catalog_module.equivalent_record(record)[2]
            note, = [t for t in self.catalog['translations'] if t['family'] == family
                     and t['parameter'] == 'INS_FAST_SAMPLE' and version in t['versions']]
            self.assertEqual(catalog_module.record_fingerprint(param), note['recordSha256'])
            self.assertEqual(param.get('documentation'), note['english'])
            self.assertIn('快速采样', note['chinese'])

        # The 3.8.4 excerpt comes from the field build, never a version-only release.
        self.assertIsNone(self.bundle.find("release[@family='Plane'][@version='3.8.4']"))
        path = ROOT / 'localization/parameters/simulator-first-batch.xml'
        found = []
        for _, node in ET.iterparse(path):
            if node.tag != 'release':
                continue
            if node.get('family') == 'Plane' and node.get('version') == '3.8.4':
                found.append((node.get('sourceKind'), node.get('firmwareType'), node.get('gitSha')))
                note = node.find("parameterTranslations/translation[@parameter='LOG_FILE_BUFSIZE']")
                self.assertIn('DataFlash_File', note.findtext('chinese'))
                self.assertNotIn('Block 后端', note.findtext('chinese'))
            node.clear()
        self.assertEqual([('field-from-source', '255', 'e62e40a5c9f5e4a43712cd0767566f564cbd6911')], found)

    def test_scope_counts_and_held_versions(self):
        notes = self.expanded_notes()
        descriptions = {(n['family'], v, n['parameter']) for n in notes if n['field'] == 'Description' for v in n['versions']}
        self.assertEqual(370055, len(descriptions))
        self.assertEqual(26547, len({(f, p) for f, v, p in descriptions}))
        new_readonly_scopes = {
            **{('Copter', f'4.1.{patch}'): 31 for patch in range(6)},
            **{('Plane', f'4.1.{patch}'): 28 for patch in range(2, 7)},
            **{('Rover', f'4.1.{patch}'): 27 for patch in range(5)},
            ('Sub', '4.1.0'): 25,
            **{('Copter', f'4.2.{patch}'): 33 for patch in range(4)},
            **{('Plane', f'4.2.{patch}'): 30 for patch in range(3)},
            **{('Rover', f'4.2.{patch}'): 29 for patch in range(3)},
            **{('Copter', f'4.3.{patch}'): 33 for patch in range(8)},
            **{('Plane', f'4.3.{patch}'): 31 if patch in (4, 7) else 30 for patch in (*range(6), 7)},
            **{('Copter', f'4.4.{patch}'): 38 for patch in range(4)},
            **{('Plane', f'4.4.{patch}'): 35 for patch in range(4)},
            ('Rover', '4.7.1'): 42,
        }
        for (family, version), count in new_readonly_scopes.items():
            with self.subTest(family=family, version=version):
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = [p for p in release.iter('param') if p.findtext("field[@name='ReadOnly']") == 'True']
                names = {p.get('name').rsplit(':', 1)[-1] for p in records}
                self.assertEqual(count, len(names))
                self.assertTrue(all(p.findtext("field[@name='ReadOnly']") == 'True' for p in records))
                has_reset = version.startswith(('4.4.', '4.7.')) or (
                    family == 'Plane' and version in ('4.3.4', '4.3.7'))
                self.assertEqual(has_reset, 'STAT_RESET' in names)
                self.assertTrue(names <= {p for f, v, p in descriptions if (f, v) == (family, version)})
        self.assertIsNone(self.bundle.find("release[@family='Plane'][@version='4.3.6']"))
        descriptions_472 = Counter(f for f, v, p in descriptions if v == '4.7.2')
        self.assertEqual({'Copter': 5210, 'Plane': 5297, 'Rover': 5017, 'Sub': 4920, 'Tracker': 3166},
                         descriptions_472)
        expected_serial = {f'SERIAL{port}_{field}' for port in (*range(7), 8, 9)
                           for field in ('PROTOCOL', 'BAUD')}
        expected_serial.update({'SERIAL_PASS1', 'SERIAL_PASS2', 'SERIAL_PASSTIMO',
                                'SERIAL7_PROTOCOL', 'SERIAL7_BAUD'})
        expected_serial.update(f'SERIAL{port}_OPTIONS' for port in range(1, 10))
        for family in descriptions_472:
            scope = self.bundle.find(f"release[@family='{family}'][@version='4.7.2']")
            serial_group = scope.findall("paramfile/libraries/parameters[@name='SERIAL']/param")
            self.assertEqual(expected_serial, {p.get('name') for p in serial_group})
            self.assertEqual(expected_serial,
                             {p for f, v, p in descriptions if f == family and v == '4.7.2' and p.startswith('SERIAL')})
        for family in ('Copter', 'Plane'):
            keys = {p for f, v, p in descriptions if f == family and v == '4.7.2'}
            self.assertTrue({'NTF_LED_BRIGHT', 'NTF_LED_LEN', 'MAV1_POSITION', 'OSD1_FONT',
                             'LOG_FILE_BUFSIZE'} <= keys)
            self.assertTrue({'SERVO1_FUNCTION', 'RC10_MIN', 'OSD_W_BATVOLT', 'OSD_FS_SCR'} <= keys)
            self.assertNotIn('ARMING_CHECK', keys)
            self.assertIn('STAT_RESET', keys)
            scope = self.bundle.find(f"release[@family='{family}'][@version='4.7.2']")
            for screen in range(1, 5):
                self.assertEqual(201, len(scope.findall(f"paramfile/libraries/parameters[@name='OSD{screen}_']/param")))
        expected_log = {'LOG_BACKEND_TYPE', 'LOG_FILE_BUFSIZE', 'LOG_FILE_DSRMROT', 'LOG_MAV_BUFSIZE',
                        'LOG_FILE_TIMEOUT', 'LOG_FILE_MB_FREE', 'LOG_FILE_RATEMAX', 'LOG_MAV_RATEMAX',
                        'LOG_BLK_RATEMAX', 'LOG_DARM_RATEMAX', 'LOG_MAX_FILES', 'LOG_DISARMED', 'LOG_REPLAY'}
        expected_baro = {f'BARO{sensor}_{field}' for sensor in range(1, 4) for field in ('DEVID', 'GND_PRESS')}
        for family in ('Rover', 'Tracker'):
            scope = self.bundle.find(f"release[@family='{family}'][@version='4.7.2']")
            log_group = scope.findall("paramfile/libraries/parameters[@name='LOG']/param")
            self.assertEqual(expected_log, {p.get('name') for p in log_group})
            keys = {p for f, v, p in descriptions if f == family and v == '4.7.2'}
            self.assertTrue(expected_log <= keys)
            baro_group = scope.findall("paramfile/libraries/parameters[@name='BARO']/param")
            baro_inputs = {'BARO_PROBE_EXT', 'BARO_EXT_BUS', 'BARO_GND_TEMP',
                           'BARO_FLTR_RNG', 'BARO_FIELD_ELV', 'BARO_ALTERR_MAX',
                           'BARO_ALT_OFFSET', 'BARO_PRIMARY', 'BARO_OPTIONS', 'BARO1_THST_SCALE'}
            self.assertEqual(expected_baro | baro_inputs, {p.get('name') for p in baro_group})
            self.assertEqual(expected_baro, {p.get('name') for p in baro_group
                                             if p.findtext("field[@name='ReadOnly']") == 'True'})
            self.assertTrue((expected_baro | baro_inputs) <= keys)
        for family, version in (('Rover', '4.7.2'), ('Tracker', '4.7.1'), ('Tracker', '4.7.2')):
            scope = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
            records = {p.get('name'): p for p in scope.iter('param') if p.get('name') in INS_DEVICE_ID_KEYS}
            self.assertEqual(INS_DEVICE_ID_KEYS, records.keys())
            self.assertTrue(all(p.findtext("field[@name='ReadOnly']") == 'True' for p in records.values()))
            self.assertTrue(all(p.find('field[@name="Units"]') is None for p in records.values()))
            self.assertTrue(INS_DEVICE_ID_KEYS <= {p for f, v, p in descriptions if (f, v) == (family, version)})
        same_vehicle_reuse_472 = [n for n in self.catalog['descriptionReuse']
                                  if '4.7.2' in n['versions'] and n['family'] == n['from']['family']]
        self.assertTrue(any(n['parameter'] == 'FS_GCS_TIMEOUT' and n['from']['version'] == '4.7.3'
                            for n in same_vehicle_reuse_472))
        self.assertNotIn(('Copter', '4.7.1', 'LAND_SPEED'), descriptions)
        self.assertTrue({('Copter', '4.7.1', p) for p in ('RTL_CONE_SLOPE', 'LAND_SPD_MS')} <= descriptions)
        self.assertTrue({('Plane', '4.7.1', p) for p in ('TECS_CLMB_MAX', 'TECS_SINK_MIN', 'ROLL_LIMIT_DEG')} <= descriptions)

    def test_rover_463_preserves_reviewed_navigation_and_osd_descriptions(self):
        rover = [n for n in self.catalog['translations'] if n['family'] == 'Rover' and '4.6.3' in n['versions']]
        expected = {'CRUISE_SPEED', 'TURN_RADIUS', 'WP_SPEED', 'WP_RADIUS',
                    'SYSID_THISMAV', 'SYSID_MYGCS', 'GCS_PID_MASK'}
        expected.update(
            f'OSD{screen}_{item}_{field}'
            for screen in range(1, 5)
            for item in ('ATEMP', 'BATUSED', 'BAT2USED')
            for field in ('EN', 'X', 'Y')
        )
        preserved = [n for n in rover if n['parameter'] in expected]
        self.assertCountEqual(expected, [n['parameter'] for n in preserved])
        self.assertTrue(all(n['field'] == 'Description' and 'code' not in n for n in rover))
        snapshot = self.bundle.find("release[@family='Rover'][@version='4.6.3']")
        sources = json.loads((ROOT / 'localization/parameters/sources.json').read_text(encoding='utf-8'))
        [source] = [r for r in sources['releases'] if (r['family'], r['version']) == ('Rover', '4.6.3')]
        for field in ('version', 'sourceUrl', 'sourceSha256', 'gitSha'):
            self.assertEqual(snapshot.get(field), source[field])
        self.assertEqual(source['gitSha'], snapshot.find('paramfile/firmware').get('git_sha'))
        records = catalog_module.records_by_key(snapshot.find('paramfile'))
        authored = {note['parameter'] for note in rover}
        reused = [note['parameter'] for note in self.catalog['descriptionReuse']
                  if note['family'] == 'Rover' and '4.6.3' in note['versions']]
        self.assertEqual(len(rover), len(authored))
        paired = {f'BATT{i}_I2C_ADDR' for i in ('', *range(2, 10), *'ABCDEFG')}
        scripts = self.script_keys(snapshot)
        self.assertCountEqual([*authored, *reused, *paired, *scripts], records.keys())
        self.assertEqual(source['parameters'], sum(map(len, records.values())))
        self.assertEqual(paired, {name for name, definitions in records.items()
                                  if catalog_module.equivalent_record(definitions) is None})

    def test_tracker_slice_is_pinned_to_reviewed_statistics_device_ids_and_telemetry(self):
        release = self.bundle.find("release[@family='Tracker'][@version='4.7.1']")
        self.assertEqual('4.7.1', release.get('version'))
        self.assertEqual('143350e5806885fd34cd9c710cfbe6f9b758bee0260c5e081bfef6eab05e91fc', release.get('sourceSha256'))
        self.assertEqual('dbe792162d06cab66c3475fd5556bf7a120f119e', release.get('gitSha'))
        params = {p.get('name').rsplit(':', 1)[-1]: p for p in release.iter('param')}
        rate_suffixes = ('RAW_SENS', 'EXT_STAT', 'RC_CHAN', 'RAW_CTRL', 'POSITION',
                         'EXTRA1', 'EXTRA2', 'EXTRA3', 'PARAMS', 'ADSB')
        rate_keys = {f'MAV{channel}_{suffix}' for channel in range(1, 33) for suffix in rate_suffixes}
        option_keys = {f'MAV{channel}_OPTIONS' for channel in range(1, 33)}
        link_keys = {'MAV_SYSID', 'MAV_GCS_SYSID', 'MAV_GCS_SYSID_HI', 'MAV_OPTIONS', 'GCS_PID_MASK'}
        authored_keys = {'STAT_BOOTCNT', 'STAT_RUNTIME', 'STAT_FLTCNT', 'STAT_FLTTIME'} | rate_keys | option_keys | link_keys
        reviewed_groups = (
            ('battery', r'BATT\d*_.+', 281), ('servo', r'SERVO.*', 186),
            ('ins', r'INS\d*_.+', 232), ('attitude', r'(AHRS_|EK3_SRC).*', 33),
            ('compass', r'COMPASS_.*', 78), ('gps', r'GPS\d*_.+', 41),
            ('can', r'CAN_.*', 105), ('rc', r'RC[0-9]*_.+', 99),
        )
        for group, pattern, historical_count in reviewed_groups:
            records = {key: record for key, record in params.items() if re.fullmatch(pattern, key)}
            historical = self.original_review_records(group, release, records)
            self.assertEqual(historical_count, len(historical), group)
        self.assertTrue(INS_DEVICE_ID_KEYS <= params.keys())
        self.assertTrue(authored_keys <= params.keys())
        self.assertEqual('SCHED_DEBUG', params['SCHED_DEBUG'].get('name'))
        for name in option_keys:
            self.assertEqual(['0', '1', '2', '3'],
                             [bit.get('code') for bit in params[name].findall('bitmask/bit')], name)
            self.assertEqual('True', params[name].findtext("field[@name='RebootRequired']"), name)
        reviewed_rates = {t['parameter'] for t in self.catalog['translations']
                          if t['family'] == 'Tracker' and t['field'] == 'Description'
                          and {'4.7.1', '4.7.2', '4.7.3'} <= set(t['versions'])
                          and t['parameter'] in rate_keys}
        self.assertEqual(rate_keys, reviewed_rates)
        for name in rate_keys:
            units = None if name.endswith('_EXTRA2') else 'Hz'
            self.assertEqual(units, params[name].findtext("field[@name='Units']"), name)
            self.assertEqual('0 50', params[name].findtext("field[@name='Range']"), name)
            self.assertEqual('True', params[name].findtext("field[@name='RebootRequired']"), name)
        for name, units in [('STAT_BOOTCNT', None), ('STAT_RUNTIME', 's'), ('STAT_FLTCNT', None), ('STAT_FLTTIME', 's')]:
            self.assertEqual('True', params[name].findtext("field[@name='ReadOnly']"))
            self.assertEqual(units, params[name].findtext("field[@name='Units']"))
            self.assertIsNone(params[name].find('values'))
        notes = [t for t in self.catalog['translations'] if t['family'] == 'Tracker' and '4.7.1' in t['versions']
                 and t['parameter'] in authored_keys]
        self.assertEqual(len(authored_keys), len(notes))
        self.assertEqual(authored_keys, {t['parameter'] for t in notes})
        self.assertTrue(all(t['field'] == 'Description' for t in notes))
        altered, field = self.bundle_for_change("release[@family='Tracker'][@version='4.7.1']//param[@name='STAT_BOOTCNT']/field[@name='ReadOnly']")
        field.text = 'False'
        with self.assertRaises(ValueError):
            catalog_module.resource(self.catalog, altered)

    def test_link_identity_and_global_options_follow_official_scopes_and_fields(self):
        expected_modern = {'MAV_SYSID', 'MAV_GCS_SYSID', 'MAV_GCS_SYSID_HI', 'MAV_OPTIONS', 'GCS_PID_MASK'}
        expected_old = {'SYSID_THISMAV', 'SYSID_MYGCS', 'GCS_PID_MASK'}
        all_notes = self.expanded_notes()
        for family, modern_versions in (('Rover', ('4.7.2', '4.7.3')),
                                        ('Tracker', ('4.7.1', '4.7.2', '4.7.3'))):
            for version in ('4.5.7', '4.6.3') + modern_versions:
                notes = {n['parameter']: n for n in all_notes if n['family'] == family
                         and version in n['versions'] and n['parameter'] in expected_modern | expected_old}
                expected = expected_modern if version in modern_versions else expected_old
                self.assertEqual(expected, set(notes))
                self.assertTrue(all(n['field'] == 'Description' for n in notes.values()))
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                params = {p.get('name').split(':')[-1]: p for p in release.iter('param')
                          if p.get('name').split(':')[-1] in expected}
                if version == '4.5.7':
                    for key in ('SYSID_THISMAV', 'SYSID_MYGCS'):
                        self.assertTrue(any(n['family'] == family and n['parameter'] == key
                                            and '4.6.3' in n['versions']
                                            and n['recordSha256'] == notes[key]['recordSha256']
                                            for n in all_notes))
                    legacy_bits = params['GCS_PID_MASK'].findtext("field[@name='Bitmask']", '').split(',')
                    self.assertEqual([str(bit) for bit in range(8 if family == 'Rover' else 2)],
                                     [bit.split(':', 1)[0] for bit in legacy_bits])
                    continue
                if version in modern_versions:
                    self.assertEqual('1 255', params['MAV_GCS_SYSID'].findtext("field[@name='Range']"))
                    self.assertEqual('0 255', params['MAV_GCS_SYSID_HI'].findtext("field[@name='Range']"))
                    self.assertEqual(['0'], [bit.get('code') for bit in params['MAV_OPTIONS'].findall('bitmask/bit')])
                self.assertEqual(8 if family == 'Rover' else 2, len(params['GCS_PID_MASK'].findall('bitmask/bit')))

    def test_rover_and_tracker_battery_monitor_help_keeps_original_fields(self):
        notes = self.expanded_notes()
        for family, versions in (('Rover', ('4.7.2', '4.7.3')), ('Tracker', ('4.7.1', '4.7.2', '4.7.3'))):
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                params = {p.get('name'): p for p in release.iter('param') if re.fullmatch(r'BATT\d*_.+', p.get('name'))}
                scoped = {n['parameter']: n for n in notes if n['family'] == family and version in n['versions']
                          and re.fullmatch(r'BATT\d*_.+', n['parameter'])}
                common = {'BATT_VLT_OFFSET', *(f'BATT{i}_VLT_OFFSET' for i in range(2, 10))}
                scripts = self.script_keys(release)
                self.assertEqual(params.keys() - scripts, scoped.keys() | common | self.paired_battery_keys)
                self.assertTrue(self.paired_battery_keys.isdisjoint(scoped))
                for key in self.paired_battery_keys:
                    definitions = release.findall(f".//param[@name='{key}']")
                    self.assertEqual(3 if key.endswith('_I2C_ADDR') else 2, len(definitions))
                    self.assertEqual(2, len({p.get('documentation') for p in definitions}))
                self.assertTrue(common.isdisjoint(scoped))
                for key in common:
                    pair = release.findall(f".//param[@name='{key}']")
                    self.assertEqual(2, len(pair))
                    self.assertEqual({'V'}, {p.findtext("field[@name='Units']") for p in pair})
                    self.assertEqual(1, len({p.get('documentation').rstrip('.') for p in pair}))
                self.assertTrue(all(n['field'] == 'Description' for n in scoped.values()))
                params = self.original_review_records('battery', release, params)
                self.assertEqual(281, len(params))
                self.assertFalse({'BATT_IDX', 'BATT2_VOLT_MULT'} & scoped.keys())
                power_keys = {'BATT_WATT_MAX', *(f'BATT{i}_WATT_MAX' for i in range(2, 10))}
                self.assertEqual(power_keys if family == 'Rover' else set(), power_keys & scoped.keys())
                for channel in ('BATT', 'BATT2', 'BATT9'):
                    capacity = params[f'{channel}_CAPACITY']
                    timer = params[f'{channel}_LOW_TIMER']
                    low = scoped[f'{channel}_LOW_VOLT']['chinese']
                    self.assertEqual('mAh', capacity.findtext("field[@name='Units']"))
                    self.assertEqual('s', timer.findtext("field[@name='Units']"))
                    self.assertEqual('0 120', timer.findtext("field[@name='Range']"))
                    self.assertIn('持续低于', low)
                    self.assertIn(f'{channel}_LOW_TIMER', low)
                    self.assertIn(f'{channel}_FS_LOW_ACT', low)
                    critical = scoped[f'{channel}_FS_CRT_ACT']
                    action = params[f'{channel}_FS_CRT_ACT']
                    self.assertIn('严重低电量保护', critical['chinese'])
                    self.assertEqual(catalog_module.record_fingerprint(action), critical['recordSha256'])
                    self.assertTrue(action.findall('values/value'))
                    mask = params[f'{channel}_SUM_MASK']
                    self.assertEqual(list(map(str, range(9))), [bit.get('code') for bit in mask.findall('bitmask/bit')])
                    self.assertIn('本实例之后编号', scoped[f'{channel}_SUM_MASK']['chinese'])
                    self.assertIn('mL', scoped[f'{channel}_CAPACITY']['chinese'])

    def test_servo_help_preserves_each_firmware_option_table(self):
        notes = self.expanded_notes()
        fields = ('FUNCTION', 'MIN', 'MAX', 'TRIM', 'REVERSED')
        core = {f'SERVO{channel}_{field}' for channel in range(1, 33) for field in fields}
        for family, versions, count in (('Rover', ('4.7.2', '4.7.3'), 93),
                                        ('Tracker', ('4.7.1', '4.7.2', '4.7.3'), 137)):
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                params = {p.get('name').rsplit(':', 1)[-1]: p for p in release.iter('param')
                          if p.get('name').rsplit(':', 1)[-1].startswith('SERVO')}
                descriptions = {n['parameter'] for n in notes if n['family'] == family and version in n['versions']
                                and n['field'] == 'Description' and n['parameter'].startswith('SERVO')}
                self.assertEqual(params.keys(), descriptions)
                params = self.original_review_records('servo', release, params)
                self.assertEqual(184 if family == 'Rover' else 186, len(params))
                self.assertTrue(core <= params.keys())
                self.assertFalse({'SERVO_VOLZ_MASK', 'SERVO_BLH_TEST'} & params.keys())
                for channel in range(1, 33):
                    function = params[f'SERVO{channel}_FUNCTION']
                    options = {v.get('code'): v.text for v in function.findall('values/value')}
                    self.assertEqual(count, len(options))
                    self.assertEqual('Disabled', options['0'])
                    self.assertEqual('GPIO', options['-1'])
                    self.assertEqual('True', function.findtext("field[@name='RebootRequired']"))
                    for name in ('MIN', 'MAX', 'TRIM'):
                        record = params[f'SERVO{channel}_{name}']
                        self.assertEqual('800 2200', record.findtext("field[@name='Range']"))
                        self.assertEqual('PWM', record.findtext("field[@name='Units']"))
                    direction = params[f'SERVO{channel}_REVERSED']
                    self.assertEqual([('0', 'Normal'), ('1', 'Reversed')],
                                     [(v.get('code'), v.text) for v in direction.findall('values/value')])
                if family == 'Tracker':
                    for axis in ('PITCH', 'YAW'):
                        record = params[f'SERVO_{axis}_TYPE']
                        self.assertEqual([('0', 'Position'), ('1', 'OnOff'), ('2', 'ContinuousRotation')],
                                         [(v.get('code'), v.text) for v in record.findall('values/value')])

    def test_ins_help_preserves_official_records_and_holds_unresolved_metadata(self):
        held = {'INS_FAST_SAMPLE', 'INS_LOG_BAT_MASK'}
        reference = None
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        for family, versions in scopes.items():
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {record.get('name'): record for record in release.iter('param')
                           if re.fullmatch(r'INS\d*_.+', record.get('name'))}
                for imu in (4, 5):
                    use = records[f'INS{imu}_USE']
                    self.assertIn('first IMU', use.get('documentation'))
                    self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                     [(value.get('code'), value.text) for value in use.findall('values/value')])
                    for axis in 'XYZ':
                        offset = records[f'INS{imu}_POS_{axis}']
                        self.assertIn('first IMU', offset.get('documentation'))
                        self.assertEqual(('m', '-5 5', '0.01'), tuple(
                            offset.findtext(f"field[@name='{field}']") for field in ('Units', 'Range', 'Increment')))
                records = self.original_review_records('ins', release, records)
                self.assertEqual(232, len(records))
                self.assertTrue(held.isdisjoint(records))
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)
                self.assertEqual('Hz', records['INS_GYRO_FILTER'].findtext("field[@name='Units']"))
                self.assertEqual('-10 10', records['INS_POS3_X'].findtext("field[@name='Range']"))
                self.assertEqual('-5 5', records['INS_POS3_Y'].findtext("field[@name='Range']"))
                self.assertEqual(['0', '1', '2', '3', '4', '5', '6'],
                                 [bit.get('code') for bit in records['INS_HNTCH_OPTS'].findall('bitmask/bit')])

    def test_attitude_and_ekf3_help_preserve_official_choices(self):
        held = {'AHRS_TRIM_Z', 'AHRS_CUSTOM_ROLL', 'AHRS_CUSTOM_PIT', 'AHRS_CUSTOM_YAW'}
        input_kinds = ('POSXY', 'POSZ', 'VELXY', 'VELZ', 'YAW')
        expected_sources = {f'EK3_SRC{group}_{kind}' for group in (1, 2, 3) for kind in input_kinds}
        reference = None
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        for family, versions in scopes.items():
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {record.get('name'): record for record in release.iter('param')
                           if record.get('name').startswith(('AHRS_', 'EK3_SRC'))}
                options = {option.get('code'): option.text for option in records['AHRS_ORIENTATION'].findall('values/value')}
                self.assertEqual('Yaw293Pitch68Roll180', options['38'])
                self.assertNotIn('41', options)
                self.assertEqual('Custom 4.1 and older', options['100'])
                records = self.original_review_records('attitude', release, records)
                self.assertEqual(33, len(records))
                self.assertTrue(held.isdisjoint(records))
                self.assertEqual(expected_sources | {'EK3_SRC_OPTIONS'}, {k for k in records if k.startswith('EK3_SRC')})
                self.assertEqual(['0', '1', '3'], [bit.get('code') for bit in records['EK3_SRC_OPTIONS'].findall('bitmask/bit')])
                self.assertEqual(['0', '1', '2', '3', '6', '8'], [v.get('code') for v in records['EK3_SRC1_YAW'].findall('values/value')])
                self.assertEqual('rad', records['AHRS_TRIM_Y'].findtext("field[@name='Units']"))
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)

    def test_compass_help_keeps_device_ids_offsets_and_official_choices(self):
        held = {'COMPASS_DISBLMSK', 'COMPASS_LEARN'}
        held.update(f'COMPASS_CUS_{axis}' for axis in ('ROLL', 'PIT', 'YAW'))
        reference = None
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        for family, versions in scopes.items():
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {p.get('name'): p for p in release.iter('param') if p.get('name').startswith('COMPASS_')}
                for suffix in ('', '2', '3'):
                    options = {option.get('code'): option.text
                               for option in records[f'COMPASS_ORIENT{suffix}'].findall('values/value')}
                    self.assertEqual(46, len(options))
                    self.assertEqual('Yaw293Pitch68Roll180', options['38'])
                    self.assertNotIn('41', options)
                if family == 'Tracker' and version in ('4.7.1', '4.7.3'):
                    choices = records['COMPASS_LEARN'].findall('values/value')
                    self.assertEqual(['0', '2', '3'], [choice.get('code') for choice in choices])
                records = self.original_review_records('compass', release, records)
                self.assertEqual(78, len(records))
                self.assertTrue(held.isdisjoint(records))
                for suffix in ('', '2', '3', '4', '5', '6', '7', '8'):
                    self.assertEqual('True', records[f'COMPASS_DEV_ID{suffix}'].findtext("field[@name='ReadOnly']"))
                for key in ('COMPASS_EXTERNAL', 'COMPASS_EXTERN2', 'COMPASS_EXTERN3'):
                    self.assertEqual([('0', 'Internal'), ('1', 'External'), ('2', 'ForcedExternal')],
                                     [(v.get('code'), v.text) for v in records[key].findall('values/value')])
                self.assertEqual('mGauss', records['COMPASS_OFS_X'].findtext("field[@name='Units']"))
                self.assertEqual('-400 400', records['COMPASS_OFS_X'].findtext("field[@name='Range']"))
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)

    def test_gps_help_preserves_receiver_choices_axes_and_version_binding(self):
        expected_type_codes = [str(code) for code in range(27) if code not in (3, 4, 12)]
        held = {'GPS_TYPE', 'GPS_TYPE2', 'GPS_NAVFILTER', 'GPS_AUTO_CONFIG', 'GPS_DRV_OPTIONS', 'GPS_SBP_LOGMASK'}
        reference = None
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        for family, versions in scopes.items():
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {p.get('name'): p for p in release.iter('param') if re.fullmatch(r'GPS\d*_.+', p.get('name'))}
                for axis in 'XYZ':
                    antenna = records[f'GPS2_POS_{axis}']
                    self.assertIn('first GPS antenna', antenna.get('documentation'))
                    self.assertEqual(('m', '-5 5', '0.01'), tuple(
                        antenna.findtext(f"field[@name='{field}']") for field in ('Units', 'Range', 'Increment')))
                legacy_com = records['GPS_COM_PORT2']
                self.assertIn('GPS1_COM_PORT', legacy_com.get('documentation'))
                self.assertEqual(('0 10', '1', 'True', None), tuple(
                    legacy_com.findtext(f"field[@name='{field}']")
                    for field in ('Range', 'Increment', 'RebootRequired', 'Units')))
                records = self.original_review_records('gps', release, records)
                self.assertEqual(41, len(records))
                for legacy in ('GPS_MB1', 'GPS_MB2'):
                    self.assertEqual('m', records[f'{legacy}_OFS_X'].findtext("field[@name='Units']"))
                self.assertTrue(held.isdisjoint(records))
                for n in (1, 2):
                    self.assertEqual(expected_type_codes,
                                     [v.get('code') for v in records[f'GPS{n}_TYPE'].findall('values/value')])
                    self.assertEqual('True', records[f'GPS{n}_CAN_NODEID'].findtext("field[@name='ReadOnly']"))
                    self.assertEqual('ms', records[f'GPS{n}_RATE_MS'].findtext("field[@name='Units']"))
                self.assertEqual('m', records['GPS1_POS_X'].findtext("field[@name='Units']"))
                self.assertEqual(['0', '1', '2', '4'],
                                 [v.get('code') for v in records['GPS_AUTO_SWITCH'].findall('values/value')])
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)

    def test_can_help_preserves_official_numbering_choices_and_units(self):
        held = {'CAN_SLCAN_CPORT', 'CAN_SLCAN_SERNUM', *(f'CAN_D{n}_PC_ESC_BM' for n in (1, 2, 3))}
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        reference = None
        for family, versions in scopes.items():
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {p.get('name'): p for p in release.iter('param') if p.get('name').startswith('CAN_')}
                records = self.original_review_records('can', release, records)
                self.assertEqual(105, len(records))
                self.assertTrue(held.isdisjoint(records))
                for n in (1, 2, 3):
                    port = f'CAN_P{n}_'
                    driver = f'CAN_D{n}_'
                    self.assertEqual(['0', '1', '2', '3'],
                                     [v.get('code') for v in records[port + 'DRIVER'].findall('values/value')])
                    self.assertEqual('10000 1000000', records[port + 'BITRATE'].findtext("field[@name='Range']"))
                    self.assertEqual('0 127', records[driver + 'UC_S3_NOD'].findtext("field[@name='Range']"))
                    self.assertEqual('1 125', records[driver + 'UC_NODE'].findtext("field[@name='Range']"))
                    self.assertEqual('Hz', records[driver + 'UC_SRV_RT'].findtext("field[@name='Units']"))
                    self.assertEqual([str(bit) for bit in range(11)],
                                     [v.get('code') for v in records[driver + 'UC_OPTION'].findall('bitmask/bit')])
                    self.assertEqual(['0', '11', '1', '6', '8', '4', '14', '10', '12', '13', '7'],
                                     [v.get('code') for v in records[driver + 'PROTOCOL'].findall('values/value')])
                    self.assertEqual(['0', '11', '14', '10', '12', '13', '7'],
                                     [v.get('code') for v in records[driver + 'PROTOCOL2'].findall('values/value')])
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)

    def test_rc_and_rssi_help_preserve_vehicle_choices_and_held_records(self):
        channel_fields = ('MIN', 'TRIM', 'MAX', 'DZ', 'REVERSED', 'OPTION')
        channel_keys = {f'RC{n}_{field}' for n in range(1, 17) for field in channel_fields}
        common = channel_keys | {'RC_OVERRIDE_TIME', 'RC_OPTIONS', 'RC_PROTOCOLS'}
        rover_rssi = {'RSSI_TYPE', 'RSSI_ANA_PIN', 'RSSI_PIN_LOW', 'RSSI_PIN_HIGH'}
        scopes = {'Rover': ('4.7.2', '4.7.3'), 'Tracker': ('4.7.1', '4.7.2', '4.7.3')}
        for family, versions in scopes.items():
            reference = None
            for version in versions:
                release = self.bundle.find(f"release[@family='{family}'][@version='{version}']")
                records = {p.get('name'): p for p in release.iter('param')
                           if re.fullmatch(r'(RC[0-9]*|RSSI)_.+', p.get('name'))}
                expected = common | (rover_rssi | {'RC_FS_TIMEOUT'} if family == 'Rover' else set())
                records = self.original_review_records('rc', release, records)
                self.assertEqual(expected, set(records))
                for n in range(1, 17):
                    option = records[f'RC{n}_OPTION']
                    choices = [(v.get('code'), v.text) for v in option.findall('values/value')]
                    first = ('0', 'Do Nothing') if family == 'Rover' else ('103', 'EKF lane switch attempt')
                    self.assertEqual(first, choices[0])
                    self.assertEqual(102 if family == 'Rover' else 20, len(choices))
                    for field in ('MIN', 'TRIM', 'MAX', 'DZ'):
                        self.assertEqual('PWM', records[f'RC{n}_{field}'].findtext("field[@name='Units']"))
                self.assertEqual([str(bit) for bit in range(14)],
                                 [v.get('code') for v in records['RC_OPTIONS'].findall('bitmask/bit')])
                self.assertEqual('s', records['RC_OVERRIDE_TIME'].findtext("field[@name='Units']"))
                if family == 'Rover':
                    self.assertEqual([str(code) for code in range(6)],
                                     [v.get('code') for v in records['RSSI_TYPE'].findall('values/value')])
                    self.assertEqual('V', records['RSSI_PIN_LOW'].findtext("field[@name='Units']"))
                fingerprints = {key: catalog_module.record_fingerprint(record) for key, record in records.items()}
                if reference is None:
                    reference = fingerprints
                self.assertEqual(reference, fingerprints)

    def test_copter_catalog_additions_are_version_exact_read_only_descriptions(self):
        reviewed_counts = {'4.5.7': 36, '4.6.3': 36, '4.7.1': 42}
        pairs = (('GPS_CAN_NODEID1', 'GPS_CAN_NODEID2'), ('GPS1_CAN_NODEID', 'GPS2_CAN_NODEID'))
        for release in self.bundle.findall("release[@family='Copter']"):
            v = release.get('version')
            if v not in reviewed_counts:
                continue
            authored = {n['parameter'] for n in self.catalog['translations'] if n['family'] == 'Copter' and v in n['versions']}
            records = {r.get('name').split(':')[-1]: r for r in release.iter('param')
                       if r.get('name').rsplit(':', 1)[-1] in authored
                       and not is_display_or_log_help_key(r.get('name').rsplit(':', 1)[-1])
                       and not re.match(r'(?:RC[\d_]|SERVO|SERIAL|BATT|FS_|ARMING_|OSD_|RNGFND|TEMP\d)', r.get('name').rsplit(':', 1)[-1])}
            readonly = {k: r for k, r in records.items() if r.findtext("field[@name='ReadOnly']") == 'True'}
            historical = self.original_review_records('read-only', release, readonly)
            self.assertEqual(reviewed_counts[v], len(historical))
            self.assertEqual('s', readonly['STAT_RESET'].findtext("field[@name='Units']"))
            selected, held = pairs if v == '4.5.7' else pairs[::-1]
            self.assertTrue(set(selected) <= historical.keys())
            self.assertFalse(set(held) & historical.keys())
            if v == '4.5.7':
                self.assertTrue(set(held).isdisjoint(readonly))
            else:
                self.assertLessEqual(set(held), readonly.keys())
            for key, record in readonly.items():
                notes = [n for n in self.catalog['translations'] if n['family'] == 'Copter'
                         and n['parameter'] == key and v in n['versions']]
                self.assertEqual(1, len(notes))
                self.assertEqual(('Description', catalog_module.record_fingerprint(record)),
                                 (notes[0]['field'], notes[0]['recordSha256']))
                self.assertEqual(record.get('documentation'), notes[0]['english'])

    def test_plane_read_only_additions_preserve_version_and_field_identity(self):
        expected = {'4.5.7': 33, '4.6.3': 33, '4.7.1': 39}  # includes the earlier 4.6.3 BARO1
        for release in self.bundle.findall("release[@family='Plane']"):
            v = release.get('version')
            if v not in expected:
                continue
            authored = {n['parameter'] for n in self.catalog['translations'] if n['family'] == 'Plane' and v in n['versions']}
            selected = {r.get('name'): r for r in release.iter('param')
                        if r.get('name') in authored and r.findtext("field[@name='ReadOnly']") == 'True'}
            historical = self.original_review_records('read-only', release, selected)
            self.assertEqual(expected[v], len(historical))
            self.assertIn('BARO1_DEVID', historical)
            self.assertEqual(v == '4.7.1', 'ARSPD3_DEVID' in historical)
            self.assertEqual(v == '4.5.7', 'GPS_CAN_NODEID1' in historical)
            self.assertTrue({'GPS_CAN_NODEID1', 'GPS_CAN_NODEID2'} <= selected.keys())
            self.assertEqual('s', selected['STAT_RESET'].findtext("field[@name='Units']"))
            for key, record in selected.items():
                notes = [n for n in self.catalog['translations'] if n['family'] == 'Plane'
                         and n['parameter'] == key and v in n['versions']]
                self.assertEqual(1, len(notes))
                self.assertEqual(('Description', record.get('documentation'), catalog_module.record_fingerprint(record)),
                                 (notes[0]['field'], notes[0]['english'], notes[0]['recordSha256']))

    def test_sub_slice_contains_only_exact_release_read_only_statistics(self):
        reviewed = {'STAT_BOOTCNT', 'STAT_FLTTIME', 'STAT_RUNTIME', 'STAT_FLTCNT', 'STAT_DISTFLWN', 'STAT_RESET'}
        release = self.bundle.find("release[@family='Sub']")
        self.assertEqual('4.7.1', release.get('version'))
        official = {param.get('name'): param for param in release.iter('param') if param.get('name').startswith('STAT_')}
        self.assertEqual(reviewed, set(official))
        for name, param in official.items():
            self.assertEqual('True', param.find("field[@name='ReadOnly']").text)
            units = 'm' if name == 'STAT_DISTFLWN' else 's' if name.endswith('TIME') or name == 'STAT_RESET' else None
            self.assertEqual(units, param.findtext("field[@name='Units']"))
            self.assertIsNone(param.find("field[@name='Range']"))
            self.assertIsNone(param.find('values'))
        notes = [note for note in self.catalog['translations'] if note['family'] == 'Sub' and '4.7.1' in note['versions'] and note['parameter'].startswith('STAT_')]
        self.assertEqual(len(reviewed), len(notes))
        self.assertEqual(reviewed, {note['parameter'] for note in notes})
        self.assertTrue(all('4.7.1' in note['versions'] and note['field'] == 'Description' for note in notes))

        altered, field = self.bundle_for_change("release[@family='Sub']//param/field[@name='ReadOnly']")
        field.text = 'False'
        with self.assertRaises(ValueError):
            catalog_module.resource(self.catalog, altered)

    def test_sub_narrow_expansion_adds_only_unique_read_only_records(self):
        scope = self.bundle.find("release[@family='Sub'][@version='4.7.1']")
        reviewed = {'ARSPD_DEVID', 'GPS1_CAN_NODEID', 'GPS2_CAN_NODEID', 'MIS_TOTAL', 'VTX_FREQ'}
        reviewed.update(f'ARSPD{number}_DEVID' for number in range(2, 7))
        reviewed.update(f'BARO{number}_{field}' for number in range(1, 4) for field in ('DEVID', 'GND_PRESS'))
        reviewed.update(f'COMPASS_DEV_ID{number}' for number in ('', *range(2, 9)))
        reviewed.update(f'INS_{sensor}{instance}_ID' for sensor in ('ACC', 'GYR') for instance in ('', 2, 3))
        reviewed.update(f'INS{number}_{sensor}_ID' for number in (4, 5) for sensor in ('ACC', 'GYR'))
        records = {p.get('name'): p for p in scope.iter('param') if p.get('name') in reviewed}
        self.assertEqual(reviewed, records.keys())
        self.assertEqual({'GPS1_CAN_NODEID','GPS2_CAN_NODEID'}, {key for key in records if key.startswith('GPS')})
        self.assertTrue({'MIS_TOTAL','VTX_FREQ'} <= records.keys())
        self.assertIsNone(self.bundle.find("release[@family='Sub'][@version='4.6.3']"))
        for key, record in records.items():
            notes = [n for n in self.catalog['translations']
                     if n['family'] == 'Sub' and n['parameter'] == key and '4.7.1' in n['versions']]
            self.assertEqual(1, len(notes))
            self.assertEqual('True', record.findtext("field[@name='ReadOnly']"))
            self.assertEqual(('Description', catalog_module.record_fingerprint(record)),
                             (notes[0]['field'], notes[0]['recordSha256']))
            self.assertIn('4.7.1', notes[0]['versions'])

    def original_display_catalog_releases(self):
        return [release for release in self.bundle if release.get("family") in ("Copter", "Plane", "Sub")
                and release.get("version") in ("4.5.7", "4.6.3", "4.7.1")]

    def test_osd_sidebar_geometry_positions_preserve_spacing_direction(self):
        selected = {'OSD_SB_H_OFS':('0 20','列','右侧'), 'OSD_SB_V_EXT':('0 10','行','等量')}
        for release in self.original_display_catalog_releases():
            f,v = release.get('family'),release.get('version')
            records = {r.get('name'):r for r in release.iter('param') if r.get('name') in selected}
            self.assertEqual(set() if f=='Tracker' or v=='4.5.7' else set(selected),set(records))
            for key,r in records.items():
                expected,unit,detail = selected[key]
                self.assertEqual(expected,r.findtext("field[@name='Range']"))
                self.assertIsNone(r.find("field[@name='Units']"))
                notes = [n for n in self.catalog['translations'] if n['family']==f and n['parameter']==key and v in n['versions']]
                self.assertEqual(1,len(notes))
                self.assertEqual(('Description',r.get('documentation'),catalog_module.record_fingerprint(r)),
                                 (notes[0]['field'],notes[0]['english'],notes[0]['recordSha256']))
                self.assertIn(unit,notes[0]['chinese'])
                self.assertIn(detail,notes[0]['chinese'])

    def test_imu_logging_help_keeps_diagnostic_sampling_semantics(self):
        keys = {'INS_LOG_BAT_CNT', 'INS_LOG_BAT_LGIN', 'INS_LOG_BAT_LGCT'}
        for release in self.original_display_catalog_releases():
            f, v = release.get('family'), release.get('version')
            records = {r.get('name'): r for r in release.iter('param') if r.get('name') in keys}
            self.assertEqual(keys, set(records))
            self.assertEqual('True', records['INS_LOG_BAT_CNT'].findtext("field[@name='RebootRequired']"))
            self.assertEqual('ms', records['INS_LOG_BAT_LGIN'].findtext("field[@name='Units']"))
            self.assertEqual('32', records['INS_LOG_BAT_CNT'].findtext("field[@name='Increment']"))
            for key, r in records.items():
                hints = [n for n in self.catalog['translations'] if n['parameter'] == key and n['family'] == f and v in n['versions']]
                self.assertEqual(1, len(hints))
                self.assertEqual(('Description',r.get('documentation'),catalog_module.record_fingerprint(r)),
                                 (hints[0]['field'],hints[0]['english'],hints[0]['recordSha256']))
                self.assertIsNone(r.find("field[@name='ReadOnly']"))
                if key.endswith('LGCT'):
                    self.assertIn('INS_LOG_BAT_LGIN', hints[0]['chinese'])

    def test_osd_message_time_help_preserves_range_and_source_metadata(self):
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            rows = [r for r in release.iter('param') if r.get('name') in OSD_MESSAGE_TIME_HELP_KEYS]
            self.assertEqual(1, len(rows))
            row = rows[0]
            self.assertEqual('1 20', row.findtext("field[@name='Range']"))
            self.assertIsNone(row.findtext("field[@name='Units']"))
            self.assertEqual([], row.findall('values/value'))
            notes = [n for n in self.catalog['translations'] if n['family'] == family
                     and version in n['versions'] and n['parameter'] in OSD_MESSAGE_TIME_HELP_KEYS]
            self.assertEqual(1, len(notes))
            english = row.get('documentation')
            self.assertEqual('Sets message duration seconds', english)
            self.assertEqual(('Description', english, catalog_module.record_fingerprint(row)),
                             (notes[0]['field'], notes[0]['english'], notes[0]['recordSha256']))
            self.assertEqual('设置 OSD 消息在屏幕上的显示时长，单位为秒。', notes[0]['chinese'])

    def test_storage_help_does_not_collapse_identical_text_with_different_range(self):
        names = {'LOG_MAX_FILES','LOG_FILE_MB_FREE'}
        seen = set()
        for release in self.original_display_catalog_releases():
            f, v = release.get('family'), release.get('version')
            rows = {r.get('name'): r for r in release.iter('param') if r.get('name') in names}
            self.assertEqual(names, set(rows))
            maximum, free = rows['LOG_MAX_FILES'], rows['LOG_FILE_MB_FREE']
            self.assertEqual(('2 500', 'True'), (maximum.findtext("field[@name='Range']"), maximum.findtext("field[@name='RebootRequired']")))
            self.assertEqual(('10 1000' if v in ('4.5.7','4.6.3') else '2 1000','MB'),
                             (free.findtext("field[@name='Range']"), free.findtext("field[@name='Units']")))
            seen.add(catalog_module.record_fingerprint(free))
            for key, r in rows.items():
                entries = [n for n in self.catalog['translations'] if n['family'] == f and v in n['versions'] and n['parameter'] == key]
                self.assertEqual(1, len(entries))
                self.assertEqual(('Description',r.get('documentation'),catalog_module.record_fingerprint(r)),
                                 (entries[0]['field'],entries[0]['english'],entries[0]['recordSha256']))
        self.assertEqual(2, len(seen))

    def test_logger_descriptions_preserve_bitmask_formats_and_zero_rate_meanings(self):
        bits = [('0', 'File'), ('1', 'MAVLink'), ('2', 'Block')]
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            with self.subTest(family=family, version=version):
                notes = [n for n in self.catalog['translations'] if n['family'] == family
                         and version in n['versions'] and n['parameter'] in LOGGER_BACKEND_HELP_KEYS]
                self.assertCountEqual(LOGGER_BACKEND_HELP_KEYS, [n['parameter'] for n in notes])
                self.assertTrue(all(n['field'] == 'Description' for n in notes))
                chinese = {n['parameter']: n['chinese'] for n in notes}

                group = release.find("paramfile/libraries/parameters[@name='LOG']")
                rows = {p.get('name'): p for p in group.findall('param')}
                backend = rows['LOG_BACKEND_TYPE']
                self.assertEqual('0:File,1:MAVLink,2:Block', backend.findtext("field[@name='Bitmask']"))
                self.assertEqual([] if version == '4.5.7' else bits,
                                 [(bit.get('code'), bit.text) for bit in backend.findall('bitmask/bit')])
                self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                 [(v.get('code'), v.text) for v in rows['LOG_FILE_DSRMROT'].findall('values/value')])
                self.assertIn('LOG_DISARMED', chinese['LOG_FILE_DSRMROT'])
                self.assertEqual('kB', rows['LOG_MAV_BUFSIZE'].findtext("field[@name='Units']"))
                self.assertEqual('s', rows['LOG_FILE_TIMEOUT'].findtext("field[@name='Units']"))
                for key in sorted(k for k in LOGGER_BACKEND_HELP_KEYS if k.endswith('_RATEMAX')):
                    self.assertEqual(('Hz', '0 1000', '0.1'), tuple(
                        rows[key].findtext(f"field[@name='{name}']") for name in ('Units', 'Range', 'Increment')))
                    self.assertIn('沿用' if key == 'LOG_DARM_RATEMAX' else '关闭此项限速', chinese[key])

    def test_file_log_buffer_keeps_versioned_units_and_limits(self):
        expected = {
            '4.5.7': (None, None, None, '本版说明列出的上限为 64 千字节'),
            '4.6.3': ('kB', 'kilobytes', '4 200', '以 kB 计'),
            '4.7.1': ('KiB', 'kibibytes', '4 200', '以 KiB 计'),
        }
        signatures = {}
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            with self.subTest(family=family, version=version):
                row = release.find("paramfile/libraries/parameters[@name='LOG']/param[@name='LOG_FILE_BUFSIZE']")
                note, = [n for n in self.catalog['translations'] if n['family'] == family
                         and n['parameter'] == 'LOG_FILE_BUFSIZE' and version in n['versions']]
                fields = tuple(row.findtext(f"field[@name='{key}']") for key in ('Units', 'UnitText', 'Range'))
                self.assertEqual(expected[version][:3], fields)
                self.assertIn(expected[version][3], note['chinese'])
                if version == '4.5.7':
                    self.assertIn('PixHawk 至少需要 4 千字节', note['chinese'])
                self.assertEqual(('Description', row.get('documentation'), catalog_module.record_fingerprint(row)),
                                 (note['field'], note['english'], note['recordSha256']))
                signatures[family, version] = note['englishSha256'], note['recordSha256']
        for family in ('Copter', 'Plane'):
            older, newer = signatures[family, '4.6.3'], signatures[family, '4.7.1']
            self.assertEqual(older[0], newer[0])
            self.assertNotEqual(older[1], newer[1])

    def test_sub_log_descriptions_keep_options_and_replay_conditions(self):
        group = self.bundle.find("release[@family='Sub'][@version='4.7.1']/paramfile/libraries/parameters[@name='LOG']")
        basic = [('0', 'Disabled'), ('1', 'Enabled')]
        expected = {
            'LOG_DISARMED': (basic + [('2', 'Disabled on USB connection'), ('3', 'Discard log on reboot if never armed')],
                             ('检测到 USB 连接时除外', '始终未解锁', '文件系统后端', '下次启动')),
            'LOG_REPLAY': (basic, ('EKF2 和 EKF3', '飞行前数据', 'LOG_DISARMED 必须设为 1 或 2')),
        }
        for key, (options, conditions) in expected.items():
            with self.subTest(key=key):
                row = group.find(f"param[@name='{key}']")
                note, = [n for n in self.catalog['translations']
                         if n['family'] == 'Sub' and '4.7.1' in n['versions'] and n['parameter'] == key]
                self.assertEqual(('Description', row.get('documentation'), catalog_module.record_fingerprint(row)),
                                 (note['field'], note['english'], note['recordSha256']))
                self.assertEqual(options, [(v.get('code'), v.text) for v in row.findall('values/value')])
                for condition in conditions:
                    self.assertIn(condition, note['chinese'])

    def test_onboard_display_help_preserves_four_choices_and_documented_default(self):
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            rows = [r for r in release.iter('param') if r.get('name') in ONBOARD_DISPLAY_HELP_KEYS]
            self.assertEqual(1, len(rows))
            row = rows[0]
            self.assertEqual([('0','Disable'),('1','ssd1306'),('2','sh1106'),('10','SITL')],
                             [(value.get('code'), value.text) for value in row.findall('values/value')])
            notes = [n for n in self.catalog['translations'] if n['family'] == family
                     and version in n['versions'] and n['parameter'] in ONBOARD_DISPLAY_HELP_KEYS]
            self.assertEqual(1, len(notes))
            english = row.get('documentation')
            self.assertIn('Disabled by default.', english)
            self.assertEqual(('Description', english, catalog_module.record_fingerprint(row)),
                             (notes[0]['field'], notes[0]['english'], notes[0]['recordSha256']))
            self.assertEqual('选择板载 I²C 显示屏的类型。默认禁用。', notes[0]['chinese'])

    def test_osd_fonts_keep_each_screen_and_its_backend(self):
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            notes = [n for n in self.catalog['translations'] if n['family'] == family
                     and version in n['versions'] and n['parameter'] in OSD_FONT_KEYS]
            self.assertCountEqual(OSD_FONT_KEYS, [n['parameter'] for n in notes])
            self.assertTrue(all(n['field'] == 'Description' for n in notes))
            chinese = {n['parameter']: n['chinese'] for n in notes}
            groups = release.find('paramfile/libraries')
            general = groups.find("parameters[@name='OSD']/param[@name='OSD_FONT']")
            self.assertEqual([('field', 'RebootRequired', 'True')],
                             [(c.tag, c.get('name'), c.text) for c in general])
            self.assertIn('可用字体', chinese['OSD_FONT'])
            self.assertIn('重启', chinese['OSD_FONT'])
            self.assertNotIn('21', chinese['OSD_FONT'])
            for screen, key in enumerate(OSD_SCREEN_FONT_KEYS, 1):
                row = groups.find(f"parameters[@name='OSD{screen}_']/param[@name='{key}']")
                self.assertEqual([('field', 'Range', '0 21')], [(c.tag, c.get('name'), c.text) for c in row])
                self.assertIn(f'第 {screen} 屏', chinese[key])
                self.assertIn('仅适用于 MSP DisplayPort', chinese[key])

    def test_scheduler_debug_reports_only_exact_diagnostic_modes(self):
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            matches = [row for row in release.iter('param') if row.get('name') == 'SCHED_DEBUG']
            self.assertEqual(1, len(matches))
            row = matches[0]
            self.assertEqual([('0', 'Disabled'), ('2', 'ShowSlips'), ('3', 'ShowOverruns')],
                             [(value.get('code'), value.text) for value in row.findall('values/value')])
            self.assertFalse(row.findall('field'))
            notes = [n for n in self.catalog['translations'] if n['family'] == family and version in n['versions']
                     and n['parameter'] == 'SCHED_DEBUG']
            self.assertEqual(1, len(notes))
            self.assertEqual(('Description', row.get('documentation'), catalog_module.record_fingerprint(row)),
                             (notes[0]['field'], notes[0]['english'], notes[0]['recordSha256']))
            self.assertTrue(all(s in notes[0]['chinese'] for s in ('ShowSlips', 'ShowOverruns', 'CPU 负载', '任务表')))
        changed, field = self.bundle_for_change(".//param[@name='SCHED_DEBUG']/values/value[@code='2']")
        field.text = 'Changed'
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(self.catalog, changed)

    def test_source_changes_cannot_automatically_reapprove_notes(self):
        for change in ('English', 'Range', 'Unit'):
            source, param = self.bundle_for_change('.//param')
            if change == 'English':
                param.set('documentation', param.get('documentation') + ' changed')
            else:
                field = next(f for f in param.findall('field') if f.get('name') == ('Range' if change == 'Range' else 'Units'))
                field.text += ' changed'
            with self.assertRaises(ValueError):
                catalog_module.resource(self.catalog, source)

    def test_equivalent_definitions_require_matching_field_and_group(self):
        bundle = ET.fromstring(
            '<releases><release family="Copter" version="4.7.3"><paramfile>'
            '<libraries><parameters name="Regulator">'
            '<param name="GAIN" documentation="Gain"><field name="Range">0 1</field></param>'
            '</parameters></libraries></paramfile></release></releases>')
        group = next(bundle.iter('parameters'))
        record = group.find('param')
        duplicate = copy.deepcopy(record)
        group.append(duplicate)
        note = {'family': 'Copter', 'versions': ['4.7.3'], 'parameter': 'GAIN',
                'field': 'Description', 'english': 'Gain', 'englishSha256': catalog_module.sha('Gain'),
                'recordSha256': catalog_module.record_fingerprint(record), 'chinese': '增益。'}
        catalog = {'translations': [note]}
        translated = ET.fromstring(catalog_module.resource(catalog, bundle))
        self.assertEqual(1, len(translated.findall('translation')))
        self.assertEqual(2, len(group.findall('param')))
        duplicate.find('field').text = '0 2'
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(catalog, bundle)
        duplicate.find('field').text = '0 1'
        group.remove(duplicate)
        folder = next(bundle.iter('libraries'))
        ET.SubElement(folder, 'parameters', name='DifferentRegulator').append(duplicate)
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(catalog, bundle)

    def test_duplicate_scope_requires_review(self):
        translations = [*self.catalog['translations'], self.catalog['translations'][0]]
        catalog = dict(self.catalog, translations=translations)
        with self.assertRaises(ValueError):
            catalog_module.resource(catalog, self.bundle)

    def test_stock_ui_dispatch_and_overlay_are_strictly_scoped(self):
        view = (ROOT / 'GCSViews/ConfigurationView/ConfigRawParams.cs').read_text(encoding='utf-8')
        overlay = (ROOT / 'GCSViews/ConfigurationView/ConfigRawParams.ParameterDescriptions.cs').read_text(encoding='utf-8')
        self.assertIn('string.Equals(CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.Ordinal)', overlay)
        prepare = overlay.split('private void PrepareParameterDescriptions()', 1)[1].split('private void ResetParameterDescriptionRows()', 1)[0]
        self.assertLess(prepare.index('if (!UseEnhancedParameterDescriptions)'), prepare.index('var vehicle'))
        # Neither lazy catalogue construction nor cache/network reads may block the UI.
        background = prepare.index('Task.Run(async () =>')
        self.assertLess(prepare.index('return;'), background)
        self.assertLess(background, prepare.index('var store = DescriptionStore.Value;'))
        self.assertLess(prepare.index('store.Bundled(context)'), prepare.index('await store.LoadAsync(context)'))
        post = overlay.split('private void PostDescriptionSnapshot(', 1)[1].split('private void ResetParameterDescriptionRows()', 1)[0]
        self.assertLess(post.index('BeginInvoke'), post.index('filterList(txt_search.Text)'))
        self.assertLess(post.index('!IsCurrentDescriptionSession(current)'), post.index('filterList(txt_search.Text)'))
        exact = overlay.split('private ParameterDescriptionText ExactDescription(', 1)[1].split('private ParameterDescriptionText ReadParameterDescription(', 1)[0]
        self.assertLess(exact.index('if (!UseEnhancedParameterDescriptions'), exact.index('DescriptionCatalog.Value.Present'))
        choice = overlay.split('private List<KeyValuePair<int, string>> BilingualParameterOptions(', 1)[1]
        self.assertLess(choice.index('if (!UseEnhancedParameterDescriptions) return original'), choice.index('DescriptionCatalog.Value'))
        self.assertIn('new KeyValuePair<int, string>(option.Key,', choice)
        self.assertIn('Task.Run(() => LoadMetadataAndUpdateCells(rowsToLoad, firmware));', view)
        stock = view.split('private void LoadMetadataAndUpdateCells(', 1)[1].split('private void LoadEnhancedMetadataAndUpdateCells(', 1)[0]
        self.assertNotIn('DescriptionCatalog', stock)
        self.assertIn('ParameterMetaDataRepository.GetParameterMetaData', stock)
        self.assertIn('capturedRow.Cells[Units.Index].Value = capturedUnits;', stock)
        self.assertIn('capturedRow.Cells[Desc.Index].Value = capturedDesc;', stock)
        self.assertIn('cmb.DataSource = UseEnhancedParameterDescriptions ? BilingualParameterOptions(param_name, options) : options;', view)

    def test_compact_bundle_preserves_leaf_text_and_record_identity(self):
        bundle = ET.fromstring('''<releases>
          <release family="Plane" version="4.7.3">
            <paramfile><libraries><parameters name="TEST">
              <param name="TEST_1" documentation="description  with spaces">
                <field name="Units"> m/s </field>
                <field name="Range">0   25</field>
                <field name="Empty"> </field>
                <values><value code="5">  low </value><value code="1"> high </value></values>
                <bitmask><bit code="3"> enabled </bit><bit code="0"> disabled </bit></bitmask>
              </param>
            </parameters></libraries></paramfile>
          </release>
        </releases>''')
        [original] = bundle.findall('.//param')
        fingerprint = catalog_module.record_fingerprint(original)
        compact = catalog_module.bundle_resource(bundle)
        restored = ET.fromstring(compact)
        [record] = restored.findall('.//param')
        self.assertEqual(fingerprint, catalog_module.record_fingerprint(record))
        self.assertEqual('description  with spaces', record.get('documentation'))
        self.assertEqual([' m/s ', '0   25', ' '], [field.text for field in record.findall('field')])
        self.assertEqual([('5', '  low '), ('1', ' high ')],
                         [(value.get('code'), value.text) for value in record.findall('values/value')])
        self.assertEqual([('3', ' enabled '), ('0', ' disabled ')],
                         [(bit.get('code'), bit.text) for bit in record.findall('bitmask/bit')])
        self.assertEqual(compact, catalog_module.bundle_resource(restored))

    def test_generated_eol_check_accepts_only_crlf_or_lf(self):
        expected = self.generated_xml()
        self.assertTrue(catalog_module.generated_matches(expected.replace(b'\n', b'\r\n'), expected))
        for original, replacement in ((b'\n', b'\r'), (b'parameterTranslations', b'parameterTranslationx'),
                                      (b'  <translation', b' <translation')):
            self.assertFalse(catalog_module.generated_matches(expected.replace(original, replacement), expected))


    def test_local_diagnostic_log_help_preserves_each_version_fields(self):
        count=0
        for release in self.original_display_catalog_releases():
            f,v=release.get('family'),release.get('version')
            expected=LOCAL_DIAGNOSTIC_LOG_HELP_KEYS-({'PRX_LOG_RAW'} if f=='Plane' else set())
            records={r.get('name'):r for r in release.iter('param') if r.get('name') in expected}
            self.assertEqual(expected,records.keys())
            for k,r in records.items():
                [n]=[n for n in self.catalog['translations'] if n['family']==f and n['parameter']==k and v in n['versions']]
                self.assertEqual(('Description',r.get('documentation'),catalog_module.record_fingerprint(r)),
                                 (n['field'],n['english'],n['recordSha256']))
                count+=1
            options=[(x.get('code'),x.text) for x in records['TEMP_LOG'].findall('values/value')]
            self.assertEqual(['0','1'] if v=='4.5.7' else ['0','1','2'],[k for k,_ in options])
        self.assertEqual(25,count)
        mutated, value = self.bundle_for_change(".//param[@name='TEMP_LOG']/values/value[@code='1']")
        value.text='changed logging option'
        with self.assertRaisesRegex(ValueError,'requires manual review'):
            catalog_module.resource(self.catalog,mutated)

    def test_osd_attitude_display_help_is_scoped_and_preserves_options(self):
        expected = {'COMPASS': '显示罗盘方位刻度。', 'HORIZON': '显示人工地平线。', 'SIDEBARS': '显示人工地平线的两侧边栏。', 'ROLL': '显示相对水平面偏转的横滚角，单位为度。', 'PITCH': '显示相对水平面的俯仰角，单位为度。'}
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            with self.subTest(family=family, version=version):
                records = {p.get('name').rsplit(':', 1)[-1]: p for p in release.iter('param')
                           if p.get('name').rsplit(':', 1)[-1] in OSD_ATTITUDE_DISPLAY_HELP_KEYS}
                rows = [n for n in self.catalog['translations'] if n['family'] == family
                        and version in n['versions'] and n['parameter'] in OSD_ATTITUDE_DISPLAY_HELP_KEYS]
                self.assertEqual(OSD_ATTITUDE_DISPLAY_HELP_KEYS, records.keys())
                self.assertCountEqual(OSD_ATTITUDE_DISPLAY_HELP_KEYS, [n['parameter'] for n in rows])
                for note in rows:
                    key = note['parameter']
                    record = records[key]
                    self.assertEqual('Description', note['field'])
                    self.assertEqual(record.get('documentation'), note['english'])
                    self.assertEqual(catalog_module.record_fingerprint(record), note['recordSha256'])
                    self.assertEqual(expected[key.split('_', 1)[1][:-3]], note['chinese'])
                    self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                     [(v.get('code'), v.text) for v in record.findall('./values/value')])

    def test_osd_battery_usage_bar_enable_fails_closed_if_source_options_change(self):
        for release in self.original_display_catalog_releases():
            records = {r.get('name'): r for r in release.iter('param') if r.get('name') in OSD_BATTERY_BAR_ENABLE_KEYS}
            self.assertEqual(OSD_BATTERY_BAR_ENABLE_KEYS, records.keys())
            for r in records.values():
                self.assertEqual('Displays battery usage bar (MSP OSD only)', r.get('documentation'))
                self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                 [(a.get('code'), a.text) for a in r.findall('values/value')])
        changed, field = self.bundle_for_change(".//param[@name='OSD1_BATTBAR_EN']/values/value[@code='1']")
        field.text = 'Changed'
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(self.catalog, changed)

    def test_osd_battery_usage_bar_position_source(self):
        for release in self.original_display_catalog_releases():
            records = {r.get('name'): r for r in release.iter('param') if r.get('name') in OSD_BATTERY_BAR_POSITION_KEYS}
            self.assertEqual(OSD_BATTERY_BAR_POSITION_KEYS, records.keys())
            for k, r in records.items():
                self.assertEqual('0 59' if k.endswith('_X') else '0 21', r.findtext("field[@name='Range']"))
                self.assertFalse(r.findall('values'))
                self.assertIsNone(r.find("field[@name='Units']"))

    def test_osd_cellvolt_is_a_display_only_three_record_group(self):
        for release in self.original_display_catalog_releases():
            records = {p.get('name'): p for p in release.iter('param') if p.get('name') in OSD_MSP_CELL_VOLTAGE_HELP_KEYS}
            self.assertEqual(OSD_MSP_CELL_VOLTAGE_HELP_KEYS, records.keys())
            for key, record in records.items():
                self.assertIsNone(record.find("field[@name='Units']"))
                if key.endswith('_EN'):
                    self.assertEqual('Displays average cell voltage (MSP OSD only)', record.get('documentation'))
                    self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                     [(v.get('code'), v.text) for v in record.findall('values/value')])
                else:
                    self.assertEqual('0 59' if key.endswith('_X') else '0 21', record.findtext("field[@name='Range']"))
                    self.assertFalse(record.findall('values'))
        changed, field = self.bundle_for_change(".//param[@name='OSD1_CELLVOLT_X']/field[@name='Range']")
        field.text = '0 60'
        with self.assertRaisesRegex(ValueError, 'requires manual review'):
            catalog_module.resource(self.catalog, changed)

    def test_osd_gps_display_help_is_scoped_and_preserves_options(self):
        expected = {'GPSLAT': '显示 GPS 纬度。', 'GPSLONG': '显示 GPS 经度。',
                    'SATS': '显示已搜到的卫星数量。', 'HDOP': '显示水平精度因子（HDOP）。'}
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            with self.subTest(family=family, version=version):
                records = {p.get('name').rsplit(':', 1)[-1]: p for p in release.iter('param')
                           if p.get('name').rsplit(':', 1)[-1] in OSD_GPS_DISPLAY_HELP_KEYS}
                rows = [n for n in self.catalog['translations'] if n['family'] == family
                        and version in n['versions'] and n['parameter'] in OSD_GPS_DISPLAY_HELP_KEYS]
                self.assertEqual(OSD_GPS_DISPLAY_HELP_KEYS, records.keys())
                self.assertCountEqual(OSD_GPS_DISPLAY_HELP_KEYS, [n['parameter'] for n in rows])
                for note in rows:
                    key = note['parameter']
                    record = records[key]
                    self.assertEqual('Description', note['field'])
                    self.assertEqual(record.get('documentation'), note['english'])
                    self.assertEqual(catalog_module.record_fingerprint(record), note['recordSha256'])
                    self.assertEqual(expected[key.split('_')[1]], note['chinese'])
                    self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                     [(v.get('code'), v.text) for v in record.findall('./values/value')])

    def test_osd_power_display_help_is_scoped_and_preserves_options(self):
        expected = {
            'BAT_VOLT': '显示主电池电压。', 'BAT2_VLT': '显示第二块电池的电压。',
            'RESTVOLT': '显示主电池的静置电压。', 'CURRENT': '显示主电池电流。',
            'CURRENT2': '显示第二块电池的电流。', 'POWER': '显示功率（仅限 MSP OSD）。',
        }
        for release in self.original_display_catalog_releases():
            family, version = release.get('family'), release.get('version')
            with self.subTest(family=family, version=version):
                records = {p.get('name').rsplit(':', 1)[-1]: p for p in release.iter('param')
                           if p.get('name').rsplit(':', 1)[-1] in OSD_POWER_DISPLAY_HELP_KEYS}
                rows = [n for n in self.catalog['translations'] if n['family'] == family
                        and version in n['versions'] and n['parameter'] in OSD_POWER_DISPLAY_HELP_KEYS]
                self.assertEqual(OSD_POWER_DISPLAY_HELP_KEYS, records.keys())
                self.assertCountEqual(OSD_POWER_DISPLAY_HELP_KEYS, [n['parameter'] for n in rows])
                for note in rows:
                    key = note['parameter']
                    record = records[key]
                    self.assertEqual('Description', note['field'])
                    self.assertEqual(record.get('documentation'), note['english'])
                    self.assertEqual(catalog_module.record_fingerprint(record), note['recordSha256'])
                    self.assertEqual(expected[key.split('_', 1)[1][:-3]], note['chinese'])
                    self.assertEqual([('0', 'Disabled'), ('1', 'Enabled')],
                                     [(v.get('code'), v.text) for v in record.findall('./values/value')])

if __name__ == '__main__':
    unittest.main()
