using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Utilities;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class WindowsAppearanceShortcutTests
    {
        private const string LinkName = "TitanPlanner-zh-CN.lnk";
        private static readonly Guid Product = new Guid("48EBBAF2-353C-4DFC-B395-87E6983A651B");
        private static readonly Guid OtherProduct = new Guid("B7972CDE-05AC-459C-BA81-8AB859D8B34A");
        private static readonly Type Production = typeof(DesktopAppearance).Assembly
            .GetType("MissionPlanner.Utilities.WindowsAppearanceShortcuts", true);

        [TestMethod]
        public void OnlyTheDefaultInstallationGetsACurrentUserProgramsCandidate()
        {
            var local = Path.Combine(Path.GetTempPath(), "local");
            var programs = Path.Combine(Path.GetTempPath(), "programs");
            var directory = Path.Combine(local, "Programs", "TitanPlanner-zh-CN");
            var executable = Path.Combine(directory, "MissionPlanner.exe");
            var method = Production.GetMethod("GetInstalledShortcutPath", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.AreEqual(Path.Combine(programs, "TitanPlanner-zh-CN", LinkName),
                method.Invoke(null, new object[] { executable, local, programs }));
            Assert.IsNull(method.Invoke(null, new object[]
            {
                Path.Combine(directory, "portable", "MissionPlanner.exe"), local, programs
            }));
            Assert.IsNull(method.Invoke(null, new object[] { executable, local, "" }));
        }

        [TestMethod]
        public void TemporaryShellLinksKeepOwnershipAndLaunchProperties()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                Assert.Inconclusive("Windows Shell Link is required.");

            Exception failure = null;
            var thread = new Thread(() =>
            {
                try { TestTemporaryLinks(); }
                catch (Exception ex) { failure = ex; }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(20)), "Windows Shell Link test timed out.");
            if (failure != null) Assert.Fail(failure.ToString());
        }

        private static void TestTemporaryLinks()
        {
            var root = Path.Combine(Path.GetTempPath(), "titan-shortcut-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var executable = MakeTarget(Path.Combine(root, "install-a"), "MissionPlanner.exe");
                var otherInstall = MakeTarget(Path.Combine(root, "install-b"), "MissionPlanner.exe");
                var otherTarget = MakeTarget(Path.GetDirectoryName(executable), "Different.exe");
                var icon = Path.Combine(root, "selected.ico");
                using (var file = File.Create(icon)) SystemIcons.Warning.Save(file);
                var description = "TitanPlanner-zh-CN (" + Product.ToString("D") + ")";

                var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
                try
                {
                    var shortcut = MakeLink(shell, root, "owned", executable, description);
                    Assert.IsTrue(Update(shortcut, executable, icon));
                    WithLink(shell, shortcut, link =>
                    {
                        CheckLaunch(link, executable, description);
                        Assert.AreEqual(icon + ",0", Read(link, "IconLocation"));
                    });

                    var selectedBytes = File.ReadAllBytes(shortcut);
                    Assert.IsFalse(Update(shortcut, executable, icon));
                    CollectionAssert.AreEqual(selectedBytes, File.ReadAllBytes(shortcut));

                    Assert.IsTrue(Update(shortcut, executable, "", icon));
                    WithLink(shell, shortcut, link =>
                    {
                        CheckLaunch(link, executable, description);
                        var defaultIcon = Read(link, "IconLocation");
                        Assert.IsTrue(defaultIcon == ",0" || defaultIcon == "" || defaultIcon == executable + ",0",
                            "The link must fall back to the executable's icon.");
                    });

                    // All links have the expected filename. Vary target, installation, marker and prior icon separately.
                    RejectUnchanged(MakeLink(shell, root, "other-install", otherInstall, description), executable, icon);
                    RejectUnchanged(MakeLink(shell, root, "other-target", otherTarget, description), executable, icon);
                    RejectUnchanged(MakeLink(shell, root, "manual", executable, ""), executable, icon);
                    RejectUnchanged(MakeLink(shell, root, "old-product", executable,
                        "TitanPlanner-zh-CN (" + OtherProduct.ToString("D") + ")"), executable, icon);
                    var customized = MakeLink(shell, root, "user-icon", executable, description, icon + ",0");
                    RejectUnchanged(customized, executable, "");
                }
                finally { Marshal.FinalReleaseComObject(shell); }
            }
            finally { Directory.Delete(root, true); }
        }

        private static string MakeTarget(string directory, string name)
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name);
            File.Copy(typeof(object).Assembly.Location, path);
            return path;
        }

        private static string MakeLink(object shell, string root, string folder, string target, string description,
            string customIcon = null)
        {
            var directory = Path.Combine(root, folder);
            Directory.CreateDirectory(directory);
            var shortcut = Path.Combine(directory, LinkName);
            WithLink(shell, shortcut, link =>
            {
                Write(link, "TargetPath", target);
                Write(link, "Arguments", "--test keep-argument");
                Write(link, "WorkingDirectory", Path.GetDirectoryName(target));
                Write(link, "Description", description);
                if (customIcon != null) Write(link, "IconLocation", customIcon);
                link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            });
            return shortcut;
        }

        private static void CheckLaunch(object link, string target, string description)
        {
            Assert.AreEqual(target, Read(link, "TargetPath"), true);
            Assert.AreEqual("--test keep-argument", Read(link, "Arguments"));
            Assert.AreEqual(Path.GetDirectoryName(target), Read(link, "WorkingDirectory"), true);
            Assert.AreEqual(description, Read(link, "Description"));
        }

        private static void RejectUnchanged(string shortcut, string executable, string icon)
        {
            var original = File.ReadAllBytes(shortcut);
            Assert.IsFalse(Update(shortcut, executable, icon));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(shortcut));
        }

        private static bool Update(string shortcut, string executable, string desired, string previous = null)
        {
            Func<string, bool> isStored = path => path == desired || path == previous;
            var method = Production.GetMethod("UpdateLink", BindingFlags.Static | BindingFlags.NonPublic);
            return (bool)method.Invoke(null, new object[] { shortcut, executable, Product, desired, isStored });
        }

        private static void WithLink(object shell, string path, Action<object> use)
        {
            var link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { path });
            try { use(link); }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        private static string Read(object link, string property)
        {
            return (string)link.GetType().InvokeMember(property, BindingFlags.GetProperty, null, link, null);
        }

        private static void Write(object link, string property, string value)
        {
            link.GetType().InvokeMember(property, BindingFlags.SetProperty, null, link, new object[] { value });
        }
    }
}
