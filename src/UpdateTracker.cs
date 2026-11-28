using System.Collections.Generic;
using System.Linq;

namespace Fanatic
{
    // Hangi güncellemelerin daha önce görüldüğünü tutar; yalnızca gerçekten yeni olanları bildirir.
    public static class UpdateTracker
    {
        const int MaxRemembered = 1000;

        public static string Key(UpdateItem i)
        {
            return (i.Category ?? "") + "|" + (i.Title ?? "") + "|" + (i.Version ?? "");
        }

        public static List<UpdateItem> NewSince(IEnumerable<UpdateItem> items, ISet<string> seen)
        {
            return items.Where(i => !seen.Contains(Key(i))).ToList();
        }

        // İlk kontrolde (hiç kayıt yokken) mevcut her şeyi "görüldü" sayar ve bildirim üretmez.
        // Sonraki kontrollerde yeni öğeleri döndürür ve onları da görüldü olarak kaydeder.
        public static List<UpdateItem> Check(Settings s, List<UpdateItem> items)
        {
            bool firstRun = s.SeenUpdates == null;
            var seen = new HashSet<string>(s.SeenUpdates ?? new string[0]);
            var fresh = NewSince(items, seen);
            foreach (var i in fresh) seen.Add(Key(i));
            var all = seen.ToList();
            if (all.Count > MaxRemembered) all = all.Skip(all.Count - MaxRemembered).ToList();
            s.SeenUpdates = all.ToArray();
            return firstRun ? new List<UpdateItem>() : fresh;
        }
    }
}
