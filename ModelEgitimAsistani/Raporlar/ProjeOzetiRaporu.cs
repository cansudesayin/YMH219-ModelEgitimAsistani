using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Raporlar
{
    /// <summary>Proje özeti raporunun bir satırı.</summary>
    public sealed record ProjeSatiri(
        string Proje, string Sahip, int VeriSeti, int Analizli, int Oneri, int YapayZeka, int Egitim, int Biten, DateTime Olusturma);

    /// <summary>Her proje için veri seti, öneri ve eğitim sayıları (ilişkili tabloların birlikte raporu).</summary>
    public sealed class ProjeOzetiRaporu : Rapor<ProjeSatiri>
    {
        public override string Ad => "Proje Özeti";
        public override string Aciklama => "Her projedeki veri seti, öneri ve eğitim işi sayıları.";
        public override string TarihAlani => "projenin oluşturulma tarihi";
        public override string DosyaAdi => "proje-ozeti-raporu";
        public override string BosMesaj => "Bu filtreye uyan proje yok. Projeler ekranından yeni bir proje oluşturabilirsiniz.";

        public override IReadOnlyList<RaporKolonu> Kolonlar { get; } =
        [
            new(nameof(ProjeSatiri.Proje), "Proje", Ozet: RaporOzetTuru.Say),
            new(nameof(ProjeSatiri.Sahip), "Sahip", 140),
            new(nameof(ProjeSatiri.VeriSeti), "Veri seti", 80, "0", true, RaporOzetTuru.Topla),
            new(nameof(ProjeSatiri.Analizli), "Analizli", 80, "0", true, RaporOzetTuru.Topla),
            new(nameof(ProjeSatiri.Oneri), "Öneri", 70, "0", true, RaporOzetTuru.Topla),
            new(nameof(ProjeSatiri.YapayZeka), "Yapay zekâ", 90, "0", true, RaporOzetTuru.Topla),
            new(nameof(ProjeSatiri.Egitim), "Eğitim", 70, "0", true, RaporOzetTuru.Topla),
            new(nameof(ProjeSatiri.Biten), "Biten", 70, "0", true, RaporOzetTuru.Topla),
        ];

        protected override IEnumerable<ProjeSatiri> Satirlar(RaporKaynagi k, RaporFiltresi filtre) =>
            k.Projeler
                .Where(p => filtre.TarihUygun(p.OlusturmaTarihi) && filtre.ProjeUygun(p.Id))
                .OrderBy(p => p.Ad, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
                .Select(p =>
                {
                    var veri = k.VeriSetleri.Where(v => v.ProjeId == p.Id).ToList();
                    var oneri = k.Oneriler.Where(o => o.VeriSeti?.ProjeId == p.Id).ToList();
                    var isler = k.Isler.Where(i => i.Oneri?.VeriSeti?.ProjeId == p.Id).ToList();
                    return new ProjeSatiri(p.Ad, p.Kullanici?.AdSoyad ?? "-", veri.Count, veri.Count(v => v.AnalizEdildiMi),
                        oneri.Count, oneri.Count(o => o.Strateji == OneriStratejisi.YapayZeka),
                        isler.Count, isler.Count(i => i.Durum == EgitimDurumu.Bitti), p.OlusturmaTarihi);
                });

        protected override IReadOnlyList<RaporOzeti> Ozetler(IReadOnlyList<ProjeSatiri> s) =>
        [
            new("Proje", s.Count.ToString()),
            new("Veri seti", s.Sum(x => x.VeriSeti).ToString()),
            new("Öneri", s.Sum(x => x.Oneri).ToString()),
            new("Eğitim işi", s.Sum(x => x.Egitim).ToString()),
            new("Tamamlanan", s.Sum(x => x.Biten).ToString()),
        ];
    }
}
