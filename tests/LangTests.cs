using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using T = Fanatic.Tests.TestRunner;

namespace Fanatic.Tests
{
    public static class LangTests
    {
        public static void TestEnglishWhenEn()
        {
            L.Lang = "en";
            try { T.Eq("Performance mode, live RPM and temperature", L.T("Performans modu, canlı devir ve sıcaklık"), "en çeviri"); }
            finally { L.Lang = "en"; }
        }

        public static void TestTurkishWhenTr()
        {
            L.Lang = "tr";
            try { T.Eq("Performans modu, canlı devir ve sıcaklık", L.T("Performans modu, canlı devir ve sıcaklık"), "tr aynen"); }
            finally { L.Lang = "en"; }
        }

        public static void TestMissingKeyReturnsTurkish()
        {
            L.Lang = "en";
            try { T.Eq("sözlükte olmayan metin", L.T("sözlükte olmayan metin"), "eksik anahtar Türkçe kalır"); }
            finally { L.Lang = "en"; }
        }

        public static void TestFormat()
        {
            try
            {
                L.Lang = "en";
                T.Eq("Charge limit set to 80%.", L.F("Şarj sınırı %{0} olarak ayarlandı.", 80), "en biçim");
                L.Lang = "tr";
                T.Eq("Şarj sınırı %80 olarak ayarlandı.", L.F("Şarj sınırı %{0} olarak ayarlandı.", 80), "tr biçim");
            }
            finally { L.Lang = "en"; }
        }

        public static void TestEffectNamesTranslated()
        {
            var missing = RgbEffects.All.SelectMany(e => new[] { e.Name, e.Group }).Distinct().Where(k => !L.Has(k)).ToList();
            T.True(missing.Count == 0, "çevirisi olmayan efekt adı/grubu: " + string.Join(" | ", missing));
        }

        // src/**/*.cs içindeki her L.T("...") / L.F("...") değişmezinin sözlükte İngilizcesi olmalı.
        public static void TestAllSourceKeysTranslated()
        {
            var src = Path.Combine(Directory.GetCurrentDirectory(), "src");
            T.True(Directory.Exists(src), "src klasörü bulunamadı (testler depo kökünden çalışmalı): " + src);
            var call = new Regex(@"\bL\.[TF]\(\s*""((?:[^""\\]|\\.)*)""");
            var missing = new List<string>();
            int count = 0;
            foreach (var file in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
            {
                if (Path.GetFileName(file) == "Lang.cs") continue;
                foreach (Match m in call.Matches(File.ReadAllText(file, Encoding.UTF8)))
                {
                    count++;
                    var key = Unescape(m.Groups[1].Value);
                    if (!L.Has(key)) missing.Add(Path.GetFileName(file) + ": " + key);
                }
            }
            T.True(count > 100, "taranan çağrı sayısı beklenenden az: " + count);
            T.True(missing.Count == 0, "çevirisi olmayan anahtarlar:\r\n  " + string.Join("\r\n  ", missing.Distinct()));
        }

        static string Unescape(string s)
        {
            return Regex.Replace(s, @"\\(.)", m =>
            {
                switch (m.Groups[1].Value)
                {
                    case "r": return "\r";
                    case "n": return "\n";
                    case "t": return "\t";
                    default: return m.Groups[1].Value;
                }
            });
        }

        public static void TestSettingsLanguage()
        {
            var dir = Path.Combine(Path.GetTempPath(), "fanatic-test", Path.GetRandomFileName());
            var path = Path.Combine(dir, "ayarlar.json");
            T.Eq("en", Settings.Load(path).Language, "dosya yok -> en");
            new Settings { Language = "tr" }.Save(path);
            T.Eq("tr", Settings.Load(path).Language, "tr korunur");
            new Settings { Language = "de" }.Save(path);
            T.Eq("en", Settings.Load(path).Language, "geçersiz -> en");
            new Settings { Language = null }.Save(path);
            T.Eq("en", Settings.Load(path).Language, "null -> en");
        }
    }
}
