using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MissionPlanner.ArduPilot.Mavlink;
using static MAVLink;

namespace MissionPlanner
{
    // Event sequence numbers and metadata proofs belong to a source on this connection.
    internal sealed class Px4LiveEvents
    {
        private const int ReceiveWindow = 64;
        private const int RequestAttempts = 4;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan MetadataRetryDelay = TimeSpan.FromSeconds(2);
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(typeof(Px4LiveEvents));
        private readonly Dictionary<uint, Source> sources = new Dictionary<uint, Source>();
        private readonly CancellationTokenSource closed = new CancellationTokenSource();

        private sealed class Source
        {
            internal bool Px4;
            internal bool HasEvents;
            internal (uint release, string hash)? Firmware;
            internal uint? CatalogCrc;
            internal Task<Px4EventCatalog> Loading;
            internal CancellationTokenSource LoadingCancellation = new CancellationTokenSource();
            internal Px4EventCatalog Catalog;
            internal DateTime NextMetadataRequest;
            internal int MetadataRequests;
            internal int CatalogAttempts;
            internal ushort? Next;
            internal ushort LastAvailable;
            internal int Retries;
            internal DateTime RetryAt;
            internal readonly Dictionary<ushort, MAVLinkMessage> Pending = new Dictionary<ushort, MAVLinkMessage>();
        }

        internal void Close() => closed.Cancel();

        internal void Observe(MAVLinkMessage packet, MAVLinkInterface port, bool canRequest)
        {
            if (closed.IsCancellationRequested || packet.sysid == 0 ||
                packet.compid != (byte)MAV_COMPONENT.MAV_COMP_ID_AUTOPILOT1)
                return;

            var kind = (MAVLINK_MSG_ID)packet.msgid;
            if (!sources.TryGetValue(packet.sysid, out var source))
            {
                if (kind == MAVLINK_MSG_ID.EVENT || kind == MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE)
                {
                    sources[packet.sysid] = new Source { HasEvents = true };
                    return;
                }
                if (kind != MAVLINK_MSG_ID.HEARTBEAT || !Px4EventPlayback.IsPx4Heartbeat(packet))
                    return;
                sources[packet.sysid] = source = new Source { Px4 = true };
            }
            if (!source.Px4 && kind != MAVLINK_MSG_ID.HEARTBEAT)
                return;

            switch (kind)
            {
                case MAVLINK_MSG_ID.HEARTBEAT:
                    if (!Px4EventPlayback.IsPx4Heartbeat(packet))
                    {
                        source.LoadingCancellation.Cancel();
                        sources.Remove(packet.sysid);
                        return;
                    }
                    source.Px4 = true;
                    break;
                case MAVLINK_MSG_ID.AUTOPILOT_VERSION:
                    var version = packet.ToStructure<mavlink_autopilot_version_t>();
                    var identity = (version.flight_sw_version, BitConverter.ToString(version.flight_custom_version));
                    if (source.Firmware.HasValue && source.Firmware.Value != identity)
                    {
                        source.LoadingCancellation.Cancel();
                        sources[packet.sysid] = source = new Source { Px4 = true, HasEvents = source.HasEvents };
                    }
                    source.Firmware = identity;
                    break;
                case MAVLINK_MSG_ID.COMPONENT_METADATA:
                    var crc = Px4EventPlayback.ReadCatalogCrc(packet);
                    if (crc != source.CatalogCrc)
                    {
                        source.LoadingCancellation.Cancel();
                        source.LoadingCancellation = new CancellationTokenSource();
                        source.CatalogCrc = crc;
                        source.Catalog = null;
                        source.Loading = null;
                        source.MetadataRequests = 0;
                        source.CatalogAttempts = 0;
                        source.NextMetadataRequest = DateTime.MinValue;
                    }
                    break;
                case MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE:
                    var announcement = packet.ToStructure<mavlink_current_event_sequence_t>();
                    bool reset = (announcement.flags & (byte)MAV_EVENT_CURRENT_SEQUENCE_FLAGS.RESET) != 0;
                    if (reset)
                    {
                        source.LoadingCancellation.Cancel();
                        sources[packet.sysid] = source = new Source { Px4 = true, Firmware = source.Firmware };
                        // PX4's initial RESET can announce the sequence of its first EVENT.
                        source.Next = announcement.sequence;
                        source.LastAvailable = unchecked((ushort)(announcement.sequence - 1));
                    }
                    else if (!source.Next.HasValue)
                    {
                        source.Next = unchecked((ushort)(announcement.sequence + 1));
                        source.LastAvailable = announcement.sequence;
                    }
                    else
                        Advertise(source, announcement.sequence);
                    source.HasEvents = true;
                    break;
                case MAVLINK_MSG_ID.EVENT:
                    var item = packet.ToStructure<mavlink_event_t>();
                    source.HasEvents = true;
                    if (!source.Next.HasValue)
                    {
                        source.Next = item.sequence;
                        source.LastAvailable = item.sequence;
                    }
                    Advertise(source, item.sequence);
                    if (Distance(source.Next.Value, item.sequence) < ReceiveWindow && !source.Pending.ContainsKey(item.sequence))
                        source.Pending.Add(item.sequence, packet);
                    break;
                case MAVLINK_MSG_ID.RESPONSE_EVENT_ERROR:
                    var error = packet.ToStructure<mavlink_response_event_error_t>();
                    if (source.Next == error.sequence && source.Retries != 0 &&
                        error.reason == (byte)MAV_EVENT_ERROR_REASON.UNAVAILABLE &&
                        packet.IsTargetedTo(MAVLinkInterface.gcssysid, (byte)MAV_COMPONENT.MAV_COMP_ID_MISSIONPLANNER))
                    {
                        int oldest = Distance(error.sequence, error.sequence_oldest_available);
                        SkipMissing(source, oldest > 0 && oldest <= ReceiveWindow ? oldest : 1);
                    }
                    break;
            }

            var now = DateTime.UtcNow;
            if (source.HasEvents)
                ObserveCatalog(port, source, packet.sysid, packet.compid, canRequest, now);

            while (source.Next.HasValue && Distance(source.Next.Value, source.LastAvailable) < 0x8000)
            {
                var next = source.Next.Value;
                if (source.Pending.TryGetValue(next, out var received))
                {
                    source.Pending.Remove(next);
                    Advance(source, 1);
                    var item = received.ToStructure<mavlink_event_t>();
                    var display = Px4EventPlayback.Describe(received, item, MAVLinkInterface.gcssysid, source.Px4, source.Catalog);
                    var speech = display.message != null && display.translation == null &&
                        ArduPilot.Common.UseEnhancedSpeech
                        ? Px4EventSpeech.Translate(source.Firmware, source.Catalog, item) : null;
                    port.ShowPx4LiveEvent(this, received, display, speech);
                    continue;
                }

                if (!canRequest || source.Retries >= RequestAttempts && now >= source.RetryAt)
                {
                    SkipMissing(source, Distance(next, source.LastAvailable) + 1);
                    continue;
                }

                if (now >= source.RetryAt)
                {
                    if (port.SendPx4EventRequest(this, MAVLINK_MSG_ID.REQUEST_EVENT, new mavlink_request_event_t
                    {
                        target_system = (byte)packet.sysid,
                        target_component = packet.compid,
                        first_sequence = next,
                        last_sequence = next,
                    }, packet.sysid, packet.compid))
                        source.Retries++;
                    source.RetryAt = now + RetryDelay;
                }
                break;
            }
        }

