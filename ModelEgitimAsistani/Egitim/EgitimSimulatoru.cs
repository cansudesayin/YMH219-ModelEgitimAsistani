namespace ModelEgitimAsistani.Egitim
{
    /// <summary>
    /// GERÇEK GPU EĞİTİMİ YAPMAZ: LoRA eğitiminin loss eğrisini gerçeğe benzer biçimde ÜRETİR.
    ///
    /// Eğri: loss(x) = taban + (başlangıç − taban) · e^(−k·x) + küçük gürültü   (x = kesirli epoch)
    ///  - başlangıç (~2,3–3,0): önceden eğitilmiş modelin bu veri üzerindeki ilk kaybı; Türkçe metinde biraz daha yüksek
    ///    (Qwen'in eğitim verisinde Türkçe daha az).
    ///  - taban: büyük model daha düşük kayba iner (0,5B ≈ 1,0 · 7B ≈ 0,6); çok az veride model ezberlediği için eğitim kaybı
    ///    daha da düşer; QLoRA (4-bit) biraz yüksek kalır.
    ///  - k (düşüş hızı): öğrenme oranıyla artar.
    ///  - gürültü: başta büyük, sonra azalır (gerçek eğitim eğrisi de titrektir).
    /// Aynı iş için hep aynı eğri çıkar (rastgele üreteç işin Id'siyle başlatılır) → sonuç tekrarlanabilir, test edilebilir.
    ///
    /// Statik ve SAF (pure) sınıftır: veritabanı, zaman, arayüz bilmez; yalnızca plandan nokta listesi üretir.
    /// Zamanlamayı ve kaydetmeyi <see cref="EgitimYoneticisi"/> yapar.
    /// </summary>
    public static class EgitimSimulatoru
    {
        /// <summary>Her epoch için grafikte kaç nokta (eğri düzgün görünsün diye).</summary>
        const int EpochBasinaNokta = 12;

        /// <summary>Simülasyon en az 24 nokta üretir (1 epoch'luk işte de eğri görünsün).</summary>
        const int EnAzNokta = 24;

        public static IReadOnlyList<SimulasyonAdimi> Adimlar(EgitimPlani plan)
        {
            ArgumentNullException.ThrowIfNull(plan);
            var rastgele = new Random(plan.Tohum);

            var baslangic = 2.3 + (TurkceMi(plan.Dil) ? 0.5 : 0) + rastgele.NextDouble() * 0.2;
            var taban = 0.45 + 0.4 / Math.Sqrt(Math.Max(0.1, plan.ParametreMilyar));
            if (plan.OrnekSayisi < 200) taban *= 0.85;   // az veri: model ezberler, eğitim kaybı daha çok düşer
            if (plan.QLora) taban *= 1.03;               // 4-bit: biraz kalite kaybı
            var k = 1.3 * Math.Sqrt(plan.OgrenmeOrani / 2e-4);

            var noktaSayisi = Math.Max(EnAzNokta, plan.EpochSayisi * EpochBasinaNokta);
            var adimlar = new List<SimulasyonAdimi>(noktaSayisi);
            for (var i = 1; i <= noktaSayisi; i++)
            {
                var oran = i / (double)noktaSayisi;
                var x = plan.EpochSayisi * oran;
                var gurultu = Normal(rastgele) * 0.012 * (1 + Math.Exp(-x));   // ~%1-2: eğri titrek ama düşüş belirgin
                var kayip = (taban + (baslangic - taban) * Math.Exp(-k * x)) * (1 + gurultu);
                adimlar.Add(new SimulasyonAdimi(
                    Sira: i, NoktaSayisi: noktaSayisi,
                    Epoch: Math.Round(x, 3),
                    Adim: (int)Math.Round(plan.ToplamAdim * oran), ToplamAdim: plan.ToplamAdim,
                    Kayip: Math.Round(Math.Max(0.01, kayip), 4),
                    Yuzde: Math.Round(100 * oran, 2)));
            }
            return adimlar;
        }

        /// <summary>
        /// Noktalar arası bekleme: simülasyon toplam ~15–40 sn sürer (epoch sayısıyla artar). Demoda izlenebilir olsun diye
        /// gerçek süre değil; ekranda "simülasyon" olduğu yazar.
        /// </summary>
        public static TimeSpan NoktaBeklemesi(EgitimPlani plan)
        {
            var noktaSayisi = Math.Max(EnAzNokta, plan.EpochSayisi * EpochBasinaNokta);
            return ToplamSure(plan) / noktaSayisi;
        }

        /// <summary>Simülasyonun toplam süresi (ekranda "yaklaşık N sn sürer" olarak gösterilir).</summary>
        public static TimeSpan ToplamSure(EgitimPlani plan) =>
            TimeSpan.FromSeconds(Math.Clamp(10 + 4 * plan.EpochSayisi, 15, 40));

        static bool TurkceMi(string? dil) => dil?.StartsWith("Türkçe", StringComparison.OrdinalIgnoreCase) == true;

        /// <summary>Standart normal dağılımlı sayı (Box–Muller dönüşümü).</summary>
        static double Normal(Random r)
        {
            var u1 = 1.0 - r.NextDouble();
            var u2 = r.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }
    }
}
