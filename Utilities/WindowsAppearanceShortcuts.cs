#if !LIB
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace MissionPlanner.Utilities
{
    internal static class WindowsAppearanceShortcuts
    {
        private const string ProductName = "TitanPlanner-zh-CN";
        // Stable component ID authored from the upgrade namespace and "startmenu" in package_msi.py.
        private const string ShortcutComponent = "{030499B7-61AF-5724-8D08-56774983E785}";
        private const int UserUnmanagedContext = 2;
        private const int InstallStateLocal = 3;
        private const uint RawPath = 4;
        private const uint UpdateItem = 0x2000;
        private const uint UnicodePath = 5;

        internal static void SyncInstalledIcon(string executable, AppearanceAssetStore store,
            Func<string, byte[]> readBuiltIn)
        {
            var shortcut = GetInstalledShortcutPath(executable,
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs));
            if (shortcut == null || !File.Exists(shortcut)) return;

            var product = new StringBuilder(39);
            if (MsiGetProductCode(ShortcutComponent, product) != 0 ||
                !Guid.TryParse(product.ToString(), out var productCode))
                return;

            uint capacity = 256;
            var componentPath = new StringBuilder((int)capacity);
            if (MsiGetComponentPathEx(product.ToString(), ShortcutComponent, null,
                    UserUnmanagedContext, componentPath, ref capacity) != InstallStateLocal)
                return;

            store.WithSelectedShortcutIcon(readBuiltIn, icon =>
                UpdateLink(shortcut, executable, productCode, icon, store.IsStoredShortcutIcon));
        }

        internal static string GetInstalledShortcutPath(string executable, string localAppData, string programs)
        {
            if (string.IsNullOrEmpty(localAppData) || string.IsNullOrEmpty(programs) ||
                !SamePath(executable, Path.Combine(localAppData, "Programs", ProductName, "MissionPlanner.exe")))
                return null;

            return Path.Combine(programs, ProductName, ProductName + ".lnk");
        }

        internal static bool IsOwnedLink(string executable, Guid productCode, string target, string description,
            string icon, int index, Func<string, bool> isStoredIcon)
        {
            return SamePath(executable, target) &&
                string.Equals(description, ProductName + " (" + productCode.ToString("D") + ")",
                    StringComparison.OrdinalIgnoreCase) &&
                index == 0 && (icon.Length == 0 || SamePath(icon, executable) || isStoredIcon(icon));
        }

        internal static bool UpdateLink(string shortcut, string executable, Guid productCode, string icon,
            Func<string, bool> isStoredIcon)
        {
            if (!File.Exists(shortcut) || IsReparsePoint(shortcut) ||
                IsReparsePoint(Path.GetDirectoryName(shortcut)))
                return false;

            var original = File.ReadAllBytes(shortcut);
            var link = (IShellLinkW)new ShellLink();
            var temporary = Path.Combine(Path.GetDirectoryName(shortcut), Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                var file = (IPersistFile)link;
                file.Load(shortcut, 0); // STGM_READ
                var target = new StringBuilder(32768);
                var description = new StringBuilder(1024);
                var currentIcon = new StringBuilder(32768);
                link.GetPath(target, target.Capacity, IntPtr.Zero, RawPath);
                link.GetDescription(description, description.Capacity);
                link.GetIconLocation(currentIcon, currentIcon.Capacity, out var currentIndex);
                var current = currentIcon.ToString();
                if (!IsOwnedLink(executable, productCode, target.ToString(), description.ToString(),
                        current, currentIndex, isStoredIcon) ||
                    SamePath(current, icon) || (icon.Length == 0 && SamePath(current, executable)))
                    return false;

                link.SetIconLocation(icon, 0);
                file.Save(temporary, false);
                if (IsReparsePoint(shortcut) || IsReparsePoint(Path.GetDirectoryName(shortcut)) ||
                    !File.ReadAllBytes(shortcut).SequenceEqual(original))
                    return false;
                File.Replace(temporary, shortcut, null);
                SHChangeNotify(UpdateItem, UnicodePath, shortcut, IntPtr.Zero);
                return true;
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static bool SamePath(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsReparsePoint(string path)
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }

        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern uint MsiGetProductCode(string component, StringBuilder product);

        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        private static extern int MsiGetComponentPathEx(string product, string component, string userSid,
            int context, StringBuilder path, ref uint capacity);

        [DllImport("shell32.dll", ExactSpelling = true)]
        private static extern void SHChangeNotify(uint eventId, uint flags,
            [MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr secondPath);

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        // IShellLinkW vtable order through SetIconLocation.
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity,
                IntPtr findData, uint flags);
            void GetIDList(out IntPtr itemList);
            void SetIDList(IntPtr itemList);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder description, int capacity);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string description);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int capacity);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int capacity);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
            void GetHotkey(out ushort hotkey);
            void SetHotkey(ushort hotkey);
            void GetShowCmd(out int showCommand);
            void SetShowCmd(int showCommand);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        }
    }
}
#endif
