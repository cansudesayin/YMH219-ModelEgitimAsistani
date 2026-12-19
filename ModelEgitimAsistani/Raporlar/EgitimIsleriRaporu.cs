using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Raporlar
{
    /// <summary>Eğitim işleri raporunun bir satırı (değiştirilemez kayıt).</summary>
    public sealed record EgitimIsiSatiri(
        string Proje, string VeriSeti, string Is, string Model, EgitimModu Mod, EgitimDurumu Durum, int Epoch,
        double? IlkKayip, double? SonKayip, double? KayipDususu, double? SureSn, DateTime Olusturma)
    {
        /// <summary>İlk ve son loss tek sütunda ("2,772 → 0,880"): dar pencerede sütun sayısı azalsın diye.</summary>
        public string Kayip => IlkKayip is null ? (SonKayip is null ? "-" : $"{SonKayip:0.000}") : $"{IlkKayip:0.000} → {SonKayip:0.000}";
    }

    /// <summary>
    /// Her eğitim işi: durum, model, loss'un başlangıçtan sona ne kadar düştüğü ve simülasyon süresi.
    /// <see cref="Rapor{TSatir}"/>'dan türer (kalıtım); yalnızca satırları ve özetleri üretir.
    /// </summary>
    public sealed class EgitimIsleriRaporu : Rapor<EgitimIsiSatiri>
    {
        public override string Ad => "Eğitim İşleri";
        public override string Aciklama => "Her eğitim işinin durumu, modeli, loss değerleri ve süresi.";
        public override string TarihAlani => "eğitim işinin oluşturulma tarihi";
        public override string DosyaAdi => "egitim-isleri-raporu";
        public override string BosMesaj => "Bu filtreye uyan eğitim işi yok. Eğitim İşleri ekranından yeni bir iş oluşturabilirsiniz.";

        public override IReadOnlyList<RaporKolonu> Kolonlar { get; } =
        [
            new(nameof(EgitimIsiSatiri.Proje), "Proje", 120),
            new(nameof(EgitimIsiSatiri.Is), "Eğitim işi", Ozet: RaporOzetTuru.Say),
            new(nameof(EgitimIsiSatiri.Model), "Model", 110),
            new(nameof(EgitimIsiSatiri.Mod), "Mod", 80),
            new(nameof(EgitimIsiSatiri.Durum), "Durum", 90, Rozet: RaporRozeti.EgitimDurumu),
            new(nameof(EgitimIsiSatiri.Kayip), "Loss", 110),   // ilk → son
            new(nameof(EgitimIsiSatiri.KayipDususu), "Düşüş", 70, "P0", true, RaporOzetTuru.Ortalama),
            new(nameof(EgitimIsiSatiri.SureSn), "Süre", 70, "0 'sn'", true, RaporOzetTuru.Topla),
            new(nameof(EgitimIsiSatiri.Olusturma), "Tarih", 110, "dd.MM.yy HH:mm"),
        ];

        protected override IEnumerable<EgitimIsiSatiri> Satirlar(RaporKaynagi kaynak, RaporFiltresi filtre) =>
            kaynak.Isler
                .Where(i => filtre.TarihUygun(i.OlusturmaTarihi) && filtre.ProjeUygun(i.Oneri?.VeriSeti?.ProjeId ?? -1))
                .OrderByDescending(i => i.OlusturmaTarihi)
                .Select(Satir);

        static EgitimIsiSatiri Satir(TrainingJob i)
        {
            var noktalar = i.KayipNoktalari;
            double? ilk = noktalar.Count > 0 ? noktalar[0].Kayip : null;
            double? son = noktalar.Count > 0 ? noktalar[^1].Kayip : i.SonKayip;
            double? dusus = noktalar.Count > 1 && ilk > 0 ? (ilk - son) / ilk : null;
            double? sure = i.BaslangicTarihi is null ? null : Math.Round(i.Sure!.Value.TotalSeconds);
            return new EgitimIsiSatiri(
                i.Oneri?.VeriSeti?.Proje?.Ad ?? "-", i.Oneri?.VeriSeti?.Ad ?? "-", i.Ad, i.Oneri?.QwenModel?.KisaAd ?? "-",
                i.Mod, i.Durum, i.Oneri?.Ayarlar.EpochSayisi ?? 0, ilk, son, dusus, sure, i.OlusturmaTarihi);
        }

        protected override IReadOnlyList<RaporOzeti> Ozetler(IReadOnlyList<EgitimIsiSatiri> s)
        {
            var dususler = s.Where(x => x.KayipDususu is not null).Select(x => x.KayipDususu!.Value).ToList();
            return
            [
                new("Toplam iş", s.Count.ToString()),
                new("Bitti", s.Count(x => x.Durum == EgitimDurumu.Bitti).ToString()),
                new("Çalışıyor", s.Count(x => x.Durum == EgitimDurumu.Calisiyor).ToString()),
                new("Bekliyor", s.Count(x => x.Durum == EgitimDurumu.Bekliyor).ToString()),
                new("Ort. loss düşüşü", dususler.Count > 0 ? Yuzde(dususler.Average()) : "-"),
            ];
        }
    }
}
