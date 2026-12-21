"""Bilingual action painting must leave command selection strings untouched."""
import json
from pathlib import Path
import re
import unittest
ROOT = Path(__file__).resolve().parents[3]
class ActionDisplayTranslationTest(unittest.TestCase):
    def test_action_enum_has_translations(self):
        source = (ROOT / 'GCSViews/FlightData.cs').read_text()
        names = re.search(r'public enum actions\s*\{([^}]+)', source).group(1)
        catalog = json.loads((ROOT / 'localization/zh-Hans/code-translations.json').read_text())
        for name in re.findall(r'\b\w+\b', names):
            self.assertIn(name, catalog)
            self.assertNotEqual(name, catalog[name])
    def test_owner_drawing_does_not_replace_protocol_selection(self):
        source = (ROOT / 'Controls/FlightDataActions.cs').read_text()
        for combo in ('cmbAction', 'cmbModes', 'cmbMount'):
            self.assertIn(f'ComboBoxCaptions.Attach({combo}, DisplayCommandLabel)', source)
        method = (ROOT / 'Controls/ComboBoxCaptions.cs').read_text()
        self.assertIn('DrawMode.OwnerDrawFixed', method)
        self.assertIn('combo.GetItemText(combo.Items[e.Index])', method)
        self.assertNotRegex(method, r'combo\.(Text|SelectedValue|SelectedItem|DataSource|DisplayMember)\s*=')
        self.assertNotIn('.Format +=', method)
        actions = (ROOT / 'GCSViews/FlightData.cs').read_text()
        self.assertIn('setMode(flightDataActions1.CMB_modes.Text)', actions)
        self.assertIn('flightDataActions1.CMB_action.Text == actions.Terminate_Flight.ToString()', actions)
    def test_transport_labels_keep_port_names_and_protocol_keys(self):
        helper = (ROOT / 'Controls/ComboBoxCaptions.cs').read_text()
        self.assertIn('default:\n                    return value;', helper)
        catalog = json.loads((ROOT / 'localization/zh-Hans/code-translations.json').read_text())
        for file in ('Controls/MovingBase.cs', 'Controls/SerialOutputNMEA.cs',
                     'GCSViews/ConfigurationView/ConfigSerialInjectGPS.cs'):
            code = (ROOT / file).read_text()
            self.assertIn('ComboBoxCaptions.LocalizePortList(CMB_serialport)', code)
            keys = re.findall(r'CMB_serialport\.Items\.Add\("((?:TCP|UDP) [^"]+)"\)', code)
            self.assertIn('TCP Client', keys)
            self.assertIn('UDP Client', keys)
            for key in keys:
                self.assertIn(f'case "{key}":', helper)
                self.assertNotEqual(catalog[key], key)
    def test_actual_metadata_and_builtin_formatted_mode_names(self):
        import xml.etree.ElementTree as ET
        source = (ROOT / 'ExtLibs/ArduPilot/Common.cs').read_text()
        acronyms = set(re.findall(r'"([^"\n]+)"', source.split('ModeAcronyms =')[1].split('};')[0]))
        def formatted(name):
            return ' '.join(part.upper() if part.upper() in acronyms else part[:1].upper() + part[1:].lower()
                            for part in name.replace('_', ' ').split(' '))
        names = []
        metadata = ET.parse(ROOT / 'ParameterMetaDataBackup.xml')
        for firmware, key in [('ArduCopter2', 'FLTMODE1'), ('ArduPlane', 'FLTMODE1'), ('ArduRover', 'MODE1')]:
            values = metadata.findtext(firmware + '/' + key + '/Values')
            self.assertTrue(values, firmware)
            names.extend(item.split(':', 1)[1] for item in values.split(','))
        # The backup predates modes such as Plane AUTOLAND and Rover Dock.
        # This frozen official metadata snapshot keeps their actual names/values covered offline.
        recent = json.loads((ROOT / 'scripts/ci/tests/fixtures/flight_mode_metadata.json').read_text())
        by_vehicle = {firmware['vehicle']: {mode['value']: mode['name'] for mode in firmware['modes']}
                      for firmware in recent['firmwares']}
        self.assertEqual(by_vehicle['ArduPlane'][26], 'AUTOLAND')
        self.assertEqual(by_vehicle['Rover'][8], 'Dock')
        for firmware in recent['firmwares']:
            names.extend(mode['name'] for mode in firmware['modes'])
        builtin = source.split('public static List<KeyValuePair<int, string>> getModesList(Firmwares firmware)')[1].split('// ArduPlane')[0]
        names.extend(re.findall(r',\s*"([^"\n]+)"\)', builtin))
        catalog = json.loads((ROOT / 'localization/zh-Hans/code-translations.json').read_text())
        self.assertGreater(len(names), 60)
        for name in names:
            self.assertIn(formatted(name), catalog, name)

    def test_recent_firmware_values_and_display_spellings(self):
        source = (ROOT / 'ExtLibs/Mavlink/Mavlink.cs').read_text()
        plane = re.search(r'public enum PLANE_MODE\b[^\{]*\{([^}]+)', source).group(1)
        self.assertRegex(plane, r'\bAUTOLAND\s*=\s*26\b')
        catalog = json.loads((ROOT / 'localization/zh-Hans/code-translations.json').read_text())
        for spelling in ('Autoland', 'AUTOLAND', 'AutoLand'):
            self.assertEqual(catalog.get(spelling), '自动着陆', spelling)
        rover = re.search(r'public enum ROVER_MODE\b[^\{]*\{([^}]+)', source).group(1)
        self.assertRegex(rover, r'\bDOCK\s*=\s*8\b')
        for spelling in ('Dock', 'DOCK'):
            self.assertEqual(catalog.get(spelling), '自动停靠', spelling)

    def test_confirmation_only_translates_display_not_dispatch(self):
        source = (ROOT / 'GCSViews/FlightData.cs').read_text()
        self.assertIn('FlightDataActions.DisplayCommandLabel(flightDataActions1.CMB_action.Text)', source)
        self.assertIn('MessageBoxButtons.YesNo) == (int) DialogResult.Yes)', source)
        self.assertIn('flightDataActions1.CMB_action.Text == actions.Preflight_Reboot_Shutdown.ToString()', source)
        self.assertIn('Enum.Parse(typeof(MAVLink.MAV_CMD), flightDataActions1.CMB_action.Text.ToUpper(CultureInfo.InvariantCulture))', source)

    def test_download_and_dynamic_button_labels(self):
        sitl = (ROOT / 'GCSViews/SITL.cs').read_text()
        self.assertIn('new DownloadDialog("SITL", download)', sitl)
        dialog = (ROOT / 'Controls/DownloadDialog.cs').read_text()
        self.assertIn('Text = UiText.Translate("Download")', dialog)
        self.assertIn('UiText.Format($"Downloading {what}")', dialog)
        self.assertIn('UiText.Translate(label)', dialog)
        self.assertIn('downloading && _download.Total > 0', dialog)
        self.assertIn('CheckingLine => UiText.Translate("Downloading sitl software")', sitl)
        designer = (ROOT / 'Controls/FlightDataActions.Designer.cs').read_text()
        for term in ('Apply', 'Aux Functions', 'Servos', 'Relays'):
            self.assertNotIn('= "' + term + '";', designer)
        source = (ROOT / 'Controls/FlightDataActions.cs').read_text()
        self.assertIn('Text = UiText.Translate(AuxPositions[i].Text)', source)
        self.assertIn('MAVLink.MAV_CMD.DO_AUX_FUNCTION, function, position, 0, 0, 0, 0, 0', source)
if __name__ == '__main__': unittest.main()
