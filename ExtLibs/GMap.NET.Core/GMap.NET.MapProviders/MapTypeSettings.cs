using System;
using System.Collections.Generic;
using System.Globalization;
using GMap.NET.Resources;

namespace GMap.NET.MapProviders
{
    public static class MapTypeSettings
    {
        // These resource keys are also the original, non-localized provider names.
        private static readonly Dictionary<Guid, string> NameKeys = new Dictionary<Guid, string>
        {
            { GMapProviders.AMap.Id, nameof(Strings.AMap) },
            { GMapProviders.AMapStatelite.Id, nameof(Strings.AMapSatellite) },
            { GMapProviders.BingMap.Id, nameof(Strings.BingMap) },
            { GMapProviders.BingSatelliteMap.Id, nameof(Strings.BingSatelliteMap) },
            { GMapProviders.BingHybridMap.Id, nameof(Strings.BingHybridMap) },
            { GMapProviders.GoogleMap.Id, nameof(Strings.GoogleMap) },
            { GMapProviders.GoogleSatelliteMap.Id, nameof(Strings.GoogleSatelliteMap) },
            { GMapProviders.GoogleHybridMap.Id, nameof(Strings.GoogleHybridMap) },
            { GMapProviders.GoogleTerrainMap.Id, nameof(Strings.GoogleTerrainMap) },
            { GMapProviders.GoogleChinaMap.Id, nameof(Strings.GoogleChinaMap) },
            { GMapProviders.GoogleChinaSatelliteMap.Id, nameof(Strings.GoogleChinaSatelliteMap) },
            { GMapProviders.GoogleChinaHybridMap.Id, nameof(Strings.GoogleChinaHybridMap) },
            { GMapProviders.GoogleChinaTerrainMap.Id, nameof(Strings.GoogleChinaTerrainMap) }
        };

        private static readonly CultureInfo OriginalChinese = CultureInfo.GetCultureInfo("zh-Hans");
        private static readonly CultureInfo EnhancedChinese = CultureInfo.GetCultureInfo("zh-CN");

        public static string GetName(GMapProvider provider)
        {
            return NameKeys.TryGetValue(provider.Id, out var name) ? name : provider.Name;
        }

        public static GMapProvider FindProvider(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            return GMapProviders.List.Find(provider => GetName(provider) == name)
                ?? GMapProviders.List.Find(provider => provider.Name == name || MatchesLegacyName(provider.Id, name));
        }

        private static bool MatchesLegacyName(Guid providerId, string name)
        {
            return NameKeys.TryGetValue(providerId, out var key) &&
                (Strings.ResourceManager.GetString(key, OriginalChinese) == name ||
                 Strings.ResourceManager.GetString(key, EnhancedChinese) == name);
        }
    }
}
