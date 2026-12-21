using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MissionPlanner.Utilities;

namespace MissionPlanner
{
    // One alert is shared by the receive path and MainV2's high-priority readback.
    // A failed submission remains retryable; accepted prompts are never queued twice.
    internal sealed class FirmwareSpeechAlert
    {
        private readonly object gate = new object();
        private readonly Func<string> verifiedText;
        private readonly bool suppress;
        private bool submitted;

        internal FirmwareSpeechAlert(Func<string> verifiedText, bool suppress = false)
        {
            this.verifiedText = verifiedText;
            this.suppress = suppress;
        }

        internal bool Speak(ISpeech speaker, string raw)
        {
            lock (gate)
            {
                if (submitted) return true;
                if (suppress)
                {
                    submitted = true;
                    return true;
                }
                var verified = verifiedText?.Invoke();
                var text = string.IsNullOrWhiteSpace(verified) ? raw : verified;
                if (speaker is ISpeechWithCaption voice && ArduPilot.Common.UseEnhancedSpeech &&
                    !string.IsNullOrWhiteSpace(verified))
                    submitted = voice.TrySpeakAsync(FirmwareSpeechWording.ForSpeech(verified), verified);
                else if (speaker is ISpeechSubmission queue)
                    submitted = queue.TrySpeakAsync(text);
                else
                {
                    speaker.SpeakAsync(text);
                    submitted = true;
                }
                return submitted;
            }
        }

        internal bool IsSubmitted
        {
            get { lock (gate) return submitted; }
        }
    }

    // Firmware identity proof is kept independently from #41's display proof.
    // It is scoped to one MAVLinkInterface generation and each source system.
    internal sealed class FirmwareSpeechSourceProof
    {
        private sealed class Proof
        {
            internal bool HasHeartbeat, HasVersion, Conflict;
            internal MAVLink.MAV_AUTOPILOT Autopilot;
            internal MAVLink.MAV_TYPE Vehicle;
            internal string ReplayBanner;
            internal uint FlightVersion;
            internal byte[] FlightHash;
        }

        private readonly object gate = new object();
        private readonly Dictionary<uint, Proof> systems = new Dictionary<uint, Proof>();

        internal void Observe(uint sysid, byte compid, MAVLink.MAVLinkMessage packet)
        {
            if (compid != 1 || packet == null) return;
            lock (gate)
            {
                if (!systems.TryGetValue(sysid, out var proof))
                    systems.Add(sysid, proof = new Proof());

                if (packet.msgid == (uint)MAVLink.MAVLINK_MSG_ID.HEARTBEAT)
                {
                    var heartbeat = packet.ToStructure<MAVLink.mavlink_heartbeat_t>();
                    var autopilot = (MAVLink.MAV_AUTOPILOT)heartbeat.autopilot;
                    var vehicle = (MAVLink.MAV_TYPE)heartbeat.type;
                    if (proof.HasHeartbeat &&
                        (proof.Autopilot != autopilot || proof.Vehicle != vehicle)) proof.Conflict = true;
                    else
                    {
                        proof.Autopilot = autopilot;
                        proof.Vehicle = vehicle;
                        proof.HasHeartbeat = true;
                    }
                }
                else if (packet.msgid == (uint)MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION)
                {
                    var version = packet.ToStructure<MAVLink.mavlink_autopilot_version_t>();
                    var hash = version.flight_custom_version ?? Array.Empty<byte>();
                    if (proof.HasVersion &&
                        (proof.FlightVersion != version.flight_sw_version || !EqualBytes(proof.FlightHash, hash)))
                        proof.Conflict = true;
                    else
                    {
                        proof.FlightVersion = version.flight_sw_version;
                        proof.FlightHash = (byte[])hash.Clone();
                        proof.HasVersion = true;
                    }
                }
            }
        }

        // Replay-only evidence. A startup line never grants a catalog build, a
        // display suffix or live speech eligibility. Seeking replaces this proof.
        internal void ObserveReplayBanner(uint sysid, string raw)
        {
            if (!raw.StartsWith("ArduCopter V", StringComparison.Ordinal) &&
                !raw.StartsWith("ArduPlane V", StringComparison.Ordinal)) return;
            lock (gate)
            {
                if (!systems.TryGetValue(sysid, out var proof) || !proof.HasHeartbeat) return;
                if (proof.ReplayBanner == null) proof.ReplayBanner = raw;
                else if (proof.ReplayBanner != raw) proof.ReplayBanner = string.Empty;
            }
        }

