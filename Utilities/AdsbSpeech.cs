using ArduPilotCommon = MissionPlanner.ArduPilot.Common;

namespace MissionPlanner.Utilities
{
    internal static class AdsbSpeech
    {
        internal static string Format(int clock, bool higherTraffic, double distance)
        {
            string direction = higherTraffic ? "high" : "low";
            string action = higherTraffic ? "descend" : "climb";
            string template = distance < 1000 ? "{2} NOW! {2} NOW! Traffic {0} O'Clock {1}"
                : distance < 5000 ? "Traffic Close! {0} O'Clock {1}; {2};"
                : "Traffic; {0} O'Clock {1};";

            if (ArduPilotCommon.UseEnhancedSpeech)
            {
                direction = TranslateFragment(direction);
                action = TranslateFragment(action);
                template = UiText.Translate(template);
            }

            return string.Format(template, clock, direction, action);
        }

        private static string TranslateFragment(string english)
        {
            string key = "ADS-B speech: " + english;
            string translated = UiText.Translate(key);
            return translated == key ? english : translated;
        }
    }
}
