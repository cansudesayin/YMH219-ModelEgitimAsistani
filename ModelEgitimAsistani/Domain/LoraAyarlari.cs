namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// LoRA ince ayar hiperparametreleri.
    ///
    /// Bu bir "değer nesnesi"dir (value object): kendi Id'si yoktur, bir <see cref="Oneri"/>'nin
    /// PARÇASIDIR (kompozisyon, "has-a" ilişkisi). EF Core bunu "owned type" olarak Oneriler tablosunun
    /// sütunlarına (Lora_Rank, Lora_Alpha, ...) yazar.
    /// Değiştirilemez: değerler yalnızca yapıcıda, doğrulanarak atanır.
    /// </summary>
    public sealed class LoraAyarlari
    {
        private LoraAyarlari() { }

        public LoraAyarlari(int rank, int alpha, double dropout, double ogrenmeOrani, int batchBoyutu,
                            int gradyanBirikimi, int epochSayisi, int maksimumDiziUzunlugu, bool qloraKullan,
                            string hedefModuller = "q_proj,k_proj,v_proj,o_proj")
        {
            Rank = Dogrula.Aralik(rank, 1, 256, "LoRA rank (r)");
            Alpha = Dogrula.Aralik(alpha, 1, 512, "LoRA alpha");
            Dropout = Dogrula.Aralik(dropout, 0.0, 0.5, "LoRA dropout");
            OgrenmeOrani = Dogrula.Aralik(ogrenmeOrani, 1e-6, 1e-2, "Öğrenme oranı");
            BatchBoyutu = Dogrula.Aralik(batchBoyutu, 1, 128, "Batch boyutu");
            GradyanBirikimi = Dogrula.Aralik(gradyanBirikimi, 1, 64, "Gradyan birikimi");
            EpochSayisi = Dogrula.Aralik(epochSayisi, 1, 20, "Epoch sayısı");
            MaksimumDiziUzunlugu = Dogrula.Aralik(maksimumDiziUzunlugu, 128, 32_768, "Maksimum dizi uzunluğu");
            QLoraKullan = qloraKullan;
            HedefModuller = Dogrula.ZorunluMetin(hedefModuller, "Hedef modüller", enFazla: 200);
        }

        /// <summary>LoRA matrislerinin rankı (r). Büyüdükçe öğrenme kapasitesi ve bellek artar.</summary>
        public int Rank { get; private set; }

        /// <summary>Ölçekleme katsayısı; genellikle rank'in 2 katı seçilir.</summary>
        public int Alpha { get; private set; }

        public double Dropout { get; private set; }
        public double OgrenmeOrani { get; private set; }
        public int BatchBoyutu { get; private set; }
        public int GradyanBirikimi { get; private set; }
        public int EpochSayisi { get; private set; }
        public int MaksimumDiziUzunlugu { get; private set; }

        /// <summary>true ise taban model 4-bit yüklenir (QLoRA); bellek ihtiyacı ciddi biçimde azalır.</summary>
        public bool QLoraKullan { get; private set; }

        /// <summary>LoRA uygulanacak katmanlar (virgülle ayrılmış).</summary>
        public string HedefModuller { get; private set; } = string.Empty;

        /// <summary>Gerçek (etkin) batch boyutu = batch × gradyan birikimi.</summary>
        public int EtkinBatchBoyutu => BatchBoyutu * GradyanBirikimi;

        public override string ToString() =>
            $"r={Rank}, α={Alpha}, lr={OgrenmeOrani:0.#####}, batch={BatchBoyutu}×{GradyanBirikimi}, epoch={EpochSayisi}" +
            (QLoraKullan ? ", QLoRA (4-bit)" : "");
    }
}
