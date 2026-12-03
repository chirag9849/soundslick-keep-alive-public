// SoundSlickKeepAlive
// Keeps the Bluetooth audio stream to a speaker open by playing an inaudible signal into it,
// so the speaker never drops into the idle state it fails to wake up from.
// Usage:
//   SoundSlickKeepAlive.exe                 run in background (target name "Sound Slick")
//   SoundSlickKeepAlive.exe --name "X"      target any active output whose name contains X
//   SoundSlickKeepAlive.exe --silent        send digital silence instead of the faint 20 Hz tone
//   SoundSlickKeepAlive.exe --no-media-status   do not tell Windows that media is playing
//   SoundSlickKeepAlive.exe --level 0.001   tone level from 0 to 0.01 (default 0.0005, about -66 dBFS)
//   SoundSlickKeepAlive.exe --status        list outputs and live audio sessions
//                                           (prints only from the console build: .\build.ps1 -Console)
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Shown in Task Manager and in the exe's Properties > Details. The version lives in Program.Version.
[assembly: System.Reflection.AssemblyTitle("SoundSlick Keep-Alive")]
[assembly: System.Reflection.AssemblyProduct("SoundSlick Keep-Alive")]
[assembly: System.Reflection.AssemblyDescription("Keeps a Bluetooth speaker from going to sleep")]
[assembly: System.Reflection.AssemblyVersion(SoundSlickKeepAlive.Program.Version + ".0")]
[assembly: System.Reflection.AssemblyFileVersion(SoundSlickKeepAlive.Program.Version + ".0")]
[assembly: System.Reflection.AssemblyInformationalVersion(SoundSlickKeepAlive.Program.Version)]

