using System;

namespace Pervane.Tests
{
    // Gerçek donanım ve internetle elle kontrol. Yalnızca okur, hiçbir şey yazmaz.
    public static class LiveChecks
    {
        public static void Run()
        {
            Console.WriteLine("Canlı kontrol: henüz bir şey yok.");
        }
    }
}
