using System;
using System.Net;
using System.Windows.Forms;

namespace Fanatic
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // .NET Framework 4 varsayılan olarak TLS 1.2 kullanmaz; ASUS sunucusu bunu ister.
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Beklenmeyen bir hata oluştu:\r\n\r\n" + e.Exception.Message, "Fanatic", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            var form = new UI.MainForm();
            // Belgeler için ekran görüntüsü: Fanatic.exe --capture yol.png [fan|updates|system] [saniye]
            if (args.Length >= 2 && args[0] == "--capture")
                form.CaptureOffscreen(args[1], args.Length < 3 ? 0 : args[2] == "updates" ? 1 : args[2] == "system" ? 2 : 0, args.Length >= 4 ? int.Parse(args[3]) : 8);
            else if (Array.IndexOf(args, "--tray") >= 0)
                form.StartInTray();
            Application.Run(form);
        }
    }
}