        private static bool MatchesReplaySource(Proof proof)
        {
            if (proof.Conflict || proof.Autopilot != MAVLink.MAV_AUTOPILOT.ARDUPILOTMEGA) return false;
            switch (proof.ReplayBanner)
            {
                case "ArduCopter V4.3.0-dev (f5462df0)":
                    // This capture carries no AUTOPILOT_VERSION. Do not infer one.
                    return proof.Vehicle == MAVLink.MAV_TYPE.QUADROTOR && !proof.HasVersion;
                case "ArduCopter V4.1.0-beta5 (9e517b7d)":
                    return proof.Vehicle == MAVLink.MAV_TYPE.QUADROTOR && proof.FlightVersion == 0x04010080 &&
                           Encoding.ASCII.GetString(proof.FlightHash) == "9e517b7d";
                case "ArduPlane V4.6.0-beta2 (b0943909)":
                    return proof.Vehicle == MAVLink.MAV_TYPE.FIXED_WING && proof.FlightVersion == 0x04060080 &&
                           Encoding.ASCII.GetString(proof.FlightHash) == "b0943909";
                default:
                    return false;
            }
        }

        private static bool IsPlaneBeforeVersion(Proof proof) =>
            proof.HasHeartbeat && !proof.HasVersion && !proof.Conflict &&
            proof.Autopilot == MAVLink.MAV_AUTOPILOT.ARDUPILOTMEGA && proof.Vehicle == MAVLink.MAV_TYPE.FIXED_WING &&
            (proof.ReplayBanner == null || proof.ReplayBanner.StartsWith("ArduPlane V", StringComparison.Ordinal));

        internal Func<string> ReplayDiagnosticSpeech(uint sysid, byte severity, string raw, byte[] wireText)
        {
            lock (gate)
            {
                if (!systems.TryGetValue(sysid, out var proof)) return null;
                // Plane can report recovery before AUTOPILOT_VERSION. The assembler
                // stops at NUL, so check the remaining bytes of this ASCII literal too.
                if (severity == (byte)MAVLink.MAV_SEVERITY.WARNING && raw == "Throttle failsafe off" &&
                    IsPlaneBeforeVersion(proof) && wireText.Skip(raw.Length).All(b => b == 0))
                {
                    return () =>
                    {
                        lock (gate) return IsPlaneBeforeVersion(proof) ? Caption(raw) : null;
                    };
                }
                if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL && IsPlane434(proof))
                {
                    var translation = Plane434Diagnostic(proof, severity, raw);
                    if (translation == null) return null;
                    return () =>
                    {
                        lock (gate) return IsPlane434(proof) ? translation : null;
                    };
                }
                if (!MatchesReplaySource(proof)) return null;
                string caption = ReplayDiagnostic(proof, (MAVLink.MAV_SEVERITY)severity, raw);
                if (caption == null) return null;
                return () =>
                {
                    lock (gate) return MatchesReplaySource(proof) ? caption : null;
                };
            }
        }

        private static string Caption(string key, params object[] values)
        {
            string translated = UiText.Translate(key);
            return translated == key ? null : string.Format(System.Globalization.CultureInfo.InvariantCulture,
                translated, values);
        }

        // Match the complete resource template, including the suffix and
        // canonical single-character index.
        private static string IndexedCaption(string raw, string key, char first, char last)
        {
            int slot = key.IndexOf("{0}", StringComparison.Ordinal);
            if (raw.Length <= slot) return null;
            char index = raw[slot];
            return index >= first && index <= last &&
                   raw == string.Format(System.Globalization.CultureInfo.InvariantCulture, key, index)
                ? Caption(key, index) : null;
        }

        private static bool IsPlane434(Proof proof) =>
            IsConsistent(proof) && proof.Autopilot == MAVLink.MAV_AUTOPILOT.ARDUPILOTMEGA &&
            proof.Vehicle == MAVLink.MAV_TYPE.FIXED_WING && proof.FlightVersion == 0x040304ff &&
            Encoding.ASCII.GetString(proof.FlightHash) == "f73e812f";

        // Plane-4.3.4 AP_Arming.cpp uses the Arm: prefix during arming checks.
        // The rangefinder index is hexadecimal; GPS numbers are decimal, one-based.
        private static string Plane434Diagnostic(Proof proof, byte severity, string raw)
        {
            if (raw == "Arm: In landing sequence")
                return ArduPilotStatusTextCatalog.TranslateDisplay(proof.Autopilot, proof.Vehicle,
                    proof.FlightVersion, proof.FlightHash, severity, raw);
            if (raw == "Arm: AHRS: not using configured AHRS type")
                return Caption(raw);
            return IndexedCaption(raw, "Arm: GPS {0} failing configuration checks", '1', '2') ??
                   IndexedCaption(raw, "Arm: Rangefinder {0}: No Data", '1', '9') ??
                   IndexedCaption(raw, "Arm: Rangefinder {0}: No Data", 'A', 'A');
        }

