namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// Hedef GPU'da eğitimin KABA süre tahmini (öneri kartında gösterilir; yalnızca bilgi içindir, hiçbir karara girmez).
    ///
    /// Hesap (dil modeli eğitiminde yaygın kullanılan yaklaşık kural):
    ///   toplam token   = örnek sayısı × örnek başına token × epoch
    ///   örnek başına   = min(ortalama token + sohbet şablonu payı, maksimum dizi uzunluğu)
    ///   işlem (FLOP)   ≈ 6 × parametre sayısı × toplam token      (ileri + geri geçiş, gradyan checkpointing dahil)
    ///   süre (sn)      ≈ işlem / GPU'nun EĞİTİMDE ULAŞILAN hızı      (QLoRA'da 4-bit açma yüzünden ~%40 daha yavaş)
    /// GPU hızları kâğıt üstündeki tepe değerin yaklaşık üçte biridir (gerçek eğitimde ulaşılan düzey).
    /// Model indirme/yükleme ve değerlendirme süresi dahil DEĞİLDİR.
    ///
    /// Saf (pure) ve değiştirilemez: aynı girdi her zaman aynı sonucu verir; veritabanı ve arayüz bilmez (birim testi kolay).
    /// </summary>
    public sealed record EgitimSuresiTahmini(double Saniye, long ToplamToken, int OrnekBasinaToken, double GpuTflops)
    {
        /// <summary>Sohbet şablonunun (rol etiketleri, özel token'lar) örnek başına eklediği yaklaşık token.</summary>
        const int SablonPayi = 20;

        /// <summary>QLoRA'da ağırlıklar her adımda 4-bit'ten açıldığı için eğitim yaklaşık bu kadar yavaşlar.</summary>
        const double QLoraYavaslamasi = 1.4;

        /// <summary>
        /// GPU belleğine (GB) göre eğitimde ulaşılan yaklaşık hız (TFLOPS, fp16/bf16). Değerler <see cref="GpuProfili.Tumu"/>'ndeki
        /// profillere karşılık gelir: 8 GB giriş seviyesi, 12 GB RTX 3060, 15 GB Colab T4, 24 GB RTX 4090 / L4, 40 GB A100.
        /// Listede olmayan bellek için en yakın küçük profil alınır (temkinli tahmin).
        /// </summary>
        static readonly (int VramGb, double Tflops)[] GpuHizlari =
        [
            (8, 8), (12, 12), (15, 12), (24, 45), (40, 100),
        ];

        public static double GpuHizi(int vramGb) =>
            GpuHizlari.LastOrDefault(g => g.VramGb <= vramGb, GpuHizlari[0]).Tflops;

        /// <summary>Tahmini hesaplar; veri seti analiz edilmemişse (örnek/token bilinmiyorsa) null döner.</summary>
        public static EgitimSuresiTahmini? Hesapla(int? ornekSayisi, int? ortalamaToken, int maksimumDiziUzunlugu, int epoch,
                                                   double parametreMilyar, bool qlora, int vramGb)
        {
            if (ornekSayisi is not > 0 || ortalamaToken is not > 0 || epoch <= 0 || parametreMilyar <= 0) return null;

            var ornekBasina = Math.Min(ortalamaToken.Value + SablonPayi, maksimumDiziUzunlugu);
            var toplamToken = (long)ornekSayisi.Value * ornekBasina * epoch;
            var islem = 6.0 * parametreMilyar * 1e9 * toplamToken;
            var tflops = GpuHizi(vramGb);
            var saniye = islem / (tflops * 1e12) * (qlora ? QLoraYavaslamasi : 1.0);
            return new EgitimSuresiTahmini(saniye, toplamToken, ornekBasina, tflops);
        }

        /// <summary>Kullanıcıya gösterilen kısa süre: "1 dakikadan kısa", "~12 dk", "~2 sa 15 dk".</summary>
        public string SureMetni
        {
            get
            {
                if (Saniye < 60) return "1 dakikadan kısa";
                var dakika = (int)Math.Round(Saniye / 60);
                if (dakika < 60) return $"~{dakika} dk";
                return dakika % 60 == 0 ? $"~{dakika / 60} sa" : $"~{dakika / 60} sa {dakika % 60} dk";
            }
        }
    }
}