        private void ObserveCatalog(MAVLinkInterface port, Source source, uint system, byte component,
            bool canRequest, DateTime now)
        {
            if (source.Loading != null && source.Loading.IsCompleted && source.Catalog == null)
            {
                if (source.Loading.Status == TaskStatus.RanToCompletion)
                    source.Catalog = source.Loading.Result;
                else if (source.Loading.IsFaulted)
                    Log.Debug("PX4 event metadata download failed.", source.Loading.Exception);
                source.Loading = null;
            }
            if (source.Catalog != null || now < source.NextMetadataRequest)
                return;

            if (source.CatalogCrc.HasValue && source.Loading == null)
            {
                if (source.CatalogAttempts >= RequestAttempts)
                    return;
                uint expected = source.CatalogCrc.Value;
                var cancelled = source.LoadingCancellation.Token;
                source.NextMetadataRequest = now + MetadataRetryDelay;
                source.CatalogAttempts++;
                if (!canRequest)
                    source.Loading = Task.Run(() => Px4EventCatalog.OpenCached(expected));
                else
                {
                    var link = port.BaseStream;
                    source.Loading = Task.Run(() =>
                    {
                        bool Active() => !closed.IsCancellationRequested && !cancelled.IsCancellationRequested &&
                                         ReferenceEquals(port.BaseStream, link) && link.IsOpen &&
                                         !port.logreadmode && !port.ReadOnly;
                        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(closed.Token, cancelled))
                        {
                            timeout.CancelAfter(TimeSpan.FromSeconds(12));
                            var ftp = new MAVFtp(port, system, component);
                            return Px4EventCatalog.Fetch(expected, path =>
                            {
                                if (!Active())
                                    return null;
                                using (var stream = ftp.GetFileWithoutReset(path, timeout, Px4EventCatalog.MaxArchiveSize))
                                    return stream?.ToArray();
                            }, Active);
                        }
                    });
                }
                return;
            }

            if (canRequest && !source.CatalogCrc.HasValue && source.MetadataRequests < RequestAttempts)
            {
                if (port.SendPx4EventRequest(this, MAVLINK_MSG_ID.COMMAND_LONG, new mavlink_command_long_t
                {
                    target_system = (byte)system,
                    target_component = component,
                    command = (ushort)MAV_CMD.REQUEST_MESSAGE,
                    param1 = (float)MAVLINK_MSG_ID.COMPONENT_METADATA,
                }, system, component))
                    source.MetadataRequests++;
                source.NextMetadataRequest = now + MetadataRetryDelay;
            }
        }

        private static int Distance(ushort start, ushort end) => unchecked((ushort)(end - start));

        private static void Advertise(Source source, ushort latest)
        {
            var next = source.Next.Value;
            var distance = Distance(next, latest);
            if (distance >= 0x8000)
                return;
            if (Distance(next, source.LastAvailable) >= 0x8000 || distance > Distance(next, source.LastAvailable))
                source.LastAvailable = latest;
            if (distance >= ReceiveWindow)
                SkipMissing(source, distance - ReceiveWindow + 1);
        }

        private static void SkipMissing(Source source, int until)
        {
            var next = source.Next.Value;
            foreach (var buffered in source.Pending.Keys)
                until = Math.Min(until, Distance(next, buffered));
            Advance(source, Math.Max(until, 1));
        }

        private static void Advance(Source source, int count)
        {
            source.Next = unchecked((ushort)(source.Next.Value + count));
            source.Retries = 0;
            source.RetryAt = DateTime.MinValue;
        }
    }
}
