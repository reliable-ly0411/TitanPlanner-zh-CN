using System;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Utilities;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class ParameterSnapshotFingerprintTests
    {
        private const string SingleFingerprint = "391e0620cbf0b19e9db9605d620d4c66f6395cea115ef38266f1c85ec326b161";
        private const string MixedFingerprint = "158acf893009cde3775f338584b70cfad85942508e557e4339d4f8cdf41ca0dd";
        private const string Original = "<param name='ArduCopter:SENSOR_TEST' humanName='Sensor' documentation='Sensor status.'>"
            + "<field name='Range'>0 1</field><field name='Units'>m</field>"
            + "<values><value code='0'>Off</value><value code='1'>On</value></values></param>";
        private const string Reordered = "<param documentation='Sensor status.' humanName='Sensor' name='ArduCopter:SENSOR_TEST'>"
            + "<field name='Units'>m</field><field name='Range'>0 1</field>"
            + "<values><value code='0'>Off</value><value code='1'>On</value></values></param>";

        private static ParameterDescriptionSnapshot Parse(string definitions, string build = "d9c5097c")
        {
            var context = ParameterDescriptionContext.TryCreate("ArduCopter2",
                "ArduCopter V4.7.3 (" + build + ")", new Version(4, 7, 3, 255));
            return ParameterDescriptionSnapshot.Parse(Encoding.UTF8.GetBytes(
                "<paramfile><firmware git_sha='d9c5097c' git_tag='Copter-4.7.3'/>"
                + "<vehicles><parameters name='ArduCopter'>" + definitions
                + "</parameters></vehicles></paramfile>"), context);
        }

        [TestMethod]
        public void EquivalentDefinitionsKeepTheCompletePinnedFingerprint()
        {
            var single = Parse(Original).Find("SENSOR_TEST");
            var repeated = Parse(Original + Reordered + Original).Find("SENSOR_TEST");
            Assert.AreEqual(SingleFingerprint, single.Fingerprint);
            Assert.AreEqual(SingleFingerprint, repeated.Fingerprint);
            Assert.IsFalse(repeated.Ambiguous);
            Assert.AreEqual("Sensor status.", repeated.English);
            Assert.AreEqual("0 1", repeated.Range);
            Assert.AreEqual("m", repeated.Units);
            Assert.AreEqual(2, repeated.Values.Count);
            Assert.AreEqual("0", repeated.Values[0].Code);
            Assert.AreEqual("Off", repeated.Values[0].English);
            Assert.AreEqual("1", repeated.Values[1].Code);
            Assert.AreEqual("On", repeated.Values[1].English);
        }

        [TestMethod]
        public void DifferentDefinitionsRemainAmbiguousRegardlessOfInputOrder()
        {
            var changed = Original.Replace("0 1</field>", "0 2</field>");
            var forward = Parse(Original + changed).Find("SENSOR_TEST");
            var reverse = Parse(changed + Reordered + Original).Find("SENSOR_TEST");
            Assert.IsTrue(forward.Ambiguous);
            Assert.IsTrue(reverse.Ambiguous);
            Assert.AreEqual(MixedFingerprint, forward.Fingerprint);
            Assert.AreEqual(MixedFingerprint, reverse.Fingerprint);
            Assert.AreEqual("0 1 / 0 2", forward.Range);
            Assert.AreEqual("0 2 / 0 1", reverse.Range);
            Assert.AreEqual("Sensor status.", forward.English);
            Assert.AreEqual(2, forward.Values.Count);
        }

        [TestMethod]
        public void FingerprintReuseDoesNotAuthorizeChangedRecordsOrWrongBuilds()
        {
            var catalog = new ParameterDescriptionCatalog(Encoding.UTF8.GetBytes(
                "<parameterTranslations><translation family='Copter' versions='4.7.3' parameter='SENSOR_TEST' field='Description'"
                + " englishSha256='ae1bb04248921946321785bf0172511386a2950abaa51c9c46ff55910a999a48'"
                + " recordSha256='" + SingleFingerprint + "'><chinese>传感器状态。</chinese></translation></parameterTranslations>"));
            Assert.IsTrue(catalog.Present(Parse(Original + Reordered), "SENSOR_TEST", true).Description.Contains("中文说明："));
            var changed = Original.Replace("0 1</field>", "0 2</field>");
            var changedText = catalog.Present(Parse(changed), "SENSOR_TEST", true);
            Assert.IsFalse(changedText.Description.Contains("中文说明："));
            Assert.IsTrue(changedText.Description.Contains("英文或关联字段已变化"));
            Assert.IsTrue(changedText.Description.StartsWith("Sensor status.", StringComparison.Ordinal));
            var ambiguousText = catalog.Present(Parse(Original + changed), "SENSOR_TEST", true);
            Assert.IsFalse(ambiguousText.Description.Contains("中文说明："));
            Assert.IsTrue(ambiguousText.Description.Contains("官方含多个定义"));
            Assert.IsNull(catalog.Present(Parse(Original, "01234567"), "SENSOR_TEST", true));
            Assert.AreEqual("Sensor status.", catalog.Present(Parse(Original), "SENSOR_TEST", false).Description);
            Assert.IsTrue(catalog.Present(Parse(Original), "SENSOR_TEST", true).Description.Contains("传感器状态。"));
        }
    }
}
