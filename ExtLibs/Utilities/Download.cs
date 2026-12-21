using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using log4net;

namespace MissionPlanner.Utilities
{
    public static class DownloadExt
    {
        public static DateTime LastModified(this HttpContentHeaders headers)
        {
            if (headers.Any(h => h.Key.Equals("Last-Modified")))
                return DateTime.Parse(headers.First(h => h.Key.Equals("Last-Modified")).Value.First());
            return DateTime.MinValue;
        }

        public static int ContentLength(this HttpContentHeaders headers)
        {
            if (headers.Any(h => h.Key.Equals("Content-Length")))
                return int.Parse(headers.First(h => h.Key.Equals("Content-Length")).Value.First());
            return -1;
        }
    }


    public class DownloadStream : Stream
    {
        private long _length;
        string _uri = "";
        public int chunksize { get; set; } = 1000 * 250;

        static HttpClient client = new HttpClient();

        private static object _lock = new object();
        /// <summary>
        /// static global cache of instance cache
        /// </summary>
        static readonly Dictionary<string, Dictionary<long, MemoryStream>> _cacheChunks = new Dictionary<string, Dictionary<long, MemoryStream>>();
        /// <summary>
        /// instances
        /// </summary>
        static readonly List<DownloadStream> _instances = new List<DownloadStream>();
        /// <summary>
        /// per instance cache
        /// </summary>
        Dictionary<long,MemoryStream> _chunks = new Dictionary<long, MemoryStream>();

        DateTime _lastread = DateTime.MinValue;

        static void expireCache()
        {
            List<string> seen = new List<string>();
            lock (_lock)
            {
                foreach (var downloadStream in _instances.ToArray())
                {
                    // only process a uri once
                    if (seen.Contains(downloadStream._uri))
                        continue;
                    seen.Add(downloadStream._uri);

                    // total instances with this uri
                    var uris = _instances.Where(a => { return a._uri == downloadStream._uri; });
                    // total instance with thsi uri and old lastread
                    var uridates = _instances.Where(a =>
                    {
                        return a._uri == downloadStream._uri && a._lastread < DateTime.Now.AddSeconds(-180);
                    });

                    // check if they are equal and expire
                    if (uris.Count() == uridates.Count())
                    {
                        _cacheChunks.Remove(downloadStream._uri);
                        foreach (var uridate in uridates.ToArray())
                        {
                            _instances.Remove(uridate);
                        }
                    }
                }
            }
        }

        private static Timer _timer;

        static DownloadStream()
        {
            _timer = new Timer(a => { expireCache(); }, null, 1000 * 30, 1000 * 30);
            if (!String.IsNullOrEmpty(Settings.Instance.UserAgent))
                client.DefaultRequestHeaders.Add("User-Agent", Settings.Instance.UserAgent);
        }

        public DownloadStream(string uri)
        {
            _uri = uri;
            SetLength(Download.GetFileSize(uri));

            lock (_lock)
            {
                _instances.Add(this);
           
                if (_cacheChunks.ContainsKey(uri))
                {
                    _chunks = _cacheChunks[uri];
                }
                else
                {
                    _cacheChunks[uri] = _chunks;
                }
            }
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            _lastread = DateTime.Now;
            var start = Position;
            var end = start + count;


            // return data
            // check to see if this spans a chunk
            getAllData(start, end);

            var bytestoget = count;
            var bytesgot = 0;


                //var leftinchunk = Position % chunksize == 0 ? chunksize : chunksize - (Position % chunksize);
                //bytesgot += Read(buffer, offset + bytesgot, (int)Math.Min(bytestoget - bytesgot, leftinchunk));
            

            //while (bytesgot < bytestoget)
            {
                var chunk = ChunkThatHasOffset(Position);

                var positioninchunk = Position - chunk.Key;
                var chunkleft = chunk.Value.Length - positioninchunk;

                var maxcount = (int)Math.Min(chunkleft, count);

                lock (chunk.Value)
                {
                    chunk.Value.Position = positioninchunk;
                    chunk.Value.Read(buffer, offset, maxcount);
                }
                //Array.Copy(chunk.Value.ToArray(), positioninchunk, buffer, offset, maxcount);

                bytesgot += maxcount;
                offset += maxcount;
                Position += maxcount;
            }

            if (bytesgot < bytestoget)
                bytesgot += Read(buffer, offset, bytestoget - bytesgot);
            
            return bytesgot;
        }

