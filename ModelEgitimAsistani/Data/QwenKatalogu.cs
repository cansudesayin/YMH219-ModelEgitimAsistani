using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Data
{
    /// <summary>
    /// Veritabanı ilk oluşturulduğunda Modeller tablosuna yüklenen başlangıç Qwen kataloğu.
    /// Kaynak: Qwen model kartları (Hugging Face) ve Ollama kütüphanesi.
    /// Bağlam uzunluğu, modelin desteklediği en uzun bağlamdır (bazı modellerde YaRN ile).
    /// </summary>
    public static class QwenKatalogu
    {
        const string Apache = "Apache-2.0";

        public static IEnumerable<QwenModel> Olustur() =>
        [
            // ---- Qwen2.5 Instruct (genel amaçlı) ----
            new("Qwen2.5-0.5B-Instruct", "Qwen2.5", 0.5, 32_768, ModelUzmanligi.Genel,
                "Qwen/Qwen2.5-0.5B-Instruct", "qwen2.5:0.5b", Apache,
                "En küçük model. Hızlı deneme, basit sınıflandırma ve düşük donanım için uygun."),
            new("Qwen2.5-1.5B-Instruct", "Qwen2.5", 1.5, 32_768, ModelUzmanligi.Genel,
                "Qwen/Qwen2.5-1.5B-Instruct", "qwen2.5:1.5b", Apache,
                "Ücretsiz Colab T4 GPU'da rahatça LoRA ile eğitilebilir. Küçük/orta veri setleri için iyi denge."),
            new("Qwen2.5-3B-Instruct", "Qwen2.5", 3, 32_768, ModelUzmanligi.Genel,
                "Qwen/Qwen2.5-3B-Instruct", "qwen2.5:3b", "Qwen Research",
                "Daha iyi akıl yürütme. Lisansı yalnızca araştırma/ticari olmayan kullanıma izin verir."),
            new("Qwen2.5-7B-Instruct", "Qwen2.5", 7, 131_072, ModelUzmanligi.Genel,
                "Qwen/Qwen2.5-7B-Instruct", "qwen2.5:7b", Apache,
                "Güçlü genel model. Colab T4'te QLoRA (4-bit) ile eğitilebilir."),
            new("Qwen2.5-14B-Instruct", "Qwen2.5", 14, 131_072, ModelUzmanligi.Genel,
                "Qwen/Qwen2.5-14B-Instruct", "qwen2.5:14b", Apache,
                "Yüksek kalite; en az 16 GB+ GPU gerektirir (QLoRA ile)."),

            // ---- Qwen2.5-Coder (kod) ----
            new("Qwen2.5-Coder-1.5B-Instruct", "Qwen2.5-Coder", 1.5, 32_768, ModelUzmanligi.Kod,
                "Qwen/Qwen2.5-Coder-1.5B-Instruct", "qwen2.5-coder:1.5b", Apache,
                "Kod üretimi ve kod açıklama veri setleri için küçük model."),
            new("Qwen2.5-Coder-7B-Instruct", "Qwen2.5-Coder", 7, 131_072, ModelUzmanligi.Kod,
                "Qwen/Qwen2.5-Coder-7B-Instruct", "qwen2.5-coder:7b", Apache,
                "Kod görevlerinde güçlü; QLoRA önerilir."),

            // ---- Qwen2.5-Math (matematik) ----
            new("Qwen2.5-Math-1.5B-Instruct", "Qwen2.5-Math", 1.5, 4_096, ModelUzmanligi.Matematik,
                "Qwen/Qwen2.5-Math-1.5B-Instruct", null, Apache,
                "Matematik problemleri için özelleşmiş. Bağlamı kısadır (4K)."),

            // ---- Qwen3 (yeni nesil, düşünme modu destekli) ----
            new("Qwen3-0.6B", "Qwen3", 0.6, 32_768, ModelUzmanligi.Genel,
                "Qwen/Qwen3-0.6B", "qwen3:0.6b", Apache,
                "Qwen3 ailesinin en küçüğü; düşünme (thinking) modunu destekler."),
            new("Qwen3-1.7B", "Qwen3", 1.7, 32_768, ModelUzmanligi.Genel,
                "Qwen/Qwen3-1.7B", "qwen3:1.7b", Apache,
                "Küçük boyutta güçlü akıl yürütme."),
            new("Qwen3-4B", "Qwen3", 4, 131_072, ModelUzmanligi.Genel,
                "Qwen/Qwen3-4B", "qwen3:4b", Apache,
                "Orta boy; Colab T4'te LoRA veya QLoRA ile eğitilebilir."),
            new("Qwen3-8B", "Qwen3", 8, 131_072, ModelUzmanligi.Genel,
                "Qwen/Qwen3-8B", "qwen3:8b", Apache,
                "Güçlü genel model; QLoRA önerilir."),
        ];
    }
}