namespace SoundSlickKeepAlive
{
    enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
    enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }

    [StructLayout(LayoutKind.Sequential)]
    struct PROPERTYKEY
    {
        public Guid fmtid; public int pid;
        public PROPERTYKEY(Guid g, int p) { fmtid = g; pid = p; }
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr p;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCo { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore props);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defPeriod, out long minPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioRenderClient
    {
        [PreserveSig] int GetBuffer(uint frames, out IntPtr data);
        [PreserveSig] int ReleaseBuffer(uint frames, uint flags);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr ctl);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr vol);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        [PreserveSig] int SetDisplayName(string v, IntPtr ctx);
        [PreserveSig] int GetIconPath(out IntPtr p);
        [PreserveSig] int SetIconPath(string v, IntPtr ctx);
        [PreserveSig] int GetGroupingParam(out Guid g);
        [PreserveSig] int SetGroupingParam(ref Guid g, IntPtr ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int GetSessionIdentifier(out IntPtr p);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr p);
        [PreserveSig] int GetProcessId(out uint pid);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }

    static class Program
    {
        // Keep in step with the newest heading in CHANGELOG.md.
        internal const string Version = "0.1.2";
        const int DEVICE_STATE_ACTIVE = 1;
        const int CLSCTX_ALL = 23;
        const int AUDCLNT_SHAREMODE_SHARED = 0;
        const uint AUDCLNT_BUFFERFLAGS_SILENT = 2;
        static readonly PROPERTYKEY PKEY_FriendlyName = new PROPERTYKEY(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
        static Guid IID_IAudioClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
        static Guid IID_IAudioRenderClient = new Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
        static Guid IID_IAudioSessionManager2 = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");

        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

        static string logPath;
        const string AlreadyRunning = "Another copy is already running, so this one exits. " +
            "To change options, end SoundSlickKeepAlive.exe in Task Manager, then start it again.";

        static string Num(float v) { return v.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        static void Log(string msg)
        {
            try
            {
                if (logPath == null) return;
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > 256 * 1024) fi.Delete(); // starts again; no second file
                // Invariant culture: the same Gregorian date and colons on every Windows language.
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
                    + "  " + msg + Environment.NewLine);
            }
            catch { }
        }

        static string FriendlyName(IMMDevice dev)
        {
            IPropertyStore ps;
            if (dev.OpenPropertyStore(0, out ps) != 0 || ps == null) return "";
            try
            {
                PROPERTYKEY k = PKEY_FriendlyName;
                PROPVARIANT pv;
                if (ps.GetValue(ref k, out pv) != 0) return "";
                string s = (pv.vt == 31 && pv.p != IntPtr.Zero) ? Marshal.PtrToStringUni(pv.p) : "";
                PropVariantClear(ref pv);
                return s;
            }
            finally { Marshal.ReleaseComObject(ps); }
        }

        const string HandsFree = "Hands-Free";

        // Returns the first active output whose name contains match, or null.
        // When nothing matches, seen lists every active output name (for the log), and skippedHandsFree
        // says whether a matching name was skipped for being a Hands-Free output.
        static IMMDevice FindTarget(IMMDeviceEnumerator en, string match, out string id, out string name,
            out string seen, out bool skippedHandsFree)
        {
            id = null; name = null; seen = null; skippedHandsFree = false;
            IMMDeviceCollection col;
            int hr = en.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out col);
            // A failed list usually means the audio system restarted under us. Throwing lets the main loop
            // log it once and make a new device list object, instead of asking the broken one forever.
            if (hr != 0 || col == null) throw new COMException("Could not list audio outputs", hr);
            seen = "";
            // A Bluetooth speaker with a microphone also shows a "Hands-Free" output. Opening that one switches
            // the speaker to call mode (mono, low quality), so it is skipped unless --name asks for it.
            bool allowHandsFree = match.IndexOf(HandsFree, StringComparison.OrdinalIgnoreCase) >= 0;
            int n; col.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                IMMDevice d;
                if (col.Item(i, out d) != 0) continue;
                string fn = FriendlyName(d);
                seen += (seen.Length > 0 ? "; " : "") + fn;
                bool named = fn.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0;
                bool handsFree = fn.IndexOf(HandsFree, StringComparison.OrdinalIgnoreCase) >= 0;
                if (named && handsFree && !allowHandsFree) skippedHandsFree = true;
                if (named && (allowHandsFree || !handsFree))
                {
                    d.GetId(out id); name = fn;
                    Marshal.ReleaseComObject(col);
                    return d;
                }
                Marshal.ReleaseComObject(d);
            }
            Marshal.ReleaseComObject(col);
            return null;
        }

        // ---------- keep-alive stream ----------
        static IAudioClient client;
        static IAudioRenderClient render;
        static uint bufferFrames;
        static string currentId;
        static ushort channels;
        static uint sampleRate;
        static bool isFloat;
        static double phase;
        static float level = 0.0005f;   // about -66 dBFS: inaudible, but not digital silence
        // Highest --level: about -40 dBFS, 20 times the default. A loud nonstop 20 Hz tone can harm a speaker,
        // and a keep-alive never needs more.
        const float MaxLevel = 0.01f;
        static float[] scratch = new float[0];
        static string targetName = "Sound Slick";

        static byte[] ReadBytes(IntPtr p, int offset, int count)
        {
            byte[] b = new byte[count];
            Marshal.Copy(new IntPtr(p.ToInt64() + offset), b, 0, count);
            return b;
        }

        // On failure, error says why; the caller decides whether to log it (a busy output fails every 2 s).
        static bool StartStream(IMMDevice dev, string id, out string error)
        {
            error = null;
            object o;
            int hr = dev.Activate(ref IID_IAudioClient, CLSCTX_ALL, IntPtr.Zero, out o);
            if (hr != 0) { error = "Activate failed 0x" + hr.ToString("X8"); return false; }
            IAudioClient ac = (IAudioClient)o;
            IntPtr fmt;
            hr = ac.GetMixFormat(out fmt);
            if (hr != 0) { error = "GetMixFormat failed 0x" + hr.ToString("X8"); Marshal.ReleaseComObject(ac); return false; }
            hr = ac.Initialize(AUDCLNT_SHAREMODE_SHARED, 0, 10000000 /* 1 s */, 0, fmt, IntPtr.Zero);
            if (hr != 0) { error = "Initialize failed 0x" + hr.ToString("X8"); Marshal.FreeCoTaskMem(fmt); Marshal.ReleaseComObject(ac); return false; }
            // Work out whether we can write a float signal (the normal Windows mix format).
            ushort tag = (ushort)Marshal.ReadInt16(fmt, 0);
            channels = (ushort)Marshal.ReadInt16(fmt, 2);
            sampleRate = (uint)Marshal.ReadInt32(fmt, 4);
            ushort bits = (ushort)Marshal.ReadInt16(fmt, 14);
            isFloat = bits == 32 && (tag == 3 || (tag == 0xFFFE &&
                new Guid(ReadBytes(fmt, 24, 16)) == new Guid("00000003-0000-0010-8000-00aa00389b71")));
            Marshal.FreeCoTaskMem(fmt);
            if (!isFloat) Log("Output format is not 32-bit float; sending silence instead of the tone.");
            ac.GetBufferSize(out bufferFrames);
            object rc;
            hr = ac.GetService(ref IID_IAudioRenderClient, out rc);
            if (hr != 0) { error = "GetService failed 0x" + hr.ToString("X8"); Marshal.ReleaseComObject(ac); return false; }
            client = ac; render = (IAudioRenderClient)rc;
            if (!Pump(out error)) { StopStream(); return false; }
            hr = client.Start();
            if (hr != 0) { error = "Start failed 0x" + hr.ToString("X8"); StopStream(); return false; }
            currentId = id;
            return true;
        }

        static bool Pump(out string error)
        {
            error = null;
            if (client == null) return false;
            uint padding;
            int hr = client.GetCurrentPadding(out padding);
            if (hr != 0) { error = "Stream lost 0x" + hr.ToString("X8"); return false; }
            uint avail = bufferFrames - padding;
            if (avail == 0) return true;
            IntPtr data;
            hr = render.GetBuffer(avail, out data);
            if (hr != 0) { error = "GetBuffer failed 0x" + hr.ToString("X8"); return false; }
            if (!isFloat || level <= 0f)
            {
                render.ReleaseBuffer(avail, AUDCLNT_BUFFERFLAGS_SILENT);
                return true;
            }
            // 20 Hz sine at a tiny level: below hearing at that frequency, and too low for small speakers to reproduce.
            int count = (int)avail * channels;
            if (scratch.Length < count) scratch = new float[count];
            double step = 2.0 * Math.PI * 20.0 / sampleRate;
            for (int f = 0; f < avail; f++)
            {
                float v = (float)(Math.Sin(phase) * level);
                phase += step; if (phase > 2.0 * Math.PI) phase -= 2.0 * Math.PI;
                for (int c = 0; c < channels; c++) scratch[f * channels + c] = v;
            }
            Marshal.Copy(scratch, 0, data, count);
            render.ReleaseBuffer(avail, 0);
            return true;
        }

        static void StopStream()
        {
            try { if (client != null) client.Stop(); } catch { }
            try { if (render != null) Marshal.ReleaseComObject(render); } catch { }
            try { if (client != null) Marshal.ReleaseComObject(client); } catch { }
            render = null; client = null; currentId = null;
        }

        // ---------- "now playing" signal ----------
        // The speaker only outputs sound while Windows reports (over Bluetooth AVRCP) that media is playing.
        // Browsers report that for YouTube; VLC and many other apps do not. So we report "Playing" ourselves.
        static Windows.Media.Playback.MediaPlayer mediaPlayer;
        static Windows.Media.SystemMediaTransportControls smtc;
        static bool reportPlaying = true; // --no-media-status turns this off
        static string lastMediaError;     // logged once, not at every scan

        static void SetNowPlaying(bool on)
        {
            if (on && !reportPlaying) return;
            try
            {
                if (on)
                {
                    if (mediaPlayer == null)
                    {
                        // Built in locals first, so a failure half way never leaves a half-made player behind.
                        Windows.Media.Playback.MediaPlayer mp = new Windows.Media.Playback.MediaPlayer();
                        try
                        {
                            mp.CommandManager.IsEnabled = false;
                            Windows.Media.SystemMediaTransportControls c = mp.SystemMediaTransportControls;
                            c.IsEnabled = true;
                            c.IsPlayEnabled = true;
                            c.IsPauseEnabled = true;
                            c.ButtonPressed += OnButtonPressed;
                            c.DisplayUpdater.Type = Windows.Media.MediaPlaybackType.Music;
                            c.DisplayUpdater.MusicProperties.Title = targetName + " keep-alive";
                            c.DisplayUpdater.Update();
                            mediaPlayer = mp; smtc = c;
                            lastMediaError = null;
                        }
                        finally { if (mediaPlayer != mp) mp.Dispose(); }
                    }
                    smtc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing;
                }
                else if (mediaPlayer != null)
                {
                    try
                    {
                        smtc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Stopped;
                        smtc.IsEnabled = false;
                        mediaPlayer.Dispose();
                    }
                    finally { mediaPlayer = null; smtc = null; } // never retried forever after a failure
                }
            }
            catch (Exception ex)
            {
                string msg = "Now-playing error: " + ex.Message;
                if (msg != lastMediaError) Log(msg + (on ? " Trying again at each check; this line is not repeated." : ""));
                lastMediaError = msg;
            }
        }

        static void OnButtonPressed(Windows.Media.SystemMediaTransportControls sender, Windows.Media.SystemMediaTransportControlsButtonPressedEventArgs e)
        {
            // Stay "playing" whatever button is pressed, so the speaker never mutes itself.
            try { sender.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing; } catch { }
        }

        static string wantedId; // the matching output last found, whether or not its stream runs
        static string lastSeen; // the output list last written to the log while nothing matched
        static string lastStartFail; // output id and error of the last failed start
        static int startFails;      // failed starts in a row with that same error
        const int StillFailingEvery = 1800; // tries: one an hour at one try every 2 s

        // A stream that starts, then breaks within a minute, again and again (a weak Bluetooth link) would write
        // two lines every few seconds and soon wipe the log. After FlapQuietAfter such breaks in a row, further
        // lines are replaced by one summary line a minute. Ticks are the main loop's 200 ms steps.
        static int ticks;            // main loop steps since start
        static int lastStartTick = int.MinValue / 2; // when a stream last started
        static int quickBreaks;      // streams in a row that broke within FlapWindow of starting
        static int hiddenBreaks;     // breaks not written to the log since the last summary
        static int lastFlapNote = int.MinValue / 2;
        static string lastBreak;     // the last break's message, for the summary
        const int FlapWindow = 300;  // ticks: one minute
        const int FlapQuietAfter = 3;

        static bool Flapping() { return quickBreaks > FlapQuietAfter; }

        static void StreamBroke(string lost)
        {
            quickBreaks = ticks - lastStartTick < FlapWindow ? quickBreaks + 1 : 0;
            if (Flapping()) { hiddenBreaks++; lastBreak = lost; }
            else Log(lost);
            StopStream(); // retried on next scan
        }

        static void StreamStarted(string name)
        {
            lastStartTick = ticks;
            if (!Flapping()) { Log("Keeping \"" + name + "\" awake."); return; }
            if (ticks - lastFlapNote < FlapWindow) return;
            Log("The stream to \"" + name + "\" keeps breaking and starting again. Breaks since the last line: " +
                hiddenBreaks + ", the last: " + lastBreak + ". Until it holds, this is written once a minute.");
            hiddenBreaks = 0; lastFlapNote = ticks;
        }

        static void FlapCheck()
        {
            // A stream that stays up for a minute ends the quiet period.
            if (Flapping() && client != null && ticks - lastStartTick >= FlapWindow)
            {
                Log("The stream has stayed up for a minute again. Breaks since the last line: " + hiddenBreaks + ".");
                quickBreaks = 0; hiddenBreaks = 0; lastFlapNote = int.MinValue / 2;
            }
        }

        static void RunKeepAlive(string match)
        {
            Log("Started v" + Version + ". Watching for outputs named like \"" + match + "\". Signal: " +
                (level > 0f ? "20 Hz tone at level " + Num(level) : "digital silence") + "." +
                (reportPlaying ? "" : " Not telling Windows that media is playing (--no-media-status)."));
            IMMDeviceEnumerator en = null;
            string lastError = null;
            while (true)
            {
                try
                {
                    if (ticks % 10 == 0) { Scan(ref en, match); lastError = null; } // every ~2 s: look for the speaker
                    string lost;
                    if (client != null && !Pump(out lost)) StreamBroke(lost);
                    FlapCheck();
                }
                catch (Exception ex)
                {
                    // Never let one bad moment end the app (it has no window, so it would just vanish).
                    // Log each new error once, let go of everything, and start again at the next scan.
                    string msg = ex.GetType().Name + ": " + ex.Message;
                    if (msg != lastError) Log("Error, retrying: " + msg);
                    lastError = msg;
                    StopStream();
                    SetNowPlaying(false);
                    if (en != null) { try { Marshal.ReleaseComObject(en); } catch { } en = null; }
                }
                ticks++;
                Thread.Sleep(200);
            }
        }

        static string StartHint(string error)
        {
            // AUDCLNT_E_DEVICE_IN_USE
            return error.IndexOf("0x8889000A", StringComparison.OrdinalIgnoreCase) >= 0
                ? " (another app is using this output in exclusive mode)" : "";
        }

        static void Scan(ref IMMDeviceEnumerator en, string match)
        {
            if (en == null) en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            string id, name, seen;
            bool skippedHandsFree;
            IMMDevice dev = null;
            dev = FindTarget(en, match, out id, out name, out seen, out skippedHandsFree); // errors: see RunKeepAlive
            try
            {
                if (dev != null && id != currentId)
                {
                    wantedId = id;
                    StopStream();
                    string err;
                    if (StartStream(dev, id, out err))
                    {
                        StreamStarted(name);
                        lastStartFail = null; startFails = 0;
                    }
                    else
                    {
                        // Logged once, then once an hour, so a busy output cannot fill the log.
                        string key = id + "|" + err;
                        startFails = key == lastStartFail ? startFails + 1 : 1;
                        lastStartFail = key;
                        if (startFails == 1)
                            Log("Cannot keep \"" + name + "\" awake yet: " + err + StartHint(err) + ". Trying again every 2 seconds.");
                        else if (startFails % StillFailingEvery == 0)
                            Log("Still cannot keep \"" + name + "\" awake: " + err + " (" + startFails + " tries).");
                    }
                    SetNowPlaying(true);
                }
                else if (dev == null && (wantedId != null || currentId != null || mediaPlayer != null))
                {
                    // Also when the stream broke first, which is the usual order when a speaker switches off:
                    // the stream is pumped every 200 ms, the device list read every 2 s.
                    Log("Speaker gone, releasing stream.");
                    wantedId = null; lastStartFail = null; startFails = 0;
                    if (hiddenBreaks > 0) Log("Stream breaks before that, not logged one by one: " + hiddenBreaks + ".");
                    quickBreaks = 0; hiddenBreaks = 0; lastFlapNote = int.MinValue / 2;
                    StopStream();
                    SetNowPlaying(false);
                }
                else if (dev != null && mediaPlayer == null)
                {
                    SetNowPlaying(true);
                }
                if (dev == null && seen != null && seen != lastSeen)
                {
                    // Tells a new user why nothing happens, and which name to give --name.
                    // Written again only when the list of outputs changes.
                    Log("No active output named like \"" + match + "\" yet. Active outputs: " +
                        (seen.Length > 0 ? seen : "none") + "." +
                        (skippedHandsFree ? " Outputs with \"" + HandsFree + "\" in the name are skipped unless --name includes it." : ""));
                    lastSeen = seen;
                }
                else if (dev != null) lastSeen = null;
            }
            finally { if (dev != null) Marshal.ReleaseComObject(dev); } // also when a start throws
        }

        // ---------- diagnostics ----------
        static void PrintStatus()
        {
            IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            IMMDevice def;
            string defId = "";
            if (en.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out def) == 0)
            {
                def.GetId(out defId);
                Console.WriteLine("Default output: " + FriendlyName(def));
            }
            IMMDeviceCollection col;
            int hr = en.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out col);
            if (hr != 0 || col == null)
            {
                Console.WriteLine("Could not list audio outputs (0x" + hr.ToString("X8") + "). Is the Windows Audio service running?");
                return;
            }
            int n; col.GetCount(out n);
            if (n == 0) Console.WriteLine("No active audio outputs.");
            for (int i = 0; i < n; i++)
            {
                IMMDevice d;
                if (col.Item(i, out d) != 0 || d == null) continue;
                string id; d.GetId(out id);
                Console.WriteLine();
                Console.WriteLine((id == defId ? "* " : "  ") + FriendlyName(d));
                object o;
                if (d.Activate(ref IID_IAudioSessionManager2, CLSCTX_ALL, IntPtr.Zero, out o) != 0) continue;
                IAudioSessionManager2 mgr = (IAudioSessionManager2)o;
                IAudioSessionEnumerator se;
                if (mgr.GetSessionEnumerator(out se) != 0 || se == null) continue;
                int sc; se.GetCount(out sc);
                for (int j = 0; j < sc; j++)
                {
                    object so; se.GetSession(j, out so);
                    IAudioSessionControl2 c2 = (IAudioSessionControl2)so;
                    int st; c2.GetState(out st);
                    uint pid; c2.GetProcessId(out pid);
                    float peak = 0; ((IAudioMeterInformation)so).GetPeakValue(out peak);
                    string pname = "system";
                    if (pid != 0) { try { pname = Process.GetProcessById((int)pid).ProcessName; } catch { pname = "pid " + pid; } }
                    string state = st == 1 ? "ACTIVE" : (st == 0 ? "inactive" : "expired");
                    Console.WriteLine(string.Format("      {0,-28} {1,-9} peak={2:0.000}", pname, state, peak));
                }
            }
        }

        const int MaxNameLength = 200; // longer than any Windows output name

        // The name goes into log lines: control characters (a line break would start a fake log line) become
        // spaces, and a huge name is cut so one line cannot pass the log's size limit.
        static string CleanName(string raw)
        {
            System.Text.StringBuilder b = new System.Text.StringBuilder(raw.Length);
            foreach (char c in raw) b.Append(char.IsControl(c) ? ' ' : c);
            string v = b.ToString().Trim();
            return v.Length > MaxNameLength ? v.Substring(0, MaxNameLength).Trim() : v;
        }

        [MTAThread]
        static int Main(string[] args)
        {
            string match = targetName;
            bool status = false, silent = false;
            // Notes about options that were not used. The app has no window, so they go to the log.
            System.Collections.Generic.List<string> notes = new System.Collections.Generic.List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--status") status = true;
                else if (a == "--silent") silent = true;
                else if (a == "--no-media-status") reportPlaying = false;
                else if ((a == "--name" || a == "--level") && (i + 1 >= args.Length || args[i + 1].StartsWith("--")))
                    notes.Add("Ignored " + a + ": it needs a value after it."); // "--name --silent" keeps --silent
                else if (a == "--name")
                {
                    string v = CleanName(args[++i]);
                    if (args[i].Trim().Length > MaxNameLength) notes.Add("--name was cut to its first " + MaxNameLength + " characters.");
                    if (v.Length > 0) match = v; // an empty name would match every output
                    else notes.Add("Ignored an empty --name; using \"" + match + "\".");
                }
                else if (a == "--level")
                {
                    string raw = args[++i];
                    float v;
                    if (float.TryParse(raw, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out v) && v >= 0f) // NaN fails here
                    {
                        if (v > MaxLevel)
                        {
                            notes.Add("--level " + raw + " lowered to " + Num(MaxLevel) + ", the highest allowed level.");
                            v = MaxLevel;
                        }
                        level = v;
                    }
                    else notes.Add("Ignored --level " + raw + " (use a number from 0 to " + Num(MaxLevel) +
                        ", written with a dot); keeping " + Num(level) + ".");
                }
                else if (a.StartsWith("--name=") || a.StartsWith("--level="))
                    notes.Add("Ignored " + a + ": put a space between the option and its value, not \"=\".");
                else notes.Add("Ignored unknown option " + a + ".");
            }
            if (silent)
            {
                if (level != 0.0005f) notes.Add("--silent was given, so --level is not used.");
                level = 0f;
            }
            targetName = match;
            if (status)
            {
                foreach (string note in notes) Console.WriteLine(note);
                try { PrintStatus(); return 0; }
                catch (Exception ex) { Console.WriteLine("--status failed: " + ex.Message); return 1; }
            }

            // Set before the one-copy check, so a second copy can say in the log why it exits.
            logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");
            bool created;
            Mutex m;
            try { m = new Mutex(true, "Local\\SoundSlickKeepAlive", out created); }
            catch (UnauthorizedAccessException) { Log(AlreadyRunning); return 0; } // a copy started as administrator
            using (m)
            {
                if (!created) { Log(AlreadyRunning); return 0; }
                foreach (string note in notes) Log(note);
                AppDomain.CurrentDomain.UnhandledException += delegate (object sender, UnhandledExceptionEventArgs e)
                {
                    Log("Stopped by an unexpected error: " + e.ExceptionObject);
                };
                RunKeepAlive(match);
            }
            return 0;
        }
    }
}
