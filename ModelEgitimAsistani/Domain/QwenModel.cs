using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Qwen model kataloğundaki bir model (Modeller tablosu).
    ///
    /// KAPSÜLLEME örneği:
    ///  - Tüm özellikler "private set": dışarıdan doğrudan değiştirilemez.
    ///  - Değerler yalnızca yapıcı ve <see cref="Guncelle"/> metodundan geçer; ikisi de doğrulama yapar.
    ///  - VRAM tahmini gibi hesaplamalar sınıfın içinde saklıdır; dışarıya yalnızca sonuç verilir.
    /// </summary>
    public class QwenModel : Varlik
    {
        private QwenModel() { }

        public QwenModel(string ad, string aile, double parametreMilyar, int baglamUzunlugu,
                         ModelUzmanligi uzmanlik, string huggingFaceId, string? ollamaEtiketi,
                         string lisans, string? aciklama)
        {
            Guncelle(ad, aile, parametreMilyar, baglamUzunlugu, uzmanlik, huggingFaceId, ollamaEtiketi, lisans, aciklama, aktifMi: true);
        }

        /// <summary>Görünen ad, ör. "Qwen2.5-1.5B-Instruct".</summary>
        public string Ad { get; private set; } = string.Empty;

        /// <summary>Model ailesi, ör. "Qwen2.5", "Qwen2.5-Coder", "Qwen3".</summary>
        public string Aile { get; private set; } = string.Empty;

        /// <summary>Parametre sayısı (milyar). Ör. 1.5 = 1,5 milyar parametre.</summary>
        public double ParametreMilyar { get; private set; }

        /// <summary>Desteklenen en uzun bağlam (token).</summary>
        public int BaglamUzunlugu { get; private set; }

        public ModelUzmanligi Uzmanlik { get; private set; }

        /// <summary>Hugging Face depo kimliği; Colab yapılandırmasında kullanılır.</summary>
        public string HuggingFaceId { get; private set; } = string.Empty;

        /// <summary>Ollama etiketi (ör. "qwen2.5:0.5b"). Ollama'da yoksa null.</summary>
        public string? OllamaEtiketi { get; private set; }

        public string Lisans { get; private set; } = string.Empty;
        public string? Aciklama { get; private set; }

        /// <summary>Pasif modeller öneri motorunda dikkate alınmaz.</summary>
        public bool AktifMi { get; private set; } = true;

        public ICollection<Oneri> Oneriler { get; private set; } = new List<Oneri>();

        // ---------- Hesaplanan özellikler (veritabanında sütunu yoktur) ----------

        /// <summary>
        /// LoRA (16-bit taban ağırlık) için yaklaşık GPU belleği (GB).
        /// Kaba kural: parametre başına 2 bayt ağırlık + %20 ek yük (aktivasyon, LoRA ağırlıkları) + 1 GB sabit.
        /// </summary>
        [NotMapped]
        public double TahminiLoraVramGb => Math.Round(ParametreMilyar * 2 * 1.2 + 1, 1);

        /// <summary>QLoRA (4-bit taban ağırlık) için yaklaşık GPU belleği (GB).</summary>
        [NotMapped]
        public double TahminiQLoraVramGb => Math.Round(ParametreMilyar * 0.7 + 1.5, 1);

        [NotMapped]
        public string BoyutSinifi => ParametreMilyar switch
        {
            < 1 => "Çok Küçük",
            < 3 => "Küçük",
            < 7 => "Orta",
            _ => "Büyük",
        };

        /// <summary>Dar alanlar (grafik ekseni, rapor sütunu) için kısa ad: "Qwen2.5-1.5B-Instruct" → "Qwen2.5-1.5B".</summary>
        [NotMapped]
        public string KisaAd => KisaAdi(Ad);

        /// <summary>Yalnızca adı bilinen yerler için (ör. ana sayfa grafiği).</summary>
        public static string KisaAdi(string ad) =>
            ad.EndsWith("-Instruct", StringComparison.Ordinal) ? ad[..^"-Instruct".Length] : ad;

        /// <summary>Model Ollama üzerinden yerelde çalıştırılabilir mi?</summary>
        [NotMapped]
        public bool OllamadaVarMi => !string.IsNullOrEmpty(OllamaEtiketi);

        public void Guncelle(string ad, string aile, double parametreMilyar, int baglamUzunlugu,
                             ModelUzmanligi uzmanlik, string huggingFaceId, string? ollamaEtiketi,
                             string lisans, string? aciklama, bool aktifMi)
        {
            Ad = Dogrula.ZorunluMetin(ad, "Model adı", enAz: 3, enFazla: 100);
            Aile = Dogrula.ZorunluMetin(aile, "Model ailesi", enFazla: 50);
            ParametreMilyar = Dogrula.Aralik(parametreMilyar, 0.1, 1000.0, "Parametre sayısı (milyar)");
            BaglamUzunlugu = Dogrula.Aralik(baglamUzunlugu, 512, 1_048_576, "Bağlam uzunluğu");
            Uzmanlik = uzmanlik;
            HuggingFaceId = Dogrula.ZorunluMetin(huggingFaceId, "Hugging Face kimliği", enFazla: 150);
            if (!HuggingFaceId.Contains('/'))
                throw new DogrulamaException("Hugging Face kimliği \"kurum/model\" biçiminde olmalıdır (ör. Qwen/Qwen2.5-0.5B-Instruct).", "Hugging Face kimliği");
            OllamaEtiketi = Dogrula.SecimliMetin(ollamaEtiketi, "Ollama etiketi", 100);
            Lisans = Dogrula.ZorunluMetin(lisans, "Lisans", enFazla: 50);
            Aciklama = Dogrula.SecimliMetin(aciklama, "Açıklama", 500);
            AktifMi = aktifMi;
        }

        public override string ToString() => Ad;
    }
}
