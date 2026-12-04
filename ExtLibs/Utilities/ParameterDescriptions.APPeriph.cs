using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace MissionPlanner.Utilities
{
    public sealed class ApPeriphParameterDescriptions
    {
        private const string ResourceName = "MissionPlanner.Utilities.ParameterDescriptions.ap-periph.xml";
        private static readonly Lazy<ApPeriphParameterDescriptions> CubeNode =
            new Lazy<ApPeriphParameterDescriptions>(() =>
            {
                using (var stream = typeof(ApPeriphParameterDescriptions).Assembly.GetManifestResourceStream(ResourceName))
                {
                    if (stream == null) return null;
                    using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(stream, embedded: false))
                        return new ApPeriphParameterDescriptions(XDocument.Load(reader).Root);
                }
            });

        private readonly int boardId;
        private readonly Version version;
        private readonly uint vcsCommit;
        private readonly ulong imageCrc;
        private readonly Dictionary<string, XElement> records;
        private readonly Dictionary<string, XElement> translations;

        internal ApPeriphParameterDescriptions(XElement release)
        {
            boardId = (int)release.Attribute("boardId");
            version = Version.Parse((string)release.Attribute("version"));
            vcsCommit = uint.Parse(((string)release.Attribute("gitSha")).Substring(0, 8),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            imageCrc = ulong.Parse((string)release.Attribute("imageCrc"), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            records = release.Element("paramfile").Element("libraries").Elements("parameters").Elements("param")
                .ToDictionary(record => (string)record.Attribute("name"), StringComparer.Ordinal);
            translations = release.Element("parameterTranslations").Elements("translation")
                .ToDictionary(note => (string)note.Attribute("parameter"), StringComparer.Ordinal);
        }

        public static ApPeriphParameterDescriptions ForNode(int boardId, byte major, byte minor, uint vcsCommit, ulong imageCrc)
        {
            // The wire version has no patch number. The official image CRC identifies the fixed release image.
            var release = CubeNode.Value;
            return release != null && release.boardId == boardId && release.version.Major == major &&
                release.version.Minor == minor && release.vcsCommit == vcsCommit && release.imageCrc == imageCrc
                ? release : null;
        }

        public string Describe(string name) => Describe(name, isRealValue: false);

        public string Describe(string name, bool isRealValue)
        {
            if (!records.TryGetValue(name, out var record) ||
                (string)record.Element("wireType") != (isRealValue ? "real" : null)) return null;
            var english = (string)record.Attribute("documentation");
            if (!translations.TryGetValue(name, out var note)) return english;
            var fingerprint = ParameterDescriptionCatalog.Hash(
                Encoding.UTF8.GetBytes(ParameterDescriptionSnapshot.DefinitionSignature(record)));
            if (fingerprint != (string)note.Attribute("recordSha256") ||
                ParameterDescriptionCatalog.Hash(Encoding.UTF8.GetBytes(english)) != (string)note.Attribute("englishSha256"))
                return english;
            return english + "\n\n" + (string)note.Element("chinese");
        }
    }
}
