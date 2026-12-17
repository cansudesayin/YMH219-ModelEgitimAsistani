namespace ModelEgitimAsistani.OneriMotoru.Ollama
{
    /// <summary>Ollama ile konuşurken oluşabilecek hata türleri.</summary>
    public enum OllamaHataTuru
    {
        /// <summary>Sunucuya bağlanılamadı (ör. WSL'de <c>ollama serve</c> çalışmıyor).</summary>
        Erisilemedi,
        /// <summary>Sunucu çalışıyor ama ayarlardaki model indirilmemiş.</summary>
        ModelYok,
        /// <summary>Yanıt zaman aşımı süresinde gelmedi.</summary>
        ZamanAsimi,
        /// <summary>Yanıt geldi ama okunamadı / beklenen biçimde değil.</summary>
        GecersizYanit,
    }

    /// <summary>
    /// Ollama'dan öneri alınamadığında fırlatılır. Mesaj kullanıcıya gösterilecek Türkçe açıklamadır.
    /// Öneri servisi bu istisnayı yakalayıp kural tabanlı yönteme geçer (otomatik geri dönüş).
    /// </summary>
    public class OllamaException(string mesaj, OllamaHataTuru tur, Exception? ic = null) : Exception(mesaj, ic)
    {
        public OllamaHataTuru Tur { get; } = tur;
    }
}
