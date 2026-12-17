namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// Eğitimin yapılacağı GPU'nun kullanılabilir belleği. Öneri bu sınıra göre yapılır:
    /// belleğe sığmayan model elenir, sığmıyorsa QLoRA (4-bit) önerilir.
    /// record: değiştirilemez küçük değer nesnesi.
    /// </summary>
    public sealed record GpuProfili(string Ad, int VramGb)
    {
        /// <summary>Ücretsiz Google Colab'ın T4 GPU'su (16 GB'ın ~15 GB'ı kullanılabilir). Projenin varsayılan hedefi.</summary>
        public static GpuProfili ColabT4 { get; } = new("Google Colab T4 (15 GB)", 15);

        /// <summary>Formdaki "Hedef GPU" listesi.</summary>
        public static IReadOnlyList<GpuProfili> Tumu { get; } =
        [
            new("Giriş seviyesi GPU (8 GB)", 8),
            new("Orta seviye GPU, ör. RTX 3060 (12 GB)", 12),
            ColabT4,
            new("Üst seviye GPU, ör. RTX 4090 / L4 (24 GB)", 24),
            new("Colab Pro A100 (40 GB)", 40),
        ];

        /// <summary>Kayıtlı GB değerinden profili bulur (listede yoksa "N GB GPU" adıyla yeni profil döner).</summary>
        public static GpuProfili Bul(int vramGb) =>
            Tumu.FirstOrDefault(p => p.VramGb == vramGb) ?? new GpuProfili($"{vramGb} GB GPU", vramGb);

        public override string ToString() => Ad;
    }
}
