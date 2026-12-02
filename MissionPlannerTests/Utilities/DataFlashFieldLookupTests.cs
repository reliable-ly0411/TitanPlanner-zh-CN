using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Utilities;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class DataFlashFieldLookupTests
    {
        [TestMethod]
        public void SwappedMessageAndFieldNamesKeepSeparateOffsets()
        {
            var log = new DFLog(null);
            log.FMTLine("FMT,130,15,ABCD,III,EFGH,other1,other2");
            log.FMTLine("FMT,131,15,EFGH,III,other1,other2,ABCD");

            Assert.AreEqual(1, log.FindMessageOffset("ABCD", "EFGH"));
            Assert.AreEqual(3, log.FindMessageOffset("EFGH", "ABCD"));
        }

        [TestMethod]
        [Timeout(10000)]
        public void GridAndGraphCanReadDifferentFieldsConcurrently()
        {
            const int messageTypes = 128;
            const int fieldCount = 16;
            var log = new DFLog(null);
            var fields = Enumerable.Range(0, fieldCount).Select(i => "F" + i).ToList();
            var types = Enumerable.Range(0, messageTypes)
                .Select(i => "T" + i.ToString("D3", CultureInfo.InvariantCulture)).ToArray();

            foreach (string type in types)
                log.logformat.Add(type, new DFLog.Label { Name = type, FieldNames = fields });

            Parallel.For(0, types.Length * fields.Count, i =>
            {
                int field = i % fields.Count;
                Assert.AreEqual(field + 1, log.FindMessageOffset(types[i / fields.Count], fields[field]));
                Assert.AreEqual(-1, log.FindMessageOffset(types[i / fields.Count], "NotPresent"));
            });
        }

        [TestMethod]
        public void FormatChangesInvalidateTheOldFieldOffset()
        {
            var log = new DFLog(null);
            log.FMTLine("FMT,130,15,TEST,III,TimeUS,Value,Other");
            Assert.AreEqual(2, log.FindMessageOffset("TEST", "Value"));

            log.FMTLine("FMT,130,15,TEST,III,TimeUS,Other,Value");
            Assert.AreEqual(3, log.FindMessageOffset("TEST", "Value"));
            Assert.AreEqual(-1, log.FindMessageOffset("TEST", "NoField"));
        }

        [TestMethod]
        public void InstanceColumnComesFromItsOwnLog()
        {
            const int typeId = 181;
            const string type = "TISO";
            using (var first = new DFLogBuffer(new MemoryStream()))
            using (var second = new DFLogBuffer(new MemoryStream()))
            {
                first.dflog.FMTLine("FMT,181,15,TISO,III,TimeUS,Instance,Value");
                second.dflog.FMTLine("FMT,181,15,TISO,III,TimeUS,Value,Instance");
                first.FMTU[typeId] = Tuple.Create("-#-", "---");
                second.FMTU[typeId] = Tuple.Create("--#", "---");
                first.InstanceType[typeId] = (1, new List<string>());
                second.InstanceType[typeId] = (2, new List<string>());

                var firstItem = new DFLog.DFItem(first.dflog, new object[] { type, 100, 2, 40 }, 0);
                var secondItem = new DFLog.DFItem(second.dflog, new object[] { type, 100, 40, 3 }, 0);

                Assert.AreEqual("2", firstItem.instance);
                Assert.AreEqual("3", secondItem.instance);
            }
        }
    }
}
