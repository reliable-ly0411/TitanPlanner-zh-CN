using MissionPlanner.Utilities;
using System;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    public partial class LogAnalyzer : Form
    {
        public LogAnalyzer(MissionPlanner.Utilities.LogAnalyzer.analysis analysis)
        {
            InitializeComponent();

            var start = String.Format(UiText.Translate(
                "Log File {0}\nSize (kb) {1}\nNo of lines {2}\nDuration {3}\n" +
                "Vehicletype {4}\nFirmware Version {5}\nFirmware Hash {6}\nHardware Type {7}\n" +
                "Free Mem {8}\nSkipped Lines {9}\n"),
                analysis.logfile, analysis.sizekb, analysis.sizelines, analysis.duration, analysis.vehicletype,
                analysis.firmwareversion, analysis.firmwarehash, analysis.hardwaretype, analysis.freemem,
                analysis.skippedlines).Replace("\n", Environment.NewLine);

            textBox1.Text = start;

            foreach (var item in analysis.results)
            {
                textBox1.Text += UiText.Translate("Test: ") + item.name + FormatStatus(item.status) + item.message + "\r\n";
            }
        }

        private static string FormatStatus(string status)
        {
            var text = " = " + status + " - ";
            switch (status)
            {
                case "GOOD":
                case "FAIL":
                case "WARN":
                case "UNKNOWN":
                case "NA":
                    return UiText.Translate(text);
                default:
                    return text;
            }
        }
    }
}