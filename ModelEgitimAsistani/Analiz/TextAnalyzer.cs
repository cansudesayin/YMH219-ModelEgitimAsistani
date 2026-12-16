using System.Text.RegularExpressions;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// Düz metin (.txt) analizcisi (<see cref="DatasetAnalyzer"/>'dan KALITIM).
    /// Boş satırla ayrılan her paragraf (blok) bir örnektir; dosyada hiç boş satır yoksa her satır bir örnektir.
    /// Alan adı olmadığı için görev tahmini kuralını EZER (override): "Soru:/Cevap:" kalıbı varsa soru–cevap,
    /// yoksa metin üretimi.
    /// </summary>
    public partial class TextAnalyzer : DatasetAnalyzer
    {
        public override VeriFormati Format => VeriFormati.Metin;

        [GeneratedRegex(@"\n[ \t]*\n")]
        private static partial Regex BosSatirDeseni();

        [GeneratedRegex(@"^\s*(soru|s|question|q)\s*:", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
        private static partial Regex SoruKalibi();

        [GeneratedRegex(@"^\s*(cevap|c|yanıt|answer|a)\s*:", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
        private static partial Regex CevapKalibi();

        protected override OkumaSonucu OrnekleriOku(string icerik, string dosyaYolu)
        {
            var metin = icerik.Replace("\r\n", "\n").Replace('\r', '\n');
            var uyarilar = new List<string>();

            var bloklar = BosSatirDeseni().Split(metin).Select(b => b.Trim()).Where(b => b.Length > 0).ToList();
            if (bloklar.Count <= 1)
            {
                // Boş satır yok: her satır ayrı örnek kabul edilir.
                bloklar = metin.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
                uyarilar.Add("Dosyada boş satırla ayrılmış paragraf yok; her satır ayrı bir örnek sayıldı.");
            }

            var ornekler = bloklar.Select(b => new VeriOrnegi([new("metin", b)])).ToList();
            return new OkumaSonucu(ornekler, ["metin"], uyarilar);
        }

        /// <summary>POLİMORFİZM: taban sınıfın alan adına dayalı kuralı yerine metnin kalıbına bakılır.</summary>
        protected override (GorevTuru gorev, string gerekce) GorevTuruTahminEt(OkumaSonucu okuma)
        {
            var soruCevapli = okuma.Ornekler.Count(o => SoruKalibi().IsMatch(o.Metin) && CevapKalibi().IsMatch(o.Metin));
            if (soruCevapli >= okuma.Ornekler.Count / 2.0)
                return (GorevTuru.SoruCevap, $"Paragrafların {soruCevapli} tanesi \"Soru: ... Cevap: ...\" kalıbında.");

            return (GorevTuru.MetinUretimi,
                "Etiketsiz düz metin; model bu metinlerin konusunda ve üslubunda yeni metin üretmeyi öğrenir.");
        }
    }
}
