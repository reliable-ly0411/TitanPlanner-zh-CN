"""Source-level guardrails; Windows UI/network verification is separate."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[3]
PROVIDERS = ROOT / 'ExtLibs/GMap.NET.Core/GMap.NET.MapProviders'


def method_source(source, signature):
    return source.split(signature, 1)[1].split('\n        }\n', 1)[0]


class DefaultMapTests(unittest.TestCase):
    def setUp(self):
        self.source = (ROOT / 'GCSViews/FlightPlanner.cs').read_text(encoding='utf-8-sig')
        self.method = method_source(self.source, 'private void updateMapType(')
        self.names = (PROVIDERS / 'MapTypeSettings.cs').read_text(encoding='utf-8-sig')

    def test_saved_selection_has_priority(self):
        self.assertIn('string mapType = Settings.Instance["MapType"];', self.method)
        self.assertRegex(self.method, r'MapTypeSettings\.FindProvider\(mapType\);[\s\S]*?provider\s*=\s*provider\s*\?\?')
        self.assertIn('useChineseDefault && string.IsNullOrEmpty(mapType)', self.method)

    def test_only_simplified_chinese_default_changes(self):
        self.assertRegex(
            self.method,
            r'provider == null && L10N\.ConfigLang\.IsChildOf\(CultureInfo\.GetCultureInfo\("zh-Hans"\)\)',
        )
        self.assertRegex(
            self.method,
            r'useChineseDefault\s*\?\s*\(GMapProvider\)GMapProviders\.BingSatelliteMap'
            r'\s*:\s*GMapProviders\.GoogleSatelliteMap',
        )

    def test_default_selection_uses_provider_identity(self):
        self.assertIn('GMapProviders.List.IndexOf(provider)', self.method)
        self.assertNotIn('谷歌中国卫星地图', self.method)
        self.assertNotIn('火星坐标', self.method)

    def test_stable_name_precedes_display_names_and_legacy_aliases(self):
        lookup = method_source(self.names, 'public static GMapProvider FindProvider(')
        self.assertRegex(
            lookup,
            r'Find\(provider => GetName\(provider\) == name\)\s*\?\?\s*'
            r'GMapProviders\.List\.Find\(provider => provider\.Name == name'
            r'\s*\|\|\s*MatchesLegacyName\(provider\.Id, name\)\)',
        )
        legacy = method_source(self.names, 'private static bool MatchesLegacyName(')
        self.assertIn('NameKeys.TryGetValue(providerId, out var key)', legacy)
        for field, locale in [('OriginalChinese', 'zh-Hans'), ('EnhancedChinese', 'zh-CN')]:
            with self.subTest(locale=locale):
                self.assertIn(f'{field} = CultureInfo.GetCultureInfo("{locale}")', self.names)
                self.assertIn(f'Strings.ResourceManager.GetString(key, {field}) == name', legacy)

    def test_selection_still_syncs_maps_and_persists(self):
        handler = method_source(self.source, 'private void comboBoxMapType_SelectedValueChanged(')
        self.assertIn('comboBoxMapType.SelectedItem is GMapProvider provider', handler)
        self.assertIn('MainMap.MapProvider = provider;', handler)
        self.assertIn('FlightData.mymap.MapProvider = provider;', handler)
        self.assertIn('Settings.Instance["MapType"] = MapTypeSettings.GetName(provider);', handler)
        self.assertNotIn('comboBoxMapType.Text', handler)
        save_name = method_source(self.names, 'public static string GetName(')
        self.assertIn('NameKeys.TryGetValue(provider.Id, out var name) ? name : provider.Name', save_name)

    def test_provider_projections_unchanged(self):
        self.assertIn('return MercatorProjection.Instance;', (PROVIDERS / 'Bing/BingMapProvider.cs').read_text())
        self.assertIn('return MercatorProjectionGCJ.Instance;', (PROVIDERS / 'Google/China/GoogleChinaSatelliteMapProvider.cs').read_text())


if __name__ == '__main__':
    unittest.main()
