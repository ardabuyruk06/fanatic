using System;

namespace Pervane.Tests
{
    // Gerçek donanım ve internetle elle kontrol. Yalnızca okur, hiçbir şey yazmaz.
    public static class LiveChecks
    {
        public static void Run()
        {
            var bios = AsusUpdates.Fetch(AsusUpdates.BiosUrl("FX506HC"), 20000);
            if (bios.Error != null) Console.WriteLine("BIOS hatası: " + bios.Error);
            else Console.WriteLine("En yeni BIOS: " + AsusUpdates.LatestBios(bios.Items).VersionNumber());

            var drivers = AsusUpdates.Fetch(AsusUpdates.DriversUrl("FX506HC"), 60000);
            if (drivers.Error != null) Console.WriteLine("Sürücü hatası: " + drivers.Error);
            else Console.WriteLine("Sürücü sayısı: " + drivers.Items.Count);
        }
    }
}
