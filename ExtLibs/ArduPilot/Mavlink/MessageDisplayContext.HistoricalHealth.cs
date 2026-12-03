using System;
using System.Collections.Generic;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static readonly Dictionary<(byte Severity, string Raw), uint[]> HistoricalPx4HealthScopes =
            CreateHistoricalPx4HealthScopes();

        private static Dictionary<(byte Severity, string Raw), uint[]> CreateHistoricalPx4HealthScopes()
        {
            var result = new Dictionary<(byte, string), uint[]>();
            // Fixed ordinary health notices selected by their upstream sending sites and exact stable source tags.
            Add(new uint[]
            {
                0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
                0x010a02,
            },
                (2, "Primary barometer not operational"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            },
                (2, "Error loading settings\t"),
                (2, "Error saving settings\t"),
                (2, "TRIM: PARAM SET FAIL\t"),
                (2, "no inputs, aborting\t"),
                (4, "parameter_rc_channel_index out of bounds\t"),
                (6, "Parachute system regained\t"),
                (6, "trim cal done\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100,
            },
                (2, "Parachute system lost"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Preflight Fail: Battery unhealthy"),
                (2, "Preflight Fail: ESC telemetry missing"),
                (2, "Preflight Fail: Flying with USB is not safe"),
                (2, "Preflight Fail: Home position required"),
                (4, "GNSS data fusion stopped\t"),
                (6, "GNSS data fusion started\t"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Arming denied: Resolve system health failures first\t"),
                (2, "Arming denied: calibrating\t"),
                (2, "Estimated position error is approaching the failsafe threshold\t"),
                (2, "Septentrio: Device paths must be different"),
                (4, "Septentrio: Failed to configure receiver internal logging"),
                (4, "Septentrio: Logging stream should be different from main stream"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "GNSS signal spoofed\t"),
                (2, "Preflight Fail: Global position estimate required"),
                (4, "Position estimate has low accuracy\t"),
                (6, "Remote ID system regained\t"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100,
            },
                (2, "Remote ID system lost"));

            Add(new uint[]
            {
                0x011100,
            },
                (2, "GPS jamming detected\t"));

            Add(new uint[]
            {
                0x011200,
            },
                (2, "Parachute system lost\t"),
                (4, "GPS jamming detected\t"));

            return result;

            void Add(uint[] tags, params (byte Severity, string Raw)[] notices)
            {
                foreach (var notice in notices)
                    result.Add(notice, tags);
            }
        }

        private static Func<string> HistoricalPx4HealthReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || !IsEarlierPx4DiagnosticSource(state) ||
                !HistoricalPx4HealthScopes.TryGetValue((severity, raw), out var tags) ||
                Array.IndexOf(tags, HistoricalPx4SourceTag(state.Version)) < 0)
                return null;

            return () => IsEarlierPx4DiagnosticSource(state) ? ReviewedLiteral(raw) : null;
        }
    }
}
