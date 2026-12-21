#!/usr/bin/env python3
"""Use Mono under a private X/WinForms display; does not build or start the application."""
import argparse
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--mcs', default='mcs')
    parser.add_argument('--mono', default='mono')
    parser.add_argument('--planner-source', type=Path, default=ROOT / 'GCSViews/ConfigurationView/ConfigPlanner.cs',
                        help='Point at the earlier C# source for the negative regression run.')
    parser.add_argument('--dpi', default=120, type=int)
    parser.add_argument('--language', default='zh-CN')
    parser.add_argument('--native-measurement', action='store_true',
                        help='Exercise the Windows table overrides on Mono, without emulating Windows layout.')
    args = parser.parse_args()

    planner = args.planner_source.read_text(encoding='utf-8-sig')

    def between(start, end):
        begin = planner.index(start)
        return planner[begin:planner.index(end, begin)]

    # Extract the original inline dictionary too when testing a pre-migration source.
    planner_helpers = between('        private static void PrepareLayoutControls', '        private Control CreateLayoutAndAppearanceGroup')
    if args.native_measurement:
        guard = 'Environment.OSVersion.Platform == PlatformID.Win32NT && Type.GetType("Mono.Runtime") == null'
        assert planner_helpers.count(guard) == 1
        planner_helpers = planner_helpers.replace(guard, 'true')
    legacy = '        private static readonly Dictionary<string, string> ShortcutHelpChinese'
    shortcuts = between(legacy if legacy in planner else '        private static string ShortcutHelpText(',
                        '        private Control CreateSpeechAndAudioGroup')
    root = between('            layoutRoot = new GroupColumnsPanel', '            layoutRoot.SuspendLayout();')
    columns = between('        private class GroupColumnsPanel', '        private static void PrepareLayoutControls')
    # Mono 6.x does not implement Control.DeviceDpi. Feed the test's scale into that property only.
    assert columns.count('DeviceDpi') == 1
    columns = columns.replace('DeviceDpi', 'ShortcutRegression.FixtureDpi')

    with tempfile.TemporaryDirectory(prefix='titan-shortcut-layout-') as temp:
        tmp = Path(temp)
        extracted = tmp / 'PlannerExcerpt.cs'
        extracted.write_text('using System; using System.Linq; using System.Collections.Generic; using System.Drawing; '
                             'using System.Globalization; using System.Windows.Forms; using MissionPlanner.Utilities;\n'
                             'partial class ShortcutRegression {\n' + columns + planner_helpers + shortcuts
                             + '\n    private void InitializeColumns(Size ClientSize) {\n' + root + '    }\n}\n',
                             encoding='utf-8')
        backstage = sorted((ROOT / 'ExtLibs/Controls/BackstageView').glob('*.cs'))
        exe = tmp / 'ShortcutRegression.exe'
        subprocess.run([args.mcs, '-nologo', '-langversion:latest', '-r:System.Drawing', '-r:System.Windows.Forms',
                        '-r:System.Web.Extensions', str(ROOT / 'MissionPlannerTests/ShortcutLayout/ShortcutCatalog.cs.txt'),
                        '-out:' + str(exe), str(extracted), str(Path(__file__).with_name('Fixture.cs.txt')),
                        *map(str, backstage)], check=True)
        subprocess.run([args.mono, str(exe), str(args.dpi), args.language, str(args.native_measurement)], cwd=ROOT, check=True)


if __name__ == '__main__':
    main()