        // Exact, complete diagnostics observed on the primary component. Keep
        // legacy GPS-only wording separate from the later GPS-or-compass alert.
        private static string ReplayDiagnostic(Proof proof, MAVLink.MAV_SEVERITY level, string raw)
        {
            if (proof.Vehicle == MAVLink.MAV_TYPE.FIXED_WING)
                return level == MAVLink.MAV_SEVERITY.WARNING && raw == "Warning: Arming Checks Disabled"
                    ? Caption(raw) : null;

            bool dev = !proof.HasVersion;
            switch (level)
            {
                case MAVLink.MAV_SEVERITY.CRITICAL:
                    if (raw == "Vibration compensation ON" ||
                        (dev ? raw == "GPS Glitch or Compass error" || raw == "Glitch cleared" : raw == "GPS Glitch"))
                        return Caption(raw);
                    return IndexedCaption(raw, "EKF3 lane switch {0}", '0', '2');
                case MAVLink.MAV_SEVERITY.WARNING:
                    return IndexedCaption(raw, "EKF primary changed:{0}", '0', '2') ??
                           IndexedCaption(raw, "EKF3 IMU{0} emergency yaw reset", '0', '2');
                case MAVLink.MAV_SEVERITY.EMERGENCY:
                    if (dev)
                        return IndexedCaption(raw, "Potential Thrust Loss ({0})", '1', '4');

                    var crash = System.Text.RegularExpressions.Regex.Match(raw,
                        @"\ACrash: Disarming: AngErr=([0-9]{1,3})>([0-9]{1,3}), Accel=([0-9]+\.[0-9])<([0-9]+\.[0-9])\z");
                    if (crash.Success)
                        return Caption("Crash: Disarming: AngErr={0}>{1}, Accel={2}<{3}",
                            crash.Groups[1].Value, crash.Groups[2].Value, crash.Groups[3].Value, crash.Groups[4].Value);
                    break;
            }
            return null;
        }

        internal bool HasConsistentIdentity(uint sysid)
        {
            lock (gate)
                return systems.TryGetValue(sysid, out var proof) && IsConsistent(proof);
        }

        private static bool IsConsistent(Proof proof) =>
            proof.HasHeartbeat && proof.HasVersion && !proof.Conflict && proof.FlightHash != null;

        internal string TranslateStatusText(uint sysid, byte severity, string completeRawText) =>
            TranslateReviewedText(sysid, severity, completeRawText, false);

        internal string TranslateDisplayStatusText(uint sysid, byte severity, string completeRawText) =>
            TranslateReviewedText(sysid, severity, completeRawText, true);

        internal string TranslateReviewedLinkSpeech(uint sysid, byte severity, string completeRawText)
        {
            lock (gate)
            {
                if (!systems.TryGetValue(sysid, out var proof) || !IsConsistent(proof)) return null;
                // Reuse the display proof, including its exact build, QUADROTOR,
                // WARNING and single-digit IMU constraints. No other display row
                // becomes eligible for speech.
                if (completeRawText == "EKF3 IMU0 forced reset" || completeRawText == "EKF3 IMU1 forced reset" ||
                    completeRawText == "EKF3 IMU2 forced reset" || completeRawText == "Warning: Arming Checks Disabled")
                    return ArduPilotStatusTextCatalog.TranslateDisplay(proof.Autopilot, proof.Vehicle,
                        proof.FlightVersion, proof.FlightHash, severity, completeRawText);

                return ArduPilotStatusTextCatalog.TranslateReviewedDisplaySpeech(proof.Autopilot, proof.Vehicle,
                    proof.FlightVersion, proof.FlightHash, severity, completeRawText);
            }
        }

        private string TranslateReviewedText(uint sysid, byte severity, string completeRawText, bool displayOnly)
        {
            if (string.IsNullOrEmpty(completeRawText)) return null;
            lock (gate)
            {
                if (!systems.TryGetValue(sysid, out var proof) || !IsConsistent(proof)) return null;
                if (displayOnly)
                    return ArduPilotStatusTextCatalog.TranslateDisplay(proof.Autopilot, proof.Vehicle,
                        proof.FlightVersion, proof.FlightHash, severity, completeRawText);
                return FirmwareScriptSpeech.Translate(proof.Autopilot, proof.Vehicle,
                    proof.FlightVersion, proof.FlightHash, severity, completeRawText) ??
                    ArduPilotStatusTextCatalog.Translate(proof.Autopilot, proof.Vehicle,
                        proof.FlightVersion, proof.FlightHash, severity, completeRawText);
            }
        }

