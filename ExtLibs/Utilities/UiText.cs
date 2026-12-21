using System;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Resources;

namespace MissionPlanner.Utilities
{
    /// <summary>仅翻译显示文本；参数名、协议值和数值格式保持原样。</summary>
    public static class UiText
    {
        private static readonly ResourceManager Resources = new ResourceManager(
            "MissionPlanner.Utilities.Resources.UiText", typeof(UiText).Assembly);

        // 只缓存中文2中实际存在的词条。达到上限后，新词条仍从资源正常读取。
        private const int CacheLimit = 16384;
        private static readonly Dictionary<string, string> Translations =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static string ResourceKey(string english)
        {
            // RESX 的键名判重不区分大小写；哈希保留源文大小写和换行的区别。
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(english)))
                    .Replace("-", "").ToLowerInvariant();
        }

        public static string Translate(string english)
        {
            if (string.IsNullOrEmpty(english))
                return english;

            var culture = CultureInfo.CurrentUICulture;
            if (!string.Equals(culture.Name, "zh-CN", StringComparison.OrdinalIgnoreCase))
                return english;

            lock (Translations)
            {
                if (Translations.TryGetValue(english, out var cached))
                    return cached;
            }

            // 在锁外计算资源键并加载卫星资源，不保留未命中的动态文本。
            var translated = Resources.GetString(ResourceKey(english), culture);
            if (translated == null)
                return english;

            lock (Translations)
            {
                if (Translations.Count < CacheLimit)
                    Translations[english] = translated;
            }
            return translated;
        }

        public static string Format(FormattableString text)
        {
            if (text == null)
                return null;

            // 只翻译格式模板；变量值和格式说明符由 .NET 原样处理。
            return string.Format(CultureInfo.CurrentCulture, Translate(text.Format), text.GetArguments());
        }
    }
}
