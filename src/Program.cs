using System;
using System.Net;
using System.Windows.Forms;

namespace Pervane
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // .NET Framework 4 varsayılan olarak TLS 1.2 kullanmaz; ASUS sunucusu bunu ister.
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("Beklenmeyen bir hata oluştu:\r\n\r\n" + e.Exception.Message, "Pervane", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new UI.MainForm());
        }
    }
}
