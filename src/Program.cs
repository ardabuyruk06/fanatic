using System;
using System.Net;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]

namespace Fanatic
{
    static class Program
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool SetDefaultDllDirectories(uint flags);

        [STAThread]
        static void Main(string[] args)
        {
            // DLL'ler yalnızca System32'den yüklensin (exe'nin yanına bırakılmış sahte DLL'ler yüklenmez).
            try { SetDefaultDllDirectories(0x00000800); } catch (Exception) { }

            // .NET Framework 4 varsayılan olarak TLS 1.2 kullanmaz; ASUS sunucusu bunu ister.
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;

            // Arayüz dili: kayıtlı ayar (varsayılan İngilizce). FANATIC_LANG=en|tr ortam değişkeni ayarı geçersiz kılar
            // (ör. ekran görüntülerini iki dilde almak için); başka değerler yok sayılır.
            var env = Environment.GetEnvironmentVariable("FANATIC_LANG");
            L.Lang = env == "en" || env == "tr" ? env : Settings.Load(Settings.DefaultPath()).Language;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(L.F("Beklenmeyen bir hata oluştu:\r\n\r\n{0}", e.Exception.Message), "Fanatic", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            bool capture = args.Length >= 2 && args[0] == "--capture";
            if (capture)
            {
                // Belgeler için ekran görüntüsü: Fanatic.exe --capture yol.png [fan|updates|system] [saniye]
                int seconds;
                if (args.Length < 4 || !int.TryParse(args[3], out seconds)) seconds = 8;
                var shot = new UI.MainForm();
                shot.CaptureOffscreen(args[1], args.Length < 3 ? 0 : args[2] == "updates" ? 1 : args[2] == "light" ? 2 : args[2] == "system" ? 3 : args[2] == "power" ? 4 : 0, Math.Max(1, Math.Min(60, seconds)));
                Application.Run(shot);
                return;
            }

            // Tek kopya: Fanatic zaten çalışıyorsa (ör. tepside) onu öne getir ve çık.
            // --restart (dil değişince): eski kopya kapanana kadar en fazla 10 sn bekle, sonra devam et.
            bool first;
            Mutex mutex;
            if (Array.IndexOf(args, "--restart") >= 0)
            {
                mutex = new Mutex(false, @"Local\Fanatic.TekKopya");
                try { first = mutex.WaitOne(10000); }
                catch (AbandonedMutexException) { first = true; }   // eski kopya bırakmadan çıktı: sahiplik bizde
            }
            else mutex = new Mutex(true, @"Local\Fanatic.TekKopya", out first);
            using (mutex)
            using (var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Fanatic.Goster"))
            {
                if (!first)
                {
                    showSignal.Set();
                    return;
                }
                var form = new UI.MainForm();
                if (Array.IndexOf(args, "--tray") >= 0) form.StartInTray();
                form.InitializeForUser();
                var listener = new Thread(delegate ()
                {
                    while (showSignal.WaitOne())
                    {
                        try { form.BeginInvoke(new Action(form.RestoreFromTray)); } catch (Exception) { return; }
                    }
                }) { IsBackground = true, Name = "Fanatic tek kopya" };
                listener.Start();
                Application.Run(form);
            }
        }
    }
}
