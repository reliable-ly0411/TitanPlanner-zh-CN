"""The enhanced checklist color captions keep each original System.Drawing token."""
from pathlib import Path
import json
import unittest

ROOT = Path(__file__).resolve().parents[3]
LABELS = {'DarkGreen': '深绿色', 'DarkRed': '深红色', 'Gold': '金色',
          'LightBlue': '浅蓝色', 'LightGreen': '浅绿色', 'OrangeRed': '橙红色'}


class PreflightColorShadesTests(unittest.TestCase):
    def setUp(self):
        self.source = (ROOT / 'Controls/PreFlight/CheckListInput.cs').read_text(encoding='utf-8-sig')

    def test_shared_color_captions_keep_the_original_token_and_an_unknown_fallback(self):
        chooser = self.source.split('static string PresentColor(', 1)[1]
        chooser = chooser.split('private static int ColorSwatchWidth(', 1)[0]
        self.assertIn('var resource = "HUD color: " + token;', chooser)
        self.assertIn('UiText.Translate(resource)', chooser)
        self.assertIn('return caption == resource ? token : caption;', chooser)
        translations = json.loads((ROOT / 'localization/zh-Hans/code-translations.json').read_text(encoding='utf-8'))
        shades = {**LABELS, 'AliceBlue': '爱丽丝蓝', 'ActiveBorder': '活动窗口边框'}
        for key, label in shades.items():
            with self.subTest(key=key):
                self.assertEqual(f'{label}（{key}）', translations['HUD color: ' + key])

    def test_formatting_only_changes_enhanced_chinese_display(self):
        setup = self.source.split('void SetupColorPresentation()', 1)[1].split('static string PresentColor(', 1)[0]
        self.assertIn('CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.Ordinal', setup)
        self.assertIn('args.Value = PresentColor(token);', setup)
        for index in (1, 2):
            self.assertIn(f'CMB_colour{index}.DataSource = Enum.GetNames(typeof(KnownColor));', self.source)
        self.assertIn('Color.FromName((string)item)', self.source)
        self.assertIn('CMB_colour1.SelectedItem = CheckListItem.TrueColor;', self.source)
        self.assertIn('CMB_colour2.SelectedItem = CheckListItem.FalseColor;', self.source)


if __name__ == '__main__':
    unittest.main()
