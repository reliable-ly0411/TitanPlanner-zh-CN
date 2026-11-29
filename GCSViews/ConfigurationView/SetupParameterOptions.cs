using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using MissionPlanner.ArduPilot;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    internal static class SetupParameterOptions
    {
        private static bool IsEnhancedChinese { get { return CultureInfo.CurrentUICulture.Name == "zh-CN"; } }

        internal static List<KeyValuePair<int, string>> FromMetadata(string parameter, Firmwares firmware)
        {
            var options = ParameterMetaDataRepository.GetParameterOptionsInt(parameter, firmware.ToString());
            if (!IsEnhancedChinese)
                return options;

            // PX4 mode slot values come from its own parameter metadata, not the toolbar mode encoding.
            string context;
            if (firmware == Firmwares.PX4 && parameter.StartsWith("COM_FLTMODE", StringComparison.Ordinal))
                context = "PX4 setup mode";
            else if (firmware == Firmwares.ArduCopter2 || firmware == Firmwares.ArduPlane ||
                     firmware == Firmwares.ArduRover || firmware == Firmwares.ArduSub ||
                     firmware == Firmwares.ArduTracker)
                context = parameter;
            else
                return options;

            return options.Select(option =>
            {
                var key = context + ": " + option.Value;
                var caption = UiText.Translate(key);
                return caption == key ? option : new KeyValuePair<int, string>(option.Key, caption);
            }).ToList();
        }

        internal static List<KeyValuePair<int, string>> CompassOrientations(string parameter, Firmwares firmware)
        {
            var options = ParameterMetaDataRepository.GetParameterOptionsInt(parameter, firmware.ToString());
            if (!IsEnhancedChinese)
                return options;

            return options.Select(option =>
            {
                // Match both the firmware ID and its exact wording. Values with no reviewed caption stay as supplied.
                var key = "Compass orientation " + option.Key.ToString(CultureInfo.InvariantCulture) + ": " + option.Value;
                var caption = UiText.Translate(key);
                return caption == key ? option : new KeyValuePair<int, string>(option.Key, caption + "（" + option.Value + "）");
            }).ToList();
        }

        internal static List<KeyValuePair<int, string>> ArduPilotModes(Firmwares firmware)
        {
            var modes = ArduPilot.Common.getModesList(firmware);
            if (!IsEnhancedChinese || (firmware != Firmwares.ArduCopter2 && firmware != Firmwares.ArduPlane))
                return modes;

            var presentation = firmware == Firmwares.ArduCopter2
                ? ModeMenuPresentation.Hover : ModeMenuPresentation.Circle;
            // The Copter Simple Mode controls also inspect the original name in the label.
            return modes.Select(mode => new KeyValuePair<int, string>(
                mode.Key, FlightModeDisplay.EnglishThenChinese(mode.Value, presentation))).ToList();
        }

        internal static void FitDropDown(ComboBox combo)
        {
            if (!IsEnhancedChinese || combo.Items.Count == 0)
                return;

            var longest = combo.Items.Cast<object>().Max(item =>
                TextRenderer.MeasureText(combo.GetItemText(item), combo.Font).Width);
            var scrollBar = combo.Items.Count > combo.MaxDropDownItems ? SystemInformation.VerticalScrollBarWidth : 0;
            const int listPadding = 8;
            combo.DropDownWidth = Math.Max(combo.Width, longest + scrollBar + listPadding);
        }
    }
}
