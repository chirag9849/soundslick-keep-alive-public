// SoundSlickKeepAlive
// Keeps the Bluetooth audio stream to a speaker open by playing an inaudible signal into it,
// so the speaker never drops into the idle state it fails to wake up from.
// Usage:
//   SoundSlickKeepAlive.exe                 run in background (target name "Sound Slick")
//   SoundSlickKeepAlive.exe --name "X"      target any active output whose name contains X
//   SoundSlickKeepAlive.exe --silent        send digital silence instead of the faint 20 Hz tone
//   SoundSlickKeepAlive.exe --level 0.001   tone level from 0 to 1 (default 0.0005, about -66 dBFS)
//   SoundSlickKeepAlive.exe --status        list outputs and live audio sessions
//                                           (prints only from the console build: .\build.ps1 -Console)
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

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

        static void Log(string msg)
        {
            try
            {
                if (logPath == null) return;
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > 256 * 1024) fi.Delete();
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
            }
            catch { }
        }

        static string FriendlyName(IMMDevice dev)
        {
            IPropertyStore ps;
            if (dev.OpenPropertyStore(0, out ps) != 0) return "";
            PROPERTYKEY k = PKEY_FriendlyName;
            PROPVARIANT pv;
            if (ps.GetValue(ref k, out pv) != 0) return "";
            string s = (pv.vt == 31 && pv.p != IntPtr.Zero) ? Marshal.PtrToStringUni(pv.p) : "";
            PropVariantClear(ref pv);
            Marshal.ReleaseComObject(ps);
            return s;
        }

        static IMMDevice FindTarget(IMMDeviceEnumerator en, string match, out string id, out string name)
        {
            id = null; name = null;
            IMMDeviceCollection col;
            if (en.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out col) != 0) return null;
            int n; col.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                IMMDevice d;
                if (col.Item(i, out d) != 0) continue;
                string fn = FriendlyName(d);
                if (fn.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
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
        static float[] scratch = new float[0];
        static string targetName = "Sound Slick";

        static byte[] ReadBytes(IntPtr p, int offset, int count)
        {
            byte[] b = new byte[count];
            Marshal.Copy(new IntPtr(p.ToInt64() + offset), b, 0, count);
            return b;
        }

        static bool StartStream(IMMDevice dev, string id)
        {
            object o;
            int hr = dev.Activate(ref IID_IAudioClient, CLSCTX_ALL, IntPtr.Zero, out o);
            if (hr != 0) { Log("Activate failed 0x" + hr.ToString("X8")); return false; }
            IAudioClient ac = (IAudioClient)o;
            IntPtr fmt;
            hr = ac.GetMixFormat(out fmt);
            if (hr != 0) { Log("GetMixFormat failed 0x" + hr.ToString("X8")); Marshal.ReleaseComObject(ac); return false; }
            hr = ac.Initialize(AUDCLNT_SHAREMODE_SHARED, 0, 10000000 /* 1 s */, 0, fmt, IntPtr.Zero);
            if (hr != 0) { Log("Initialize failed 0x" + hr.ToString("X8")); Marshal.FreeCoTaskMem(fmt); Marshal.ReleaseComObject(ac); return false; }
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
            if (hr != 0) { Log("GetService failed 0x" + hr.ToString("X8")); Marshal.ReleaseComObject(ac); return false; }
            client = ac; render = (IAudioRenderClient)rc;
            if (!Pump()) { StopStream(); return false; }
            hr = client.Start();
            if (hr != 0) { Log("Start failed 0x" + hr.ToString("X8")); StopStream(); return false; }
            currentId = id;
            return true;
        }

        static bool Pump()
        {
            if (client == null) return false;
            uint padding;
            int hr = client.GetCurrentPadding(out padding);
            if (hr != 0) { Log("Stream lost 0x" + hr.ToString("X8")); return false; }
            uint avail = bufferFrames - padding;
            if (avail == 0) return true;
            IntPtr data;
            hr = render.GetBuffer(avail, out data);
            if (hr != 0) { Log("GetBuffer failed 0x" + hr.ToString("X8")); return false; }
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

        static void SetNowPlaying(bool on)
        {
            try
            {
                if (on)
                {
                    if (mediaPlayer == null)
                    {
                        mediaPlayer = new Windows.Media.Playback.MediaPlayer();
                        mediaPlayer.CommandManager.IsEnabled = false;
                        smtc = mediaPlayer.SystemMediaTransportControls;
                        smtc.IsEnabled = true;
                        smtc.IsPlayEnabled = true;
                        smtc.IsPauseEnabled = true;
                        smtc.ButtonPressed += OnButtonPressed;
                        smtc.DisplayUpdater.Type = Windows.Media.MediaPlaybackType.Music;
                        smtc.DisplayUpdater.MusicProperties.Title = targetName + " keep-alive";
                        smtc.DisplayUpdater.Update();
                    }
                    smtc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing;
                }
                else if (mediaPlayer != null)
                {
                    smtc.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Stopped;
                    smtc.IsEnabled = false;
                    mediaPlayer.Dispose();
                    mediaPlayer = null; smtc = null;
                }
            }
            catch (Exception ex) { Log("Now-playing error: " + ex.Message); }
        }

        static void OnButtonPressed(Windows.Media.SystemMediaTransportControls sender, Windows.Media.SystemMediaTransportControlsButtonPressedEventArgs e)
        {
            // Stay "playing" whatever button is pressed, so the speaker never mutes itself.
            try { sender.PlaybackStatus = Windows.Media.MediaPlaybackStatus.Playing; } catch { }
        }

        static void RunKeepAlive(string match)
        {
            IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
            Log("Started. Watching for outputs named like \"" + match + "\".");
            int tick = 0;
            while (true)
            {
                if (tick % 10 == 0) // every ~2 s: look for the speaker
                {
                    string id, name;
                    IMMDevice dev = null;
                    try { dev = FindTarget(en, match, out id, out name); }
                    catch (Exception ex) { Log("Enumerate error: " + ex.Message); id = null; name = null; }
                    if (dev != null && id != currentId)
                    {
                        StopStream();
                        if (StartStream(dev, id)) Log("Keeping \"" + name + "\" awake.");
                        SetNowPlaying(true);
                    }
                    else if (dev == null && currentId != null)
                    {
                        Log("Speaker gone, releasing stream.");
                        StopStream();
                        SetNowPlaying(false);
                    }
                    else if (dev != null && mediaPlayer == null)
                    {
                        SetNowPlaying(true);
                    }
                    if (dev != null) Marshal.ReleaseComObject(dev);
                }
                if (client != null && !Pump()) StopStream(); // retried on next scan
                tick++;
                Thread.Sleep(200);
            }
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
            en.EnumAudioEndpoints(EDataFlow.eRender, DEVICE_STATE_ACTIVE, out col);
            int n; col.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                IMMDevice d; col.Item(i, out d);
                string id; d.GetId(out id);
                Console.WriteLine();
                Console.WriteLine((id == defId ? "* " : "  ") + FriendlyName(d));
                object o;
                if (d.Activate(ref IID_IAudioSessionManager2, CLSCTX_ALL, IntPtr.Zero, out o) != 0) continue;
                IAudioSessionManager2 mgr = (IAudioSessionManager2)o;
                IAudioSessionEnumerator se; mgr.GetSessionEnumerator(out se);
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

        [MTAThread]
        static int Main(string[] args)
        {
            string match = targetName;
            bool status = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--status") status = true;
                else if (args[i] == "--name" && i + 1 < args.Length) match = args[++i];
                else if (args[i] == "--silent") level = 0f;
                else if (args[i] == "--level" && i + 1 < args.Length)
                {
                    float v;
                    if (float.TryParse(args[++i], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out v) && v >= 0f && v <= 1f)
                        level = v; // anything else keeps the default level
                }
            }
            targetName = match;
            if (status) { PrintStatus(); return 0; }

            bool created;
            using (Mutex m = new Mutex(true, "Local\\SoundSlickKeepAlive", out created))
            {
                if (!created) return 0; // already running
                logPath = Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName), "log.txt");
                RunKeepAlive(match);
            }
            return 0;
        }
    }
}
