namespace ModelEgitimAsistani.OneriMotoru.Ollama
{
    /// <summary>
    /// Ollama bağlantı ayarları. Değerler koda gömülmez: appsettings.json dosyasının "Ollama" bölümünden okunur
    /// (Program.cs → <c>services.Configure&lt;OllamaAyarlari&gt;</c>). Dosyada olmayan ayar için buradaki varsayılan kullanılır.
    /// </summary>
    public sealed class OllamaAyarlari
    {
        /// <summary>Ollama sunucusunun adresi. WSL2'de çalışan Ollama'ya Windows'tan localhost ile ulaşılır.</summary>
        public string Adres { get; set; } = "http://localhost:11434";

        /// <summary>Öneri için kullanılan yerel model.</summary>
        public string Model { get; set; } = "qwen2.5:3b";

        /// <summary>Bir öneri yanıtı için beklenecek en uzun süre; aşılırsa kural tabanlı yönteme geçilir.</summary>
        public int ZamanAsimiSaniye { get; set; } = 120;

        /// <summary>"Ollama çalışıyor mu?" kontrolünün süresi. Kapalıysa kullanıcı uzun süre beklemesin.</summary>
        public int BaglantiZamanAsimiSaniye { get; set; } = 3;

        /// <summary>
        /// Model son kullanımdan sonra bellekte ne kadar kalsın (Ollama'nın keep_alive değeri, ör. "60m").
        /// Model bellekte kaldıkça her öneride ~40 sn'lik yükleme beklenmez.
        /// </summary>
        public string KeepAlive { get; set; } = "60m";
    }
}
