namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Bir veri seti için üretilmiş model + LoRA ayarları önerisi (Oneriler tablosu).
    /// İlişkiler: VeriSeti (N-1), QwenModel (N-1), EgitimIsleri (1-N).
    /// </summary>
    public class Oneri : Varlik
    {
        private Oneri() { }

        public Oneri(int veriSetiId, int qwenModelId, OneriStratejisi strateji, LoraAyarlari ayarlar,
                     string gerekce, string? stratejiNotu = null)
        {
            VeriSetiId = Dogrula.Secilmis(veriSetiId, "veri seti");
            QwenModelId = Dogrula.Secilmis(qwenModelId, "model");
            Strateji = strateji;
            Ayarlar = ayarlar ?? throw new DogrulamaException("LoRA ayarları boş olamaz.", "LoRA ayarları");
            Gerekce = Dogrula.ZorunluMetin(gerekce, "Gerekçe", enFazla: 4000);
            StratejiNotu = Dogrula.SecimliMetin(stratejiNotu, "Strateji notu", 500);
        }

        public int VeriSetiId { get; private set; }
        public VeriSeti? VeriSeti { get; private set; }

        public int QwenModelId { get; private set; }
        public QwenModel? QwenModel { get; private set; }

        /// <summary>Öneriyi hangi stratejinin ürettiği (kural tabanlı / yapay zekâ).</summary>
        public OneriStratejisi Strateji { get; private set; }

        /// <summary>
        /// Strateji hakkında kullanıcıya gösterilecek not.
        /// Ör. "Ollama'ya ulaşılamadı; kural tabanlı öneriye geçildi."
        /// </summary>
        public string? StratejiNotu { get; private set; }

        /// <summary>KOMPOZİSYON: LoRA ayarları önerinin bir parçasıdır, ayrı tablosu yoktur.</summary>
        public LoraAyarlari Ayarlar { get; private set; } = null!;

        /// <summary>Önerinin gerekçesi (kullanıcıya gösterilen açıklama).</summary>
        public string Gerekce { get; private set; } = string.Empty;

        public ICollection<TrainingJob> EgitimIsleri { get; private set; } = new List<TrainingJob>();

        public override string ToString() => $"#{Id} {QwenModel?.Ad ?? "?"} – {VeriSeti?.Ad ?? "?"}";
    }
}