        private static bool EqualBytes(byte[] left, byte[] right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++) if (left[i] != right[i]) return false;
            return true;
        }
    }

    // Mirrors ArduPilot/MissionPlanner's StatusTextAssembler at 1a361220. Keep
    // display/HUD/audio decisions downstream of complete logical STATUSTEXT.
    internal sealed class SpeechStatusTextAssembler
    {
        internal const int ChunkSize = 50;
        internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
        private static readonly byte[] Gap = Encoding.UTF8.GetBytes(" ... ");

        private sealed class Pending
        {
            internal byte Severity;
            internal bool MixedSeverity;
            internal DateTime LastChunk;
            internal int Expected = -1;
            internal readonly SortedDictionary<byte, byte[]> Chunks = new SortedDictionary<byte, byte[]>();
        }

        private readonly Dictionary<(uint sysid, byte compid, ushort id), Pending> pending =
            new Dictionary<(uint sysid, byte compid, ushort id), Pending>();
        private volatile bool hasPending;
        internal bool HasPending => hasPending;

        internal string Add(uint sysid, byte compid, MAVLink.mavlink_statustext_t msg)
        {
            return Add(sysid, compid, msg, out _);
        }

        internal string Add(uint sysid, byte compid, MAVLink.mavlink_statustext_t msg, out bool consistent)
        {
            return Add(sysid, compid, msg, DateTime.UtcNow, out consistent);
        }

        internal string Add(uint sysid, byte compid, MAVLink.mavlink_statustext_t msg, DateTime now)
        {
            return Add(sysid, compid, msg, now, out _);
        }

        private string Add(uint sysid, byte compid, MAVLink.mavlink_statustext_t msg, DateTime now, out bool consistent)
        {
            byte[] text = TrimAtNull(msg.text);
            consistent = msg.id == 0;
            if (consistent) return Encoding.UTF8.GetString(text);

            lock (pending)
            {
                var key = (sysid, compid, msg.id);
                if (!pending.TryGetValue(key, out var item))
                    pending[key] = item = new Pending();
                if (item.Chunks.Count != 0 && item.Severity != msg.severity)
                    item.MixedSeverity = true;
                item.Severity = msg.severity;
                item.LastChunk = now;
                item.Chunks[msg.chunk_seq] = text;
                if (text.Length < ChunkSize) item.Expected = msg.chunk_seq + 1;
                if (item.Chunks.Count != item.Expected)
                {
                    hasPending = true;
                    return null;
                }
                pending.Remove(key);
                hasPending = pending.Count > 0;
                // The original assembled text and severity still feed the upstream route.
                consistent = !item.MixedSeverity && item.Chunks.Keys.First() == 0 &&
                    item.Chunks.Keys.Last() == item.Expected - 1;
                return Join(item);
            }
        }

        internal List<(uint sysid, byte compid, byte severity, string text, bool missingStart)> TakeExpired()
        {
            return TakeExpired(DateTime.UtcNow);
        }

        internal List<(uint sysid, byte compid, byte severity, string text, bool missingStart)> TakeExpired(DateTime now)
        {
            var expired = new List<(uint sysid, byte compid, byte severity, string text, bool missingStart)>();
            lock (pending)
            {
                foreach (var item in pending.Where(a => now - a.Value.LastChunk > Timeout)
                             .OrderBy(a => a.Value.LastChunk).ToList())
                {
                    pending.Remove(item.Key);
                    expired.Add((item.Key.sysid, item.Key.compid, item.Value.Severity, Join(item.Value),
                        !item.Value.Chunks.ContainsKey(0)));
                }
                hasPending = pending.Count > 0;
            }
            return expired;
        }

        private static string Join(Pending item)
        {
            using (var data = new MemoryStream())
            {
                int next = 0;
                foreach (var chunk in item.Chunks)
                {
                    if (chunk.Key != next) data.Write(Gap, 0, Gap.Length);
                    data.Write(chunk.Value, 0, chunk.Value.Length);
                    next = chunk.Key + 1;
                }
                return Encoding.UTF8.GetString(data.ToArray());
            }
        }

        private static byte[] TrimAtNull(byte[] text)
        {
            if (text == null) return new byte[0];
            int length = Array.IndexOf(text, (byte)0);
            if (length == -1) length = text.Length;
            var ans = new byte[length];
            Array.Copy(text, ans, length);
            return ans;
        }
    }

}
