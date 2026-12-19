using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Raporlar
{
    /// <summary>Öneri raporunun bir satırı.</summary>
    /// <param name="Lora">Yöntem ve LoRA boyutu tek metinde (ör. "QLoRA · r 8 / α 16"): dar pencerede sütun sayısı azalsın diye.</param>
    public sealed record OneriSatiri(
        string Proje, string VeriSeti, string Model, OneriStratejisi Strateji, string Lora,
        double OgrenmeOrani, int Epoch, int HedefVramGb, int Egitim, DateTime Olusturma);

    /// <summary>Her öneri: önerilen model, LoRA ayarları ve öneriyi kimin ürettiği (yapay zekâ / kural tabanlı).</summary>
    public sealed class OneriRaporu : Rapor<OneriSatiri>
    {
        public override string Ad => "Model Önerileri";
        public override string Aciklama => "Önerilen modeller, LoRA ayarları ve önerinin yapay zekâ ile mi kurallarla mı üretildiği.";
        public override string TarihAlani => "önerinin oluşturulma tarihi";
        public override string DosyaAdi => "model-onerileri-raporu";
        public override string BosMesaj => "Bu filtreye uyan öneri yok. Öneriler ekranından analiz edilmiş bir veri seti için öneri alabilirsiniz.";

        public override IReadOnlyList<RaporKolonu> Kolonlar { get; } =
        [
            new(nameof(OneriSatiri.Proje), "Proje", 120),
            new(nameof(OneriSatiri.VeriSeti), "Veri seti", Ozet: RaporOzetTuru.Say),
            new(nameof(OneriSatiri.Model), "Model", 110),
            new(nameof(OneriSatiri.Strateji), "Öneren", 115, Rozet: RaporRozeti.Strateji),
            new(nameof(OneriSatiri.Lora), "LoRA", 130),
            new(nameof(OneriSatiri.OgrenmeOrani), "LR", 60, "0.##E+0", true),   // LR: öğrenme oranı (learning rate)
            new(nameof(OneriSatiri.Epoch), "Epoch", 60, "0", true),
            new(nameof(OneriSatiri.HedefVramGb), "VRAM", 60, "0 'GB'", true),
            new(nameof(OneriSatiri.Olusturma), "Tarih", 90, "dd.MM.yyyy"),
        ];

        protected override IEnumerable<OneriSatiri> Satirlar(RaporKaynagi k, RaporFiltresi filtre) =>
            k.Oneriler
                .Where(o => filtre.TarihUygun(o.OlusturmaTarihi) && filtre.ProjeUygun(o.VeriSeti?.ProjeId ?? -1))
                .OrderByDescending(o => o.OlusturmaTarihi)
                .Select(o => new OneriSatiri(
                    o.VeriSeti?.Proje?.Ad ?? "-", o.VeriSeti?.Ad ?? "-", o.QwenModel?.KisaAd ?? "-", o.Strateji,
                    $"{o.Yontem} · r {o.Ayarlar.Rank} / α {o.Ayarlar.Alpha}",
                    o.Ayarlar.OgrenmeOrani, o.Ayarlar.EpochSayisi, o.HedefVramGb, k.Isler.Count(i => i.OneriId == o.Id), o.OlusturmaTarihi));

        protected override IReadOnlyList<RaporOzeti> Ozetler(IReadOnlyList<OneriSatiri> s)
        {
            var yz = s.Count(x => x.Strateji == OneriStratejisi.YapayZeka);
            var enCok = s.GroupBy(x => x.Model).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
            return
            [
                new("Toplam öneri", s.Count.ToString()),
                new("Yapay zekâ ile", s.Count == 0 ? "0" : $"{yz} ({Yuzde((double)yz / s.Count)})"),
                new("Kural tabanlı", (s.Count - yz).ToString()),
                new("En çok önerilen", enCok is null ? "-" : $"{enCok.Key} ({enCok.Count()})"),
            ];
        }
    }
}
