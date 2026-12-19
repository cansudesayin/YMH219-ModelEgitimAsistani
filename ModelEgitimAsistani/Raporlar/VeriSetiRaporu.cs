using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Raporlar
{
    /// <summary>Veri seti analiz raporunun bir satırı.</summary>
    public sealed record VeriSetiSatiri(
        string Proje, string VeriSeti, VeriFormati Format, bool Analizli, int? Ornek, GorevTuru Gorev, string? Dil,
        int? OrtToken, int? MaksToken, double? BoyutKb, int Oneri, DateTime Eklenme)
    {
        /// <summary>Ortalama ve en uzun token tek sütunda ("49 / 75"): dar pencerede sütun sayısı azalsın diye.</summary>
        public string Token => OrtToken is null ? "-" : $"{OrtToken:#,0} / {MaksToken:#,0}";
    }

    /// <summary>Her veri seti: biçim, analiz sonucu (örnek sayısı, görev türü, dil, token uzunlukları) ve öneri sayısı.</summary>
    public sealed class VeriSetiRaporu : Rapor<VeriSetiSatiri>
    {
        public override string Ad => "Veri Seti Analizleri";
        public override string Aciklama => "Veri setlerinin biçimi ve analiz sonuçları: örnek sayısı, görev türü, dil, token uzunlukları.";
        public override string TarihAlani => "veri setinin eklenme tarihi";
        public override string DosyaAdi => "veri-seti-analiz-raporu";
        public override string BosMesaj => "Bu filtreye uyan veri seti yok. Veri Setleri ekranından CSV / JSON / TXT dosyası ekleyebilirsiniz.";

        public override IReadOnlyList<RaporKolonu> Kolonlar { get; } =
        [
            new(nameof(VeriSetiSatiri.Proje), "Proje", 120),
            new(nameof(VeriSetiSatiri.VeriSeti), "Veri seti", Ozet: RaporOzetTuru.Say),
            new(nameof(VeriSetiSatiri.Format), "Biçim", 70),
            new(nameof(VeriSetiSatiri.Analizli), "Analiz", 85, Rozet: RaporRozeti.Analiz),
            new(nameof(VeriSetiSatiri.Ornek), "Örnek", 70, "#,0", true, RaporOzetTuru.Topla),
            new(nameof(VeriSetiSatiri.Gorev), "Görev", 110),
            new(nameof(VeriSetiSatiri.Token), "Token", 85),   // "ortalama / en uzun"
            new(nameof(VeriSetiSatiri.BoyutKb), "Boyut", 75, "#,0.0 'KB'", true, RaporOzetTuru.Topla),
            new(nameof(VeriSetiSatiri.Eklenme), "Tarih", 90, "dd.MM.yyyy"),
        ];

        protected override IEnumerable<VeriSetiSatiri> Satirlar(RaporKaynagi k, RaporFiltresi filtre) =>
            k.VeriSetleri
                .Where(v => filtre.TarihUygun(v.OlusturmaTarihi) && filtre.ProjeUygun(v.ProjeId))
                .OrderByDescending(v => v.OlusturmaTarihi)
                .Select(v => new VeriSetiSatiri(
                    v.Proje?.Ad ?? "-", v.Ad, v.Format, v.AnalizEdildiMi, v.OrnekSayisi, v.GorevTuru, v.Dil,
                    v.OrtalamaTokenSayisi, v.MaksimumTokenSayisi,
                    v.DosyaBoyutuBayt is long b ? Math.Round(b / 1024.0, 1) : null,
                    k.Oneriler.Count(o => o.VeriSetiId == v.Id), v.OlusturmaTarihi));

        protected override IReadOnlyList<RaporOzeti> Ozetler(IReadOnlyList<VeriSetiSatiri> s)
        {
            var enSik = s.Where(x => x.Analizli).GroupBy(x => x.Gorev).OrderByDescending(g => g.Count()).FirstOrDefault();
            return
            [
                new("Veri seti", s.Count.ToString()),
                new("Analiz edilen", s.Count(x => x.Analizli).ToString()),
                new("Toplam örnek", s.Sum(x => x.Ornek ?? 0).ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))),
                new("En sık görev", enSik is null ? "-" : enSik.Key.GorunenAd()),
            ];
        }
    }
}
