using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Bir veri seti için üretilmiş model + LoRA ayarları önerisi (Oneriler tablosu).
    /// İlişkiler: VeriSeti (N-1), QwenModel (N-1), EgitimIsleri (1-N).
    ///
    /// Öneriyi kimin ürettiği (<see cref="Strateji"/>) kayıtta saklanır; böylece kullanıcı her zaman
    /// önerinin yapay zekâdan mı yoksa kural tabanlı yöntemden mi geldiğini görür.
    /// </summary>
    public class Oneri : Varlik
    {
        /// <summary>Hedef GPU belleği için kabul edilen aralık (GB).</summary>
        public const int EnAzVramGb = 4, EnFazlaVramGb = 80;

        private Oneri() { }

        public Oneri(int veriSetiId, int qwenModelId, OneriStratejisi strateji, LoraAyarlari ayarlar,
                     string gerekce, int hedefVramGb, string? stratejiNotu = null,
                     string? yapayZekaModeli = null, TimeSpan? yanitSuresi = null)
        {
            VeriSetiId = Dogrula.Secilmis(veriSetiId, "veri seti");
            QwenModelId = Dogrula.Secilmis(qwenModelId, "model");
            Strateji = strateji;
            Ayarlar = ayarlar ?? throw new DogrulamaException("LoRA ayarları boş olamaz.", "LoRA ayarları");
            Gerekce = Dogrula.ZorunluMetin(gerekce, "Gerekçe", enFazla: 4000);
            HedefVramGb = Dogrula.Aralik(hedefVramGb, EnAzVramGb, EnFazlaVramGb, "Hedef GPU belleği (GB)");
            StratejiNotu = Dogrula.SecimliMetin(stratejiNotu, "Strateji notu", 500);
            // Yapay zekâ bilgisi yalnızca yapay zekâ önerisinde anlamlıdır.
            if (strateji == OneriStratejisi.YapayZeka)
            {
                YapayZekaModeli = Dogrula.SecimliMetin(yapayZekaModeli, "Yapay zekâ modeli", 100);
                YanitSuresiMs = yanitSuresi is { } s ? (int)Math.Round(s.TotalMilliseconds) : null;
            }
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

        /// <summary>Öneriyi üreten yerel yapay zekâ modeli (ör. "qwen2.5:3b"); kural tabanlı öneride null.</summary>
        public string? YapayZekaModeli { get; private set; }

        /// <summary>Yapay zekânın yanıt süresi (milisaniye); kural tabanlı öneride null.</summary>
        public int? YanitSuresiMs { get; private set; }

        /// <summary>Listede ve kartta gösterilen strateji etiketi, ör. "Yapay Zekâ (Ollama · qwen2.5:3b)".</summary>
        [NotMapped]
        public string StratejiEtiketi => Strateji == OneriStratejisi.YapayZeka
            ? $"Yapay Zekâ (Ollama{(YapayZekaModeli is null ? "" : " · " + YapayZekaModeli)})"
            : "Kural Tabanlı";

        /// <summary>Öneri yapılırken hedeflenen GPU belleği (GB), ör. Colab T4 için 15.</summary>
        public int HedefVramGb { get; private set; }

        /// <summary>KOMPOZİSYON: LoRA ayarları önerinin bir parçasıdır, ayrı tablosu yoktur.</summary>
        public LoraAyarlari Ayarlar { get; private set; } = null!;

        /// <summary>Önerinin gerekçesi (kullanıcıya gösterilen açıklama).</summary>
        public string Gerekce { get; private set; } = string.Empty;

        /// <summary>LoRA ayarları kullanıcı tarafından elle değiştirildiyse son değişiklik zamanı; değilse null.</summary>
        public DateTime? AyarlarDuzenlenmeTarihi { get; private set; }

        public ICollection<TrainingJob> EgitimIsleri { get; private set; } = new List<TrainingJob>();

        /// <summary>Listede gösterilen eğitim yöntemi (hesaplanan; sütunu yoktur).</summary>
        [NotMapped]
        public string Yontem => Ayarlar?.QLoraKullan == true ? "QLoRA (4-bit)" : "LoRA";

        /// <summary>
        /// Kullanıcı önerilen LoRA ayarlarını değiştirir. <see cref="LoraAyarlari"/> değiştirilemez bir değer nesnesi
        /// olduğundan eskisi düzeltilmez, YENİSİ ile değiştirilir; doğrulama yeni nesnenin yapıcısında yapılmıştır.
        /// </summary>
        public void AyarlariGuncelle(LoraAyarlari yeniAyarlar)
        {
            Ayarlar = yeniAyarlar ?? throw new DogrulamaException("LoRA ayarları boş olamaz.", "LoRA ayarları");
            AyarlarDuzenlenmeTarihi = DateTime.Now;
        }

        public override string ToString() => $"#{Id} {QwenModel?.Ad ?? "?"} – {VeriSeti?.Ad ?? "?"}";
    }
}