        public bool getAllData(long start, long end)
        {
            if (chunksize < 1024 * 2)
                chunksize = 1024 * 2;

            var chunkThatHasOurStart = ChunkThatHasOffset(start);

            if (chunkThatHasOurStart.Value == null)
            {
                // get it all
                GetChunk(start);
                return true;
            }

            var targetpos = chunkThatHasOurStart.Key + chunkThatHasOurStart.Value.Length;
            while (targetpos < end)
            {
                var chunk = ChunkThatHasOffset(targetpos);
                if (chunk.Value == null)
                {
                    // get it all
                    GetChunk(targetpos);

                    chunk = ChunkThatHasOffset(targetpos);
                }

                targetpos += chunk.Value.Length;
            }

            return true;
        }

        private KeyValuePair<long, MemoryStream> ChunkThatHasOffset(long offset)
        {
            lock (_lock)
            {
                return _chunks.FirstOrDefault(a => a.Key <= offset && a.Key + a.Value.Length > offset);
            }
        }

        private static List<string> gettingChunk = new List<string>();
        private static object gettingChunkLock = new object();

        private void GetChunk(long start)
        {
            var key = _uri.ToLower() + "-" + start;
            try
            {
                var test = false;
                do
                {
                    lock (gettingChunkLock)
                    {
                        // see if we are already getting it
                        test = gettingChunk.Contains(key);

                        if (!test)
                        {
                            gettingChunk.Add(key);
                            break;
                        }
                    }
                    Thread.Sleep(50);
                } while (test);

                // we have it already
                if (_chunks.ContainsKey(start))
                    return;

                var end = Math.Min(Length, start + chunksize);

                // cache it
                var request = new HttpRequestMessage() {RequestUri = new Uri(_uri)};
                request.Headers.Range = new RangeHeaderValue(start, end);

                Console.WriteLine("{0}: {1} - {2} {3}", _uri, start, end, end-start);

                MemoryStream ms = new MemoryStream();
                using (Stream stream = client.SendAsync(request).GetAwaiter().GetResult().Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                {
                    stream.CopyTo(ms);

                    lock (_lock)
                    {
                        _chunks[start] = ms;
                    }
                }
            }
            finally
            {
                lock (gettingChunkLock)
                {
                    gettingChunk.Remove(key);
                }
            }
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            //Console.WriteLine("Seek: {0} {1}", offset, origin);
            if (origin == SeekOrigin.Begin)
                Position = offset;
            else if (origin == SeekOrigin.Current)
                Position += offset;
            else if (origin == SeekOrigin.End)
                Position = Length + offset;

            return Position;
        }

        public override void SetLength(long value)
        {
            _length = value;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException("No write");
        }

        public override bool CanRead { get; } = true;
        public override bool CanSeek { get; } = true;
        public override bool CanWrite { get; } = false;
        public override long Length
        {
            get { return _length; }
        }
        public override long Position { get; set; }
    }

    public class Download
    {
        private static readonly ILog log =
            LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public static async Task<string> PostAsync(string uri, string data)
        {
            var httpClient = new HttpClient();
            var response = await httpClient.PostAsync(uri, new StringContent(data));

            response.EnsureSuccessStatusCode();

            string content = await response.Content.ReadAsStringAsync();
            return await Task.Run(() => (content));
        }

        public static async Task<string> GetAsync(string uri)
        {
            var httpClient = new HttpClient();
            var content = await httpClient.GetStringAsync(uri);
            return await Task.Run(() => (content));
        }

        public struct HTTPResult
        {
            public string content;
            public HttpStatusCode status;

            /// <summary>How long the server asked us to wait (Retry-After, e.g. with a 429), if it said.</summary>
            public TimeSpan? retryAfter;
        }

        /// <summary>
        /// Perform a GET request and return the content and status code. A timeout cancels the request (the task
        /// faults) instead of the shared client's 100 s.
        /// </summary>
        public static async Task<HTTPResult> GetAsyncWithStatus(string uri, string userAgent = null, TimeSpan? timeout = null)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
            using (var cancel = timeout.HasValue ? new CancellationTokenSource(timeout.Value) : new CancellationTokenSource())
            {
                // Some APIs refuse requests without one: adsb.lol answers 403 "User-Agent too generic". Set per
                // request, since the shared client's default is only added if the app had set it by then.
                userAgent = userAgent ?? Settings.Instance.UserAgent;
                if (!String.IsNullOrEmpty(userAgent))
                    request.Headers.TryAddWithoutValidation("User-Agent", userAgent);

                // The shared client: ADS-B polls every few seconds, and a new HttpClient per call leaks sockets.
                // The body is buffered inside SendAsync, so the timeout covers it too.
                using (var response = await client.SendAsync(request, cancel.Token).ConfigureAwait(false))
                {
                    var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                    TimeSpan? retryAfter = null;
                    var header = response.Headers.RetryAfter;
                    if (header != null)
                        retryAfter = header.Delta ?? (header.Date.HasValue ? header.Date.Value - DateTimeOffset.UtcNow : (TimeSpan?)null);

                    return new HTTPResult() { content = content, status = response.StatusCode, retryAfter = retryAfter };
                }
            }
        }

        public static event EventHandler<HttpRequestMessage> RequestModification;

        public static Task<bool> getFilefromNetAsync(string url, string saveto, Action<int, string> status = null)
        {
            return getFilefromNetAsync(url, saveto, CancellationToken.None, status);
        }

        public static async Task<bool> getFilefromNetAsync(string url, string saveto,
            CancellationToken cancellationToken, Action<int, string> status = null)
        {
            string temporary = cancellationToken.CanBeCanceled
                ? saveto + "." + Guid.NewGuid().ToString("N") + ".new"
                : saveto + ".new";
            try
            {
                log.Info("Get " + url);

                var request = new HttpRequestMessage(HttpMethod.Get, url);

                RequestModification?.Invoke(url, request);

                using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                // Closing the response interrupts a pending body read on .NET Framework.
                using (cancellationToken.Register(response.Dispose))
                {
                    lock (log)
                        log.Info(url + " " +(response).StatusCode.ToString());
                    if ((response).StatusCode != HttpStatusCode.OK)
                        return false;

                    if (File.Exists(saveto))
                    {
                        DateTime lastfilewrite = new FileInfo(saveto).LastWriteTime;
                        DateTime lasthttpmod = response.Content.Headers.LastModified.HasValue
                            ? response.Content.Headers.LastModified.Value.DateTime
                            : DateTime.MinValue;

                        if (lasthttpmod < lastfilewrite)
                        {
                            if ((response).Content.Headers.ContentLength == new FileInfo(saveto).Length)
                            {
                                lock (log)
                                    log.Info(url + " " + "got LastModified " + saveto + " " +
                                             (response).Content.Headers.LastModified +
                                             " vs " + new FileInfo(saveto).LastWriteTime);
                                response.Dispose();
                                return true;
                            }
                        }
                    }

                    int size = 0;
                    using (Stream resstream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (FileStream fs = new FileStream(temporary, FileMode.Create))
                    {
                        byte[] buf1 = new byte[1024];

                        DateTime lastupdate = DateTime.MinValue;
                        DateTime starttime = DateTime.Now;
                        var contlen = response.Content.Headers.ContentLength;

                        while (resstream.CanRead)
                        {
                            int len = await resstream.ReadAsync(buf1, 0, buf1.Length, cancellationToken).ConfigureAwait(false);
                            if (len == 0)
                                break;
                            fs.Write(buf1, 0, len);

                            size += len;

                            var elapsed = (DateTime.Now - starttime).TotalSeconds;
                            var percent = ((size / (float) contlen) * 100.0f);
                            if (lastupdate.Second != DateTime.Now.Second)
                            {
                                lastupdate = DateTime.Now;
                                log.InfoFormat("{0} bps {1} {2}s {3}% of {4}     \r", size / elapsed, size, elapsed,
                                    percent, contlen);
                                var timeleft = TimeSpan.FromSeconds(((elapsed / percent) * (100 - percent)));
                                status?.Invoke((int) percent,
                                    "Downloading.. ETA: " +
                                    //DateTime.Now.AddSeconds(((elapsed / percent) * (100 - percent))).ToShortTimeString()
                                    formatTimeSpan(timeleft)
                                );
                            }
                        }

                        fs.Flush();
                        fs.Close();
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    log.Info("Got " + url + " " + size);

                    if (File.Exists(saveto))
                    {
                        // try prevent System.UnauthorizedAccessException: Access to the path
                        GC.Collect();
                        File.SetAttributes(saveto, FileAttributes.Normal);
                        File.Replace(temporary, saveto, null);
                    }
                    else
                    {
                        File.Move(temporary, saveto);
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    lock (log)
                        log.Info("getFilefromNetAsync(): " + ex);
                }
                return false;
            }
            finally
            {
                if (cancellationToken.CanBeCanceled)
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static readonly object SITLCachePublication = new object();
        private static readonly Dictionary<string, SITLCacheRequests> ActiveSITLCacheRequests =
            new Dictionary<string, SITLCacheRequests>(
                Path.DirectorySeparatorChar == '\\' ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

        private sealed class SITLCacheRequests
        {
            public long Next;
            public long LastPublished;
            public int Count;
        }

        public static bool SITLFileHasReceipt(string path) => File.Exists(path + ".verified");

        public static bool HasVerifiedSITLFile(string path, string cacheKey, Uri source = null)
        {
            lock (SITLCachePublication)
                return ReadVerifiedSITLReceipt(path, cacheKey, source) != null;
        }

        private static string[] ReadVerifiedSITLReceipt(string path, string cacheKey, Uri source)
        {
            try
            {
                string[] receipt = File.ReadAllLines(path + ".verified");
                if (receipt.Length == 5 && receipt[0] == cacheKey &&
                    Uri.TryCreate(receipt[1], UriKind.Absolute, out var recordedSource) &&
                    (source == null || recordedSource.AbsoluteUri == source.AbsoluteUri) &&
                    receipt[2] == SITLFileDigest(path))
                    return receipt;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }

        public static Task<bool> GetVerifiedSITLFileAsync(Uri source, string path, string cacheKey,
            CancellationToken cancellationToken, TimeSpan? timeout) =>
            GetVerifiedSITLFileAsync(source, path, cacheKey, cancellationToken, timeout, null);

        public static async Task<bool> GetVerifiedSITLFileAsync(Uri source, string path, string cacheKey,
            CancellationToken cancellationToken, TimeSpan? timeout = null, Action<long, long?> progress = null)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".new";
            string receipt = path + ".verified";
            string temporaryReceipt = temporary + ".verified";
            string cachePath = Path.GetFullPath(path);
            SITLCacheRequests requests;
            long requestOrder;
            lock (SITLCachePublication)
            {
                if (!ActiveSITLCacheRequests.TryGetValue(cachePath, out requests))
                {
                    requests = new SITLCacheRequests();
                    ActiveSITLCacheRequests.Add(cachePath, requests);
                }

                requestOrder = ++requests.Next;
                requests.Count++;
            }

            try
            {
                using (var transfer = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                using (var request = new HttpRequestMessage(HttpMethod.Get, source))
                {
                    if (timeout.HasValue)
                        transfer.CancelAfter(timeout.Value);
                    if (!string.IsNullOrEmpty(Settings.Instance.UserAgent))
                        request.Headers.TryAddWithoutValidation("User-Agent", Settings.Instance.UserAgent);
                    RequestModification?.Invoke(source.AbsoluteUri, request);

                    string etag;
                    string lastModified;
                    using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                               transfer.Token).ConfigureAwait(false))
                    using (transfer.Token.Register(response.Dispose))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (response.StatusCode == HttpStatusCode.RequestTimeout || (int)response.StatusCode >= 500)
                            return HasVerifiedSITLFile(path, cacheKey, source);
                        if (response.StatusCode != HttpStatusCode.OK)
                            return false;

                        var headers = response.Content.Headers;
                        etag = response.Headers.ETag?.ToString() ?? "";
                        lastModified = headers.LastModified?.UtcDateTime.ToString("O") ?? "";
                        lock (SITLCachePublication)
                        {
                            var cached = ReadVerifiedSITLReceipt(path, cacheKey, source);
                            if (cached != null && headers.ContentLength == new FileInfo(path).Length &&
                                (etag.Length > 0 ? etag == cached[3] : lastModified.Length > 0 && lastModified == cached[4]))
                                return true;
                        }

                        progress?.Invoke(0, headers.ContentLength);
                        using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var output = new FileStream(temporary, FileMode.CreateNew))
                        {
                            if (progress == null)
                                await input.CopyToAsync(output, 81920, transfer.Token).ConfigureAwait(false);
                            else
                            {
                                var buffer = new byte[81920];
                                long received = 0;
                                int count;
                                while ((count = await input.ReadAsync(buffer, 0, buffer.Length, transfer.Token)
                                           .ConfigureAwait(false)) > 0)
                                {
                                    await output.WriteAsync(buffer, 0, count, transfer.Token).ConfigureAwait(false);
                                    received += count;
                                    progress(received, headers.ContentLength);
                                }
                            }
                        }

                        if (headers.ContentLength.HasValue && headers.ContentLength.Value != new FileInfo(temporary).Length)
                            throw new IOException("Downloaded SITL file is incomplete.");
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    if (!HasSITLExecutableHeader(temporary, path))
                        return false;

                    File.WriteAllLines(temporaryReceipt, new[]
                        { cacheKey, source.AbsoluteUri, SITLFileDigest(temporary), etag, lastModified });
                    return PublishVerifiedSITLCache(temporary, path, temporaryReceipt, receipt, cacheKey, source,
                        requests, requestOrder);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException ||
                ex is UnauthorizedAccessException || ex is OperationCanceledException || ex is ObjectDisposedException)
            {
                if (cancellationToken.IsCancellationRequested)
                    return false;

                log.Info("SITL download: " + ex);
                return HasVerifiedSITLFile(path, cacheKey, source);
            }
            finally
            {
                DeleteSITLTemporaryFile(temporary);
                DeleteSITLTemporaryFile(temporaryReceipt);
                lock (SITLCachePublication)
                {
                    if (--requests.Count == 0)
                        ActiveSITLCacheRequests.Remove(cachePath);
                }
            }
        }

        private static string SITLFileDigest(string path)
        {
            using (var input = File.OpenRead(path))
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(input));
        }

        private static bool HasSITLExecutableHeader(string stagingPath, string destination)
        {
            using (var stream = File.OpenRead(stagingPath))
            using (var reader = new BinaryReader(stream))
            {
                var header = reader.ReadBytes(64);
                if (string.IsNullOrEmpty(Path.GetExtension(destination)))
                {
                    return header.Length >= 52 && header[0] == 0x7f && header[1] == 'E' &&
                           header[2] == 'L' && header[3] == 'F' &&
                           (header[4] == 1 || (header[4] == 2 && header.Length == 64)) &&
                           (header[5] == 1 || header[5] == 2);
                }

                if (header.Length != 64 || header[0] != 'M' || header[1] != 'Z')
                    return false;
                int offset = BitConverter.ToInt32(header, 60);
                if (offset < 64 || offset > stream.Length - 4)
                    return false;
                stream.Position = offset;
                return reader.ReadUInt32() == 0x00004550; // PE signature
            }
        }

        private static bool PublishVerifiedSITLCache(string temporary, string path, string temporaryReceipt, string receipt,
            string cacheKey, Uri source, SITLCacheRequests requests, long requestOrder)
        {
            lock (SITLCachePublication)
            {
                if (requestOrder < requests.LastPublished)
                {
                    // Keep the newer pair if it remains verified for this cache.
                    var published = ReadVerifiedSITLReceipt(path, cacheKey, null);
                    if (published != null)
                        return published[1] == source.AbsoluteUri;
                }

                string previous = temporary + ".previous";
                bool hadPayload = File.Exists(path);
                if (hadPayload)
                    File.Replace(temporary, path, previous);
                else
                    File.Move(temporary, path);

                try
                {
                    ReplaceSITLCacheFile(temporaryReceipt, receipt);
                }
                catch
                {
                    // A failed receipt update must leave the previously verified payload usable.
                    if (hadPayload)
                        File.Replace(previous, path, null);
                    else
                        File.Delete(path);
                    throw;
                }

                requests.LastPublished = Math.Max(requests.LastPublished, requestOrder);
                DeleteSITLTemporaryFile(previous);
                return true;
            }
        }

        private static void ReplaceSITLCacheFile(string temporary, string path)
        {
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }

        private static void DeleteSITLTemporaryFile(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static Download()
        {
            if (!String.IsNullOrEmpty(Settings.Instance.UserAgent))
                client.DefaultRequestHeaders.Add("User-Agent", Settings.Instance.UserAgent);
        }

        static HttpClient client = new HttpClient();
        public static bool getFilefromNet(string url, string saveto, Action<int, string> status = null)
        {
            string temporary = saveto + ".new";
            try
            {
                using (var downloadClient = new HttpClient())
                {
                    downloadClient.DefaultRequestHeaders.Add("User-Agent", Settings.Instance.UserAgent);
                    downloadClient.Timeout = TimeSpan.FromSeconds(30);
                    using (var response = downloadClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())
                    {
                        if (!response.IsSuccessStatusCode) return false;
                        long? length = response.Content.Headers.ContentLength;
                        if (File.Exists(saveto) && length.HasValue &&
                            response.Content.Headers.LastModified.HasValue &&
                            response.Content.Headers.LastModified.Value.UtcDateTime <= File.GetLastWriteTimeUtc(saveto) &&
                            new FileInfo(saveto).Length == length.Value) return true;

                        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(saveto)));
                        using (var input = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                        using (var output = new FileStream(temporary, FileMode.Create))
                        {
                            var buffer = new byte[81920];
                            int count;
                            long received = 0;
                            var lastUpdate = DateTime.MinValue;
                            // Chunked responses have no Content-Length; read until EOF.
                            while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                output.Write(buffer, 0, count);
                                received += count;
                                if ((DateTime.UtcNow - lastUpdate).TotalSeconds >= 1)
                                {
                                    lastUpdate = DateTime.UtcNow;
                                    status?.Invoke(length > 0 ? (int)Math.Min(100, received * 100.0 / length.Value) : 0,
                                        "Downloading...");
                                }
                            }
                            if (length.HasValue && received != length.Value)
                                throw new IOException("Downloaded file size does not match Content-Length.");
                        }
                    }
                }
                if (File.Exists(saveto)) File.Replace(temporary, saveto, null);
                else File.Move(temporary, saveto);
                return true;
            }
            catch (Exception ex)
            {
                lock (log) log.Info("getFilefromNet(): " + ex);
                return false;
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static async Task<bool> CheckHTTPFileExistsAsync(string url)
        {
            return await Task.Run(() =>
            {
                return CheckHTTPFileExists(url);
            });
        }

        public static bool CheckHTTPFileExists(string url)
        {
            bool result = false;
            Uri uri;
            Uri.TryCreate(url, UriKind.Absolute, out uri);

            if (url == null || url == "" || uri == null)
                return false;

            var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", Settings.Instance.UserAgent);
            client.Timeout = TimeSpan.FromSeconds(30);
            var resp = client.SendAsync(new HttpRequestMessage(HttpMethod.Head, url)).Result;
            return resp.IsSuccessStatusCode;

        }

        //https://stackoverflow.com/questions/13606523/retrieving-partial-content-using-multiple-http-requsets-to-fetch-data-via-parlle
        [Obsolete]
        public static void ParallelDownloadFile(string uri, string filePath, int chunkSize = 0, Action<int,string> status = null)
        {
            if (uri == null)
                throw new ArgumentNullException("uri");

            // determine file size first
            long size = GetFileSize(uri);

            if (chunkSize == 0)
                chunkSize = 1024 * 1024 * 10;

            using (FileStream file = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Write))
            {
                file.SetLength(size); // set the length first

                var starttime = DateTime.Now;
                var got = 0L;
                DateTime lastupdate = DateTime.MinValue;

                object syncObject = new object(); // synchronize file writes
                Parallel.ForEach(LongRange(0, 1 + size / chunkSize), new ParallelOptions { MaxDegreeOfParallelism = 3 }, (start) =>
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
                    if (!String.IsNullOrEmpty(Settings.Instance.UserAgent))
                        ((HttpWebRequest)request).UserAgent = Settings.Instance.UserAgent;
                    var minrange = start * chunkSize;
                    var maxrange = Math.Min(start * chunkSize + chunkSize - 1, size);
                    request.AddRange(minrange, maxrange);
                    log.Info(String.Format("chunk {0} {1} {2}-{3}", start, uri, minrange, maxrange));
                    HttpWebResponse response = (HttpWebResponse)request.GetResponse();

                    log.Info(start + " " + uri + " " + response.StatusCode + " " + response.ContentLength);

                    if (response.StatusCode != HttpStatusCode.PartialContent && start != 0)
                    {
                        // fallback to single connection;
                        response.Close();
                        return;
                    }

                    using (Stream stream = response.GetResponseStream())
                    {
                        byte[] array = new byte[1024 * 80];
                        int count;
                        while ((count = stream.Read(array, 0, array.Length)) != 0)
                        {
                            lock (syncObject)
                            {
                                file.Seek(minrange, SeekOrigin.Begin);
                                file.Write(array, 0, count);
                                got += count;
                                minrange += count;
                                var elapsed = (DateTime.Now - starttime).TotalSeconds;
                                var percent = ((got / (float) size) * 100.0f);
                                if (lastupdate.Second != DateTime.Now.Second)
                                {
                                    lastupdate = DateTime.Now;
                                    Console.WriteLine("{0} bps {1} {2}s {3}% of {4}     \r", got / elapsed, got, elapsed,
                                        percent, size);
                                    var timeleft = TimeSpan.FromSeconds(((elapsed / percent) * (100 - percent)));
                                    status?.Invoke((int) percent,
                                        "Downloading.. ETA: " +
                                       //DateTime.Now.AddSeconds(((elapsed / percent) * (100 - percent))).ToShortTimeString()
                                        formatTimeSpan(timeleft)
                                        );
                                }
                            }
                        }
                    }
                });

                status?.Invoke(100, "Complete");
            }
        }

        private static string formatTimeSpan(TimeSpan timeleft)
        {
            if (timeleft.TotalHours >= 1)
                return timeleft.TotalHours.ToString("0.0") + " Hours";
            if (timeleft.TotalSeconds >= 60)
                return timeleft.Minutes + ":" + timeleft.Seconds.ToString("00") + " Minutes";

            return timeleft.Seconds + " Seconds";
        }

        static Dictionary<string,long> fileSizeCache = new Dictionary<string, long>();

        public static long GetFileSize(string uri)
        {
            if (uri == null)
                throw new ArgumentNullException("uri");

            lock (fileSizeCache)
            {
                if (fileSizeCache.ContainsKey(uri) && fileSizeCache[uri] > 0)
                    return fileSizeCache[uri];

                // Read headers only: querying a large ZIP must not download its body.
                using (var response = client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())
                {
                    response.EnsureSuccessStatusCode();
                    var length = response.Content.Headers.ContentLength ?? -1;
                    if (length > 0) fileSizeCache[uri] = length;
                    return length;
                }
            }
        }

        private static IEnumerable<long> LongRange(long start, long count)
        {
            long i = 0;
            while (true)
            {
                if (i >= count)
                {
                    yield break;
                }
                yield return start + i;
                i++;
            }
        }
    }
}
