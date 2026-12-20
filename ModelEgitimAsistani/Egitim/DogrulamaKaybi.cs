namespace ModelEgitimAsistani.Egitim
{
    /// <summary>
    /// SİMÜLE EDİLMİŞ doğrulama kaybı (validation loss): modelin eğitimde GÖRMEDİĞİ verideki kaybı taklit eder.
    /// Yalnızca grafikte ikinci çizgi olarak gösterilir; veritabanına yazılmaz, eğitim kaybını (simülatörün eğrisini) değiştirmez.
    ///
    /// Neden önemli? Eğitim kaybı hep düşer; ama az veride model bir süre sonra örnekleri EZBERLER (overfitting):
    /// gördüğü veride daha iyi, görmediği veride daha kötü olur. Bu, doğrulama kaybının bir noktadan sonra YÜKSELMESİYLE görülür.
    ///
    /// Hesap (her nokta için, eğitim kaybından türetilir):
    ///   doğrulama = eğitim kaybı + genelleme farkı + ezberleme          (+ küçük gürültü)
    ///   genelleme farkı = 0,06 + 0,5 / √örnek                           (az veride görülmemiş veri daha zor)
    ///   ezber eğilimi e = (300 / örnek) · √(rank / 8) · √(öğrenme oranı / 2e-4)   (0 ile 4 arası)
    ///   ezberleme başlangıcı x₀ = 1 + 2 / (1 + e)  epoch                 (eğilim büyükse daha erken)
    ///   ezberleme = 0,05 · e · (epoch − x₀)^1,3   (x₀'dan sonra; önce 0)
    /// Az veride (ör. 45 örnek) doğrulama kaybı 1,5. epoch civarında en düşüğe iner, sonra belirgin biçimde yükselir;
    /// binlerce örnekte ezberleme terimi yok denecek kadar küçüktür ve iki eğri birlikte iner.
    ///
    /// Saf (pure) ve deterministik: gürültü işin tohumu ve epoch'tan üretilir; aynı iş her açılışta aynı eğriyi verir.
    /// </summary>
    public static class DogrulamaKaybi
    {
        /// <summary>Verilen eğitim noktasındaki simüle doğrulama kaybı.</summary>
        public static double Hesapla(EgitimPlani plan, double epoch, double egitimKaybi)
        {
            ArgumentNullException.ThrowIfNull(plan);
            var ornek = Math.Max(1, plan.OrnekSayisi);
            var fark = 0.06 + 0.5 / Math.Sqrt(ornek);
            var egilim = EzberEgilimi(plan);
            var x0 = EzberlemeBaslangici(plan);
            var ezber = epoch > x0 ? 0.05 * egilim * Math.Pow(epoch - x0, 1.3) : 0;

            // Gürültü: işe ve epoch'a bağlı sabit tohum (HashCode kullanılmaz: her çalıştırmada değişir).
            var tohum = unchecked(plan.Tohum * 100_003 + (int)Math.Round(epoch * 1000));
            var gurultu = Normal(new Random(tohum)) * 0.01;
            return Math.Round(Math.Max(0.01, (egitimKaybi + fark + ezber) * (1 + gurultu)), 4);
        }

        /// <summary>Ezberleme eğilimi (0 = yok, 4 = çok güçlü): az veri, büyük rank ve yüksek öğrenme oranı artırır.</summary>
        public static double EzberEgilimi(EgitimPlani plan) =>
            Math.Clamp(300.0 / Math.Max(1, plan.OrnekSayisi) * Math.Sqrt(plan.Rank / 8.0) * Math.Sqrt(plan.OgrenmeOrani / 2e-4), 0, 4);

        /// <summary>Ezberlemenin (doğrulama kaybının yükselmesinin) başladığı yaklaşık epoch.</summary>
        public static double EzberlemeBaslangici(EgitimPlani plan) => 1 + 2 / (1 + EzberEgilimi(plan));

        /// <summary>Standart normal dağılımlı sayı (Box–Muller dönüşümü).</summary>
        static double Normal(Random r)
        {
            var u1 = 1.0 - r.NextDouble();
            var u2 = r.NextDouble();
            return Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
        }
    }
}
