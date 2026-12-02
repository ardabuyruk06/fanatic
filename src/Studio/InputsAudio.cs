using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Fanatic.Studio
{
    // Yerinde, yinelemeli radix-2 FFT. Uzunluk 2'nin kuvveti olmalı.
    public static class Fft
    {
        public static void Transform(double[] re, double[] im)
        {
            int n = re.Length;
            if (n != im.Length || n == 0 || (n & (n - 1)) != 0) throw new ArgumentException("FFT length must be a power of two");
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2 * Math.PI / len;
                double wr = Math.Cos(ang), wi = Math.Sin(ang);
                int half = len >> 1;
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < half; k++)
                    {
                        int a = i + k, b = a + half;
                        double xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        double nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr; cr = nr;
                    }
                }
            }
        }

        public static double[] Hann(int n)
        {
            var w = new double[n];
            for (int i = 0; i < n; i++) w[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (n - 1));
            return w;
        }
    }

    // Tek bandın seviyesi: yavaş kendiliğinden kazanç (sönen tepe, mutlak taban) × kullanıcı kazancı, 0..1,
    // hızlı yükselme / ~120 ms bırakma. Sessizlikte (ham değer 0) 0'a iner.
    public class BandMeter
    {
        public const double Floor = 0.01, PeakDecaySeconds = 4, AttackSeconds = 0.015, ReleaseSeconds = 0.12;
        double peak = Floor, level;

        public double Level { get { return level; } }

        public double Feed(double raw, double gain, double dt)
        {
            if (double.IsNaN(raw) || raw < 0) raw = 0;
            if (dt <= 0) dt = 0.01;
            peak = Math.Max(Floor, Math.Max(raw, peak * Math.Exp(-dt / PeakDecaySeconds)));
            double target = Math.Max(0, Math.Min(1, raw / peak * gain));
            double tau = target > level ? AttackSeconds : ReleaseSeconds;
            level += (target - level) * (1 - Math.Exp(-dt / tau));
            if (level < 1e-3) level = 0;
            return level;
        }
    }

    // Sistemin ÇIKIŞ sesi (mikrofon değil): WASAPI geri döngü (loopback). Bütün COM nesneleri arka plandaki MTA
    // iş parçacığında açılır, kullanılır ve bırakılır. Hiçbir zaman istisna fırlatmaz; sorun Error'a yazılır.
    public class AudioLoopback : IDisposable
    {
        public const int N = 1024;
        public const double BassLo = 20, BassHi = 150, MidHi = 2000, TrebleHi = 8000;

        readonly object gate = new object();
        Thread thread;
        ManualResetEvent stopEvt;
        double bass, mid, treble, gain = 1;
        volatile string error;

        public double Bass { get { lock (gate) return bass; } }
        public double Mid { get { lock (gate) return mid; } }
        public double Treble { get { lock (gate) return treble; } }
        public string Error { get { return error; } }

        public double Gain
        {
            get { lock (gate) return gain; }
            set { lock (gate) gain = double.IsNaN(value) ? 1 : Math.Max(0.2, Math.Min(4, value)); }
        }

        public bool Running
        {
            get { lock (gate) return thread != null && thread.IsAlive; }
        }

        public void Start()
        {
            lock (gate)
            {
                if (thread != null && thread.IsAlive) return;
                error = null;
                stopEvt = new ManualResetEvent(false);
                thread = new Thread(Loop) { IsBackground = true, Name = "Fanatic AudioLoopback" };
                thread.SetApartmentState(ApartmentState.MTA);
                thread.Start(stopEvt);
            }
        }

        // İş parçacığını durdurur ve bekler; COM nesneleri ve akış iş parçacığının içinde bırakılır.
        public void Stop()
        {
            Thread t; ManualResetEvent e;
            lock (gate) { t = thread; e = stopEvt; thread = null; stopEvt = null; }
            if (t == null) return;
            e.Set();
            if (t != Thread.CurrentThread) t.Join();
            e.Close();
            lock (gate) { bass = mid = treble = 0; }
        }

        public void Dispose() { Stop(); }

        // Hann pencereli FFT'den bant genlikleri {bas, orta, tiz}. samples.Length 2'nin kuvveti olmalı.
        // Değer, bandın enerjisinin karekökü / (N/4): tam ölçekli bir sinüs ~1 civarı verir.
        public static double[] BandEnergies(double[] samples, int sampleRate)
        {
            int n = samples.Length;
            var w = Fft.Hann(n);
            var re = new double[n];
            var im = new double[n];
            for (int i = 0; i < n; i++) re[i] = samples[i] * w[i];
            Fft.Transform(re, im);
            return new[]
            {
                Band(re, im, sampleRate, BassLo, BassHi),
                Band(re, im, sampleRate, BassHi, MidHi),
                Band(re, im, sampleRate, MidHi, TrebleHi),
            };
        }

        static double Band(double[] re, double[] im, int fs, double lo, double hi)
        {
            int n = re.Length;
            int a = Math.Max(1, (int)Math.Ceiling(lo * n / fs));
            int b = Math.Min(n / 2, Math.Max(a, (int)Math.Ceiling(hi * n / fs) - 1));
            double e = 0;
            for (int k = a; k <= b; k++) e += re[k] * re[k] + im[k] * im[k];
            return Math.Sqrt(e) / (n / 4.0);
        }

        // Ara belleği çok kanallı karelerden tek kanala (ortalama) çevirir. float32 ya da 16 bit PCM.
        public static void ToMono(byte[] buf, int frames, int channels, bool isFloat, int bits, double[] dst)
        {
            int block = channels * bits / 8;
            for (int f = 0; f < frames; f++)
            {
                double sum = 0;
                for (int c = 0; c < channels; c++)
                {
                    int o = f * block + c * bits / 8;
                    sum += isFloat ? BitConverter.ToSingle(buf, o) : BitConverter.ToInt16(buf, o) / 32768.0;
                }
                dst[f] = sum / channels;
            }
        }

        void Loop(object state)
        {
            var stop = (ManualResetEvent)state;
            var meters = new[] { new BandMeter(), new BandMeter(), new BandMeter() };
            var ring = new double[N];
            var frame = new double[N];
            int pos = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double last = 0, lastData = -1;
            try
            {
                while (!stop.WaitOne(0))
                {
                    Capture cap = null;
                    try { cap = Capture.Open(); error = null; }
                    catch (Exception) { error = L.T("Ses aygıtı açılamadı."); }
                    if (cap == null)
                    {
                        Publish(0, 0, 0);
                        if (stop.WaitOne(2000)) break;
                        continue;
                    }
                    try
                    {
                        Array.Clear(ring, 0, N);
                        while (!stop.WaitOne(10))
                        {
                            int got;
                            int hr = cap.Read(ring, ref pos, out got);
                            double now = clock.Elapsed.TotalSeconds, dt = now - last;
                            last = now;
                            if (hr < 0) { error = L.T("Ses aygıtı açılamadı."); break; }   // aygıt değişti/çıkarıldı -> yeniden aç
                            if (got > 0) lastData = now;
                            double[] raw;
                            // Hiçbir şey çalmıyorsa geri döngü paket göndermez: bantlar sıfıra doğru bırakılır.
                            if (lastData >= 0 && now - lastData < 0.06)
                            {
                                for (int i = 0; i < N; i++) frame[i] = ring[(pos + i) % N];
                                raw = BandEnergies(frame, cap.SampleRate);
                            }
                            else raw = new double[3];
                            double g = Gain;
                            double b = meters[0].Feed(raw[0], g, dt), m = meters[1].Feed(raw[1], g, dt), t = meters[2].Feed(raw[2], g, dt);
                            Publish(b, m, t);
                        }
                    }
                    finally { cap.Dispose(); }
                    Publish(0, 0, 0);
                    if (stop.WaitOne(2000)) break;
                }
            }
            catch (Exception) { error = L.T("Ses aygıtı açılamadı."); }
            finally { Publish(0, 0, 0); }
        }

        void Publish(double b, double m, double t)
        {
            lock (gate) { bass = b; mid = m; treble = t; }
        }

        // Tek bir WASAPI geri döngü akışı. Yalnızca açıldığı iş parçacığında kullanılır.
        sealed class Capture : IDisposable
        {
            IMMDeviceEnumerator enumerator;
            IMMDevice device;
            IAudioClient client;
            IAudioCaptureClient capture;
            bool started;
            public int SampleRate, Channels, Bits;
            public bool IsFloat;
            byte[] buf = new byte[0];
            double[] mono = new double[0];

            public static Capture Open()
            {
                var c = new Capture();
                try { c.Init(); return c; }
                catch (Exception) { c.Dispose(); throw; }
            }

            void Init()
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                Check(enumerator.GetDefaultAudioEndpoint(eRender, eConsole, out device));
                object o;
                var iid = typeof(IAudioClient).GUID;
                Check(device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o));
                client = (IAudioClient)o;

                IntPtr fmt;
                Check(client.GetMixFormat(out fmt));
                try
                {
                    int tag = Marshal.ReadInt16(fmt, 0) & 0xFFFF;
                    Channels = Marshal.ReadInt16(fmt, 2);
                    SampleRate = Marshal.ReadInt32(fmt, 4);
                    Bits = Marshal.ReadInt16(fmt, 14);
                    if (tag == WAVE_FORMAT_EXTENSIBLE)
                    {
                        var sub = (Guid)Marshal.PtrToStructure(new IntPtr(fmt.ToInt64() + 24), typeof(Guid));
                        IsFloat = sub == SubtypeFloat;
                        if (!IsFloat && sub != SubtypePcm) throw new NotSupportedException();
                    }
                    else if (tag == WAVE_FORMAT_IEEE_FLOAT) IsFloat = true;
                    else if (tag != WAVE_FORMAT_PCM) throw new NotSupportedException();
                    if (Channels <= 0 || SampleRate <= 0 || (IsFloat ? Bits != 32 : Bits != 16)) throw new NotSupportedException();
                    Check(client.Initialize(AUDCLNT_SHAREMODE_SHARED, AUDCLNT_STREAMFLAGS_LOOPBACK, 1000000, 0, fmt, IntPtr.Zero));
                }
                finally { Marshal.FreeCoTaskMem(fmt); }

                var cid = typeof(IAudioCaptureClient).GUID;
                Check(client.GetService(ref cid, out o));
                capture = (IAudioCaptureClient)o;
                Check(client.Start());
                started = true;
            }

            // Bekleyen bütün paketleri halkaya yazar. Hata kodu (<0) aygıtın geçersizleştiğini vb. bildirir.
            public int Read(double[] ring, ref int pos, out int got)
            {
                got = 0;
                uint packet;
                int hr = capture.GetNextPacketSize(out packet);
                while (hr >= 0 && packet > 0)
                {
                    IntPtr data; uint frames, flags; ulong devPos, qpc;
                    hr = capture.GetBuffer(out data, out frames, out flags, out devPos, out qpc);
                    if (hr < 0 || hr == AUDCLNT_S_BUFFER_EMPTY) break;
                    int n = (int)frames;
                    if (mono.Length < n) mono = new double[n];
                    if ((flags & AUDCLNT_BUFFERFLAGS_SILENT) != 0 || data == IntPtr.Zero) Array.Clear(mono, 0, n);
                    else
                    {
                        int bytes = n * Channels * Bits / 8;
                        if (buf.Length < bytes) buf = new byte[bytes];
                        Marshal.Copy(data, buf, 0, bytes);
                        ToMono(buf, n, Channels, IsFloat, Bits, mono);
                    }
                    capture.ReleaseBuffer(frames);
                    for (int i = 0; i < n; i++) { ring[pos] = mono[i]; pos = (pos + 1) % ring.Length; }
                    got += n;
                    hr = capture.GetNextPacketSize(out packet);
                }
                return hr < 0 ? hr : 0;
            }

            public void Dispose()
            {
                try { if (started && client != null) client.Stop(); } catch (Exception) { }
                Release(capture); capture = null;
                Release(client); client = null;
                Release(device); device = null;
                Release(enumerator); enumerator = null;
            }

            static void Release(object o)
            {
                try { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); } catch (Exception) { }
            }

            static void Check(int hr)
            {
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            }
        }

        // --- WASAPI COM tanımları (vtable sırası mmdeviceapi.h / audioclient.h ile aynı olmalı) ---
        const int eRender = 0, eConsole = 0, CLSCTX_ALL = 0x17;
        const int AUDCLNT_SHAREMODE_SHARED = 0, AUDCLNT_STREAMFLAGS_LOOPBACK = 0x00020000;
        const int AUDCLNT_S_BUFFER_EMPTY = 0x08890001;
        const uint AUDCLNT_BUFFERFLAGS_SILENT = 0x2;
        const int WAVE_FORMAT_PCM = 1, WAVE_FORMAT_IEEE_FLOAT = 3, WAVE_FORMAT_EXTENSIBLE = 0xFFFE;
        static readonly Guid SubtypePcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        static readonly Guid SubtypeFloat = new Guid("00000003-0000-0010-8000-00aa00389b71");

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumeratorCo { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
            [PreserveSig] int OpenPropertyStore(int access, out IntPtr props);
            [PreserveSig] int GetId(out IntPtr id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient
        {
            [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
            [PreserveSig] int GetBufferSize(out uint frames);
            [PreserveSig] int GetStreamLatency(out long latency);
            [PreserveSig] int GetCurrentPadding(out uint padding);
            [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
            [PreserveSig] int GetMixFormat(out IntPtr format);
            [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr handle);
            [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        }

        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioCaptureClient
        {
            [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
            [PreserveSig] int ReleaseBuffer(uint frames);
            [PreserveSig] int GetNextPacketSize(out uint frames);
        }
    }
}
