using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Egitim
{
    /// <summary>
    /// Simülasyonun girdisi: eğitim işinin önerisinden (model + LoRA ayarları) ve veri setinin analizinden gelen değerler.
    /// Değiştirilemez değer nesnesi (record). Simülatör veritabanını bilmez; yalnızca bu planı alır.
    /// </summary>
    public sealed record EgitimPlani(
        int Tohum,                // rastgele sayı üretecinin başlangıcı: aynı iş her seferinde aynı eğriyi verir
        int EpochSayisi,
        int OrnekSayisi,
        int EtkinBatch,           // batch × gradyan birikimi
        double ParametreMilyar,
        double OgrenmeOrani,
        int Rank,
        bool QLora,
        string? Dil)
    {
        /// <summary>Bir epoch'taki optimizasyon adımı: örnek sayısı / etkin batch (yukarı yuvarlanır).</summary>
        public int EpochBasinaAdim => Math.Max(1, (int)Math.Ceiling(OrnekSayisi / (double)EtkinBatch));

        public int ToplamAdim => EpochBasinaAdim * EpochSayisi;

        /// <summary>
        /// Eğitim işinden plan çıkarır. İşin önerisi (modeli ve veri setiyle) yüklü olmalıdır
        /// (<see cref="Repositories.EgitimIsiRepository"/> bunları birlikte getirir).
        /// </summary>
        public static EgitimPlani Olustur(TrainingJob is_)
        {
            var oneri = is_.Oneri ?? throw new IsKuraliException("Eğitim işinin önerisi bulunamadı. Öneri silinmiş olabilir.");
            var model = oneri.QwenModel ?? throw new IsKuraliException("Önerilen model katalogda bulunamadı.");
            var veri = oneri.VeriSeti ?? throw new IsKuraliException("Önerinin veri seti bulunamadı.");
            var a = oneri.Ayarlar;
            return new EgitimPlani(
                Tohum: is_.Id,
                EpochSayisi: a.EpochSayisi,
                OrnekSayisi: Math.Max(1, veri.OrnekSayisi ?? 1),
                EtkinBatch: Math.Max(1, a.BatchBoyutu * a.GradyanBirikimi),
                ParametreMilyar: model.ParametreMilyar,
                OgrenmeOrani: a.OgrenmeOrani,
                Rank: a.Rank,
                QLora: a.QLoraKullan,
                Dil: veri.Dil);
        }
    }

    /// <summary>Simülasyonun bir ölçüm noktası (grafikteki bir nokta + ilerleme bilgisi).</summary>
    public sealed record SimulasyonAdimi(
        int Sira, int NoktaSayisi,
        double Epoch,            // kesirli epoch (ör. 1.5)
        int Adim, int ToplamAdim,
        double Kayip,
        double Yuzde);
}
