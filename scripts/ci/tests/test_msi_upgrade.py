"""Compare WiX authoring against two historical MSI databases without installing anything."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
import uuid

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from package_msi import NS, author, msi_version

# Property and Component rows from the published Windows packages. Recheck
# those bytes with check_msi_baseline.ps1, independently of the WiX generator.
BASELINE = json.loads((Path(__file__).parent / 'fixtures/msi_upgrade.json').read_text())
W = '{' + NS + '}'


class UpgradeContractTests(unittest.TestCase):
    def setUp(self):
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        self.root = Path(workspace.name)
        for name in ('MissionPlanner.exe', 'zh-Hans/MissionPlanner.resources.dll',
                     'zh-CN/MissionPlanner.resources.dll'):
            path = self.root / name
            path.parent.mkdir(exist_ok=True)
            path.touch()

    def product(self, sha, run):
        return author(self.root, sha, msi_version(run)).find(W + 'Product')

    def test_same_source_next_run_keeps_upgrade_family_and_changes_product(self):
        family = uuid.UUID(BASELINE['upgrade'])
        for sha, old in BASELINE['releases'].items():
            with self.subTest(sha=sha):
                run = int(old['version'].split('.')[-1])
                self.assertEqual(msi_version(run), old['version'])
                self.assertEqual(uuid.UUID(old['product']), uuid.uuid5(family, sha))
                product = self.product(sha, run + 1)
                self.assertEqual(product.get('Name'), 'TitanPlanner-zh-CN')
                self.assertEqual(product.get('Language'), '2052')
                self.assertEqual(uuid.UUID(product.get('UpgradeCode')), family)
                self.assertEqual(product.get('Version'), msi_version(run + 1))
                product_id = uuid.UUID(product.get('Id'))
                self.assertNotEqual(product_id, uuid.UUID(old['product']))
                self.assertEqual(product_id, uuid.uuid5(family, f'product:{sha}:{msi_version(run + 1)}'))
                package = product.find(W + 'Package')
                self.assertEqual((package.get('InstallScope'), package.get('Platform')), ('perUser', 'x64'))
                upgrade, = product.findall(W + 'MajorUpgrade')
                self.assertEqual(upgrade.get('Schedule'), 'afterInstallInitialize')
                self.assertTrue(upgrade.get('DowngradeErrorMessage'))
                for flag in ('AllowDowngrades', 'AllowSameVersionUpgrades', 'Disallow'):
                    self.assertEqual(upgrade.get(flag, 'no'), 'no')
                link = product.find('.//' + W + 'Shortcut')
                self.assertEqual(link.get('Description'), f"TitanPlanner-zh-CN ({product.get('Id')})")

    def test_published_component_ids_and_user_registry_key_paths(self):
        product = self.product('a' * 40, 296)
        components = product.findall('.//' + W + 'Component')
        expected = {key: uuid.UUID(value) for key, value in BASELINE['sample'].items()}
        self.assertEqual(len(components), len(expected))
        self.assertEqual({c.get('Id'): uuid.UUID(c.get('Guid')) for c in components}, expected)
        self.assertCountEqual([ref.get('Id') for ref in product.iter(W + 'ComponentRef')], expected.keys())
        for component in components:
            key, = component.findall(W + 'RegistryValue')
            self.assertEqual(key.get('Root'), 'HKCU')
            self.assertEqual(key.get('Key'), r'Software\TitanPlanner-zh-CN\Installer')
            cid = component.get('Id')
            self.assertEqual(key.get('Name'), 'shortcut' if cid == 'StartMenuShortcut' else cid)
            self.assertEqual(key.get('KeyPath'), 'yes')
            self.assertEqual(component.get('Win64'), 'yes')
        self.assertFalse(product.findall('.//' + W + 'RemoveFile'))
        removals = list(product.iter(W + 'RemoveFolder'))
        self.assertCountEqual([r.get('Id') for r in removals],
                              [key for key in expected if key.startswith('R')] + ['RemoveAppMenu', 'RemoveUserPrograms'])
        for removal in removals:
            self.assertEqual(removal.get('On'), 'uninstall')

    def test_installer_order_and_identity_at_rollovers(self):
        cases = [(1, '1.0.1'), (65535, '1.0.65535'), (65536, '1.1.0'),
                 (65537, '1.1.1'), (255 * 65536, '1.255.0'), (256 * 65536 - 1, '1.255.65535')]
        previous = (0, 0, 0)
        products = set()
        for run, expected in cases:
            with self.subTest(run=run):
                product = self.product('b' * 40, run)
                self.assertEqual(product.get('Version'), expected)
                version = tuple(map(int, expected.split('.')))
                self.assertGreater(version, previous)
                previous = version
                self.assertNotIn(product.get('Id'), products)
                self.assertEqual(product.get('Id'), self.product('b' * 40, run).get('Id'))
                products.add(product.get('Id'))
        for invalid in (-1, 0, 256 * 65536, 256 * 65536 + 1):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                msi_version(invalid)
