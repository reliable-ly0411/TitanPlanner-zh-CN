using System;
using System.Configuration;
using System.IO;
using System.Xml.Linq;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace MissionPlanner.Utilities
{
    public class ParameterMetaDataRepositoryPX4 
    {
        private static XDocument _parameterMetaDataXML;

        // This translates the selected PX4 document, not a firmware identity. The
        // source may be a user's replacement. Never merge two records by name.
        private static readonly Lazy<Dictionary<string, XElement>> ReferenceNotes =
            new Lazy<Dictionary<string, XElement>>(() =>
            {
                const string resource = "MissionPlanner.Utilities.ParameterDescriptions.px4-reference.xml";
                using (var stream = typeof(ParameterMetaDataRepositoryPX4).Assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null) return new Dictionary<string, XElement>();
                    return XDocument.Load(stream).Root.Elements("reference")
                        .GroupBy(n => (string)n.Element("parameter")?.Attribute("name"), StringComparer.OrdinalIgnoreCase)
                        .Where(g => !string.IsNullOrEmpty(g.Key) && g.Count() == 1)
                        .ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal);
                }
            });

        // Reload replaces the document. Keep neither stale matches nor an extra copy of the old XML.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<XDocument, Dictionary<string, XElement>>
            DocumentIndex = new System.Runtime.CompilerServices.ConditionalWeakTable<XDocument, Dictionary<string, XElement>>();

        public static string ReferenceDescription(string name, MAVLink.MAV_PARAM_TYPE reportedType)
        {
            if (string.IsNullOrEmpty(name) || !ReferenceNotes.Value.ContainsKey(name)) return null;
            CheckLoad();
            return FindReference(_parameterMetaDataXML, name, reportedType);
        }

        private static string FindReference(XDocument document, string name, MAVLink.MAV_PARAM_TYPE reportedType)
        {
            if (document?.Root?.Name != "parameters" ||
                !ReferenceNotes.Value.TryGetValue(name, out var note)) return null;

            var index = DocumentIndex.GetValue(document, doc => doc.Root.Elements("group").Elements("parameter")
                .GroupBy(p => (string)p.Attribute("name"), StringComparer.OrdinalIgnoreCase)
                .Where(g => !string.IsNullOrEmpty(g.Key) && g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal));
            if (!index.TryGetValue(name, out var parameter) ||
                (string)parameter.Parent.Attribute("name") != (string)note.Attribute("group") ||
                !XNode.DeepEquals(parameter, note.Element("parameter"))) return null;

            var type = (string)parameter.Attribute("type");
            if (!(type == "FLOAT" && reportedType == MAVLink.MAV_PARAM_TYPE.REAL32 ||
                  type == "INT32" && reportedType == MAVLink.MAV_PARAM_TYPE.INT32)) return null;
            var field = (string)note.Attribute("field");
            if (field != "long_desc" && (field != "short_desc" ||
                !string.IsNullOrWhiteSpace((string)parameter.Element("long_desc")))) return null;
            var english = (string)parameter.Element(field);
            var chinese = (string)note.Element("chinese");
            if (string.IsNullOrWhiteSpace(english) || string.IsNullOrWhiteSpace(chinese)) return null;
            return english + (field == "long_desc"
                ? "\n\n[PX4 资料参考译文，未核实当前固件]\n"
                : "\n\n[PX4 资料短名称参考，未核实当前固件]\n") + chinese;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParameterMetaDataRepository"/> class.
        /// </summary>
       public static void CheckLoad()
        {
            if (_parameterMetaDataXML == null)
                Reload();
        }

        public static void Reload()
        {
            string paramMetaDataXMLFileName = String.Format("{0}{1}", Settings.GetUserDataDirectory(), "ParameterFactMetaData.xml");

            string paramMetaDataXMLFileNameBackup = String.Format("{0}{1}{2}", Settings.GetRunningDirectory(),
                Path.DirectorySeparatorChar, "ParameterFactMetaData.xml");

            try
            {
                if (File.Exists(paramMetaDataXMLFileName))
                    _parameterMetaDataXML = XDocument.Load(paramMetaDataXMLFileName);

                // error loading the good file, load the backup
                if (File.Exists(paramMetaDataXMLFileNameBackup) && _parameterMetaDataXML == null)
                {
                    _parameterMetaDataXML = XDocument.Load(paramMetaDataXMLFileNameBackup);
                    Console.WriteLine("Using backup param data");
                }
            }
            catch
            {
            }
        }

        static string ConvertMetaKey(string input)
        {
            if (input == ParameterMetaDataConstants.DisplayName)
                return "short_desc";

            if (input == ParameterMetaDataConstants.Range)
                return "range";

            if (input == ParameterMetaDataConstants.Range)
                return "range";

            if (input == ParameterMetaDataConstants.Description)
                return "long_desc";

            if (input == ParameterMetaDataConstants.Increment)
                return "increment";

            if (input == ParameterMetaDataConstants.Units)
                return "unit";

            if (input == ParameterMetaDataConstants.Values)
                return "values";

            return input;
        }

        /// <summary>
        /// Gets the parameter meta data.
        /// </summary>
        /// <param name="nodeKey">The node key.</param>
        /// <param name="metaKey">The meta key.</param>
        /// <returns></returns>
        public static string GetParameterMetaData(string nodeKey, string metaKey, string vechileType = "")
        {
            CheckLoad();

            if (_parameterMetaDataXML != null)
            {
                metaKey = ConvertMetaKey(metaKey);

                try
                {
                    //parameters - group - parameter
                    //metakeys - short_desc min max decimal long_desc increment unit
                    //values value

                    var nodeKeyLower = nodeKey.ToLower();

                    var groups = _parameterMetaDataXML.Element("parameters").Elements("group");

                    foreach (var group in groups)
                    {
                        if (group != null && group.HasElements)
                        {
                            var parameters = group.Elements("parameter");

                            foreach (var parameter in parameters)
                            {
                                if (parameter != null && parameter.HasElements)
                                {
                                    // match param name
                                    var node = parameter.Attribute("name");
                                    if (node.Value.ToLower() == nodeKeyLower)
                                    {
                                        if (metaKey == "values")
                                        {
                                            try
                                            {
                                                var values = parameter.Element("values");
                                                if (values == null)
                                                    return string.Empty;
                                                var valuearray = values.Elements("value");
                                                string value = "";
                                                foreach (var valueelement in valuearray)
                                                {
                                                    var no = valueelement.Attribute("code");
                                                    if (no == null)
                                                        continue;
                                                    var val = valueelement.Value;
                                                    if (val == null)
                                                        continue;
                                                    value += no.Value + ":" + val + ",";
                                                }

                                                return value.TrimEnd(',');
                                            }
                                            catch
                                            {
                                                return string.Empty;
                                            }
                                        }
                                        else if (metaKey.ToLower() == "range")
                                        {
                                            return GetParameterMetaData(nodeKey, "min") + " " + GetParameterMetaData(nodeKey, "max");
                                        }
                                        else
                                        {
                                            var key = parameter.Element(metaKey);
                                            if (key != null)
                                            {
                                                return key.Value;
                                            }
                                            else
                                            {
                                                return string.Empty;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch
                {
                } // Exception System.ArgumentException: '' is an invalid expanded name.
            }

            return string.Empty;
        }
    }
}