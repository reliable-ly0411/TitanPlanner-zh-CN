using log4net;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;

namespace MissionPlanner.Utilities
{
    public partial class Speech : IDisposable, ISpeech, ISpeechWithCaption
    {
        private static readonly ILog log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private volatile bool enabled;
        public bool speechEnable { get => enabled; set => enabled = value; }

        // Serialize backend operations, including shutdown. SAPI completion never takes this gate.
        private readonly object engineGate = new object();
        private SpeechSynthesizer _speechwindows;
        private readonly HashSet<Process> festivalProcesses = new HashSet<Process>();
        private int festivalSubmissions;
        private volatile bool disposed;
        private readonly bool MONO;

        public bool IsReady
        {
            get
            {
                lock (engineGate)
                {
                    if (disposed) return false;
                    if (MONO) return festivalSubmissions == 0;
                    try
                    {
                        if (_speechwindows == null) return false;
                        if (_speechwindows.State == SynthesizerState.Ready) return true;
#if !LIB
                        lock (promptLock)
                            return previewPrompt != null && pendingSpeech.Count == 0;
#else
                        return false;
#endif
                    }
                    catch (Exception ex)
                    {
                        log.Warn("TTS: could not read synthesizer state", ex);
                        return false;
                    }
                }
            }
        }

        public Speech()
        {
            MONO = Type.GetType("Mono.Runtime") != null;
            log.Info("TTS: init, mono = " + MONO);
            if (!MONO) _speechwindows = new SpeechSynthesizer();
        }

        public void SpeakAsync(string text) => TrySpeakAsync(text);

        public bool TrySpeakAsync(string text) => SubmitSpeech(text, null);

        bool ISpeechWithCaption.TrySpeakAsync(string spoken, string caption) => SubmitSpeech(spoken, caption);

        private bool SubmitSpeech(string text, string caption)
        {
            if (disposed || !MainV2.speechEnabled() || String.IsNullOrWhiteSpace(text))
                return false;

            // Never interpret user text or unverified firmware as a Chinese phrase.
            bool chinese = caption != null && CultureInfo.CurrentUICulture.Name == "zh-CN";

            text = Regex.Replace(text, @"\bPreArm\b", "Pre Arm", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"\bdist\b", chinese ? "距离" : "distance", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"\bNAV\b", chinese ? "导航" : "Navigation", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"\b([0-9]+)m\b", chinese ? "$1 米" : "$1 meters", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"\b([0-9]+)ft\b", chinese ? "$1 英尺" : "$1 feet", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, chinese ? @"\b([0-9]+)baud\b" : @"\b([0-9]+)\bbaud\b",
                chinese ? "波特率 $1" : "$1 baudrate", RegexOptions.IgnoreCase);
            // Stop, for example, QHover from being pronounced "kohver"
            text = Regex.Replace(text, @"\bq((?!u)[a-z]+)", "q $1", RegexOptions.IgnoreCase);

            if (MONO) return SubmitFestival(text);

            lock (engineGate)
            {
                if (_speechwindows == null || !speechEnable) return false;
#if !LIB
                if (EnhancedSpeechLanguage || HasVoicePreview())
                    return QueueWindowsSpeech(text, false, caption);
#endif
                try
                {
                    var builder = new PromptBuilder(CultureInfo.CurrentUICulture);
                    builder.AppendText(text);
                    _speechwindows.SpeakAsync(builder);
                    return true;
                }
                catch (Exception ex)
                {
                    log.Warn("TTS: could not queue speech", ex);
                    return false;
                }
            }
        }

        private bool SubmitFestival(string text)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo("festival", "--tts")
                {
                    RedirectStandardInput = true, UseShellExecute = false, WorkingDirectory = "/bin"
                }
            };
            bool registered = false;
            try
            {
                // Send only plain text. Never interpolate speech into Festival's command language.
                StreamWriter input;
                lock (engineGate)
                {
                    if (disposed || !speechEnable) return false;
                    festivalSubmissions++;
                    festivalProcesses.Add(process);
                    registered = true;
                    process.Start();
                    input = process.StandardInput;
                    process.Exited += FestivalExited;
                    process.EnableRaisingEvents = true;
                }
                using (input) input.WriteLine(text);
                return true;
            }
            catch (Exception ex)
            {
                lock (engineGate)
                {
                    // Cancellation also interrupts any pending write to the pipe.
                    if (!festivalProcesses.Remove(process)) return false;
                }
                StopFestival(process);
                log.Warn("TTS: could not submit text to Festival", ex);
                return false;
            }
            finally
            {
                if (registered)
                {
                    lock (engineGate) festivalSubmissions--;
                }
                else process.Dispose();
            }
        }

        private void FestivalExited(object sender, EventArgs args)
        {
            var process = (Process)sender;
            lock (engineGate)
                if (!festivalProcesses.Remove(process)) return;

            process.Exited -= FestivalExited;
            try
            {
                if (process.ExitCode != 0) log.Warn("TTS: Festival exit code " + process.ExitCode);
            }
            catch (Exception ex) { log.Warn("TTS: could not read Festival exit code", ex); }
            finally { process.Dispose(); }
        }

        private void StopFestival(Process process)
        {
            process.Exited -= FestivalExited;
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { } // Already exited or never started.
            catch (Exception ex) { log.Warn("TTS: could not stop Festival", ex); }
            finally { process.Dispose(); }
        }

        private void StopAllFestivalProcesses()
        {
            Process[] processes;
            lock (engineGate)
            {
                processes = new Process[festivalProcesses.Count];
                festivalProcesses.CopyTo(processes);
                festivalProcesses.Clear();
            }
            foreach (var process in processes) StopFestival(process);
        }

        public void SpeakAsyncCancelAll()
        {
            if (MONO)
            {
                StopAllFestivalProcesses();
                return;
            }
            lock (engineGate)
            {
#if !LIB
                ClearWindowsPrompts();
#endif
                CancelAll(_speechwindows);
            }
        }

        private static void CancelAll(SpeechSynthesizer engine)
        {
            try { engine?.SpeakAsyncCancelAll(); }
            catch (Exception ex) { log.Warn("TTS: could not cancel speech", ex); }
        }

        public void Dispose()
        {
            SpeechSynthesizer engine;
            lock (engineGate)
            {
                if (disposed) return;
                disposed = true;
                engine = _speechwindows;
                _speechwindows = null;
#if !LIB
                ClearWindowsPrompts();
#endif
            }

            if (MONO) StopAllFestivalProcesses();
            if (engine != null)
            {
#if !LIB
                if (watchCompletion)
                {
                    try { engine.SpeakCompleted -= WindowsSpeechCompleted; }
                    catch (Exception ex) { log.Warn("TTS: could not detach speech callback", ex); }
                }
#endif
                CancelAll(engine);
                try { engine.Dispose(); }
                catch (Exception ex) { log.Warn("TTS: could not dispose synthesizer", ex); }
            }
            GC.SuppressFinalize(this);
        }
    }
}