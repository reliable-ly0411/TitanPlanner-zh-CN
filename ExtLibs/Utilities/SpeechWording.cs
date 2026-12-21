using System.Globalization;

namespace MissionPlanner.Utilities
{
    // A desktop voice can read a shorter phrase while retaining the verified
    // caption as the lookup key for an existing offline recording.
    public interface ISpeechWithCaption : ISpeechSubmission
    {
        bool TrySpeakAsync(string spoken, string caption);
    }

    public static class SpeechWording
    {
        // Call only when creating a default, never on an existing user's text.
        public static string Default(string source, bool englishFallback = false)
        {
            if (CultureInfo.CurrentUICulture.Name == "zh-CN")
            {
                switch (source)
                {
                    case "Mode changed to {mode}":
                        return "模式已切换为{mode}。";
                    case "Heading to Waypoint {wpn}, altitude is {alt}, Ground speed is {gsp} ":
                        return "正在前往航点 {wpn}。当前高度 {alt}，地速 {gsp}。";
                    case "WARNING, Battery at {batv} Volt, {batp} percent":
                        return "警告，电池电压 {batv} 伏，剩余电量百分之 {batp}。";
                    case "WARNING, low altitude {alt}":
                        return "警告，高度过低。当前高度 {alt}。";
                    case "Low Ground Speed {gsp}":
                        return "地速过低，当前地速 {gsp}。";
                    case "Low Air Speed {asp}":
                        return "空速过低，当前空速 {asp}。";
                    case "WARNING: {name} is {value}":
                        return "警告，{name} 当前为 {value}。";
                }
            }
            return englishFallback ? source : UiText.Translate(source);
        }
    }
}
