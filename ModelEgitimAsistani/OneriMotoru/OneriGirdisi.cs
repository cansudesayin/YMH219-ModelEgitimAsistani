using System.ComponentModel.DataAnnotations;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// Bir öneri stratejisine verilen girdi: analiz edilmiş veri seti, seçilebilecek modeller ve hedef GPU.
    /// Stratejiler veritabanını bilmez; ihtiyaç duydukları her şey bu nesneyle gelir (bağımlılık azaltma).
    /// </summary>
    public sealed record OneriGirdisi(VeriSeti VeriSeti, IReadOnlyList<QwenModel> Modeller, GpuProfili Gpu);

    /// <summary>
    /// Bir stratejinin ürettiği öneri (henüz veritabanına kaydedilmemiş taslak).
    /// Servis bunu <see cref="Oneri"/> varlığına çevirip kaydeder.
    /// </summary>
    /// <param name="Model">Önerilen Qwen modeli (girdideki modellerden biri).</param>
    /// <param name="Ayarlar">Önerilen LoRA ayarları.</param>
    /// <param name="Gerekce">Kullanıcıya gösterilecek Türkçe gerekçe.</param>
    /// <param name="Not">Strateji hakkında ek not (ör. hangi değerlerin düzeltildiği). Yoksa null.</param>
    /// <param name="YapayZekaModeli">Yapay zekâ kullanıldıysa yanıtı veren model (ör. "qwen2.5:3b").</param>
    /// <param name="YanitSuresi">Yapay zekâ kullanıldıysa yanıtın ne kadar sürdüğü.</param>
    public sealed record OneriTaslagi(QwenModel Model, LoraAyarlari Ayarlar, string Gerekce, string? Not = null,
                                      string? YapayZekaModeli = null, TimeSpan? YanitSuresi = null);

    /// <summary>Uzun süren öneri sırasında ekrana bildirilen ilerleme: aşama metni ve (varsa) üretilen token sayısı.</summary>
    public sealed record OneriIlerlemesi(string Asama, int UretilenToken = 0);

    /// <summary>Kullanıcının öneri formunda seçtiği yöntem.</summary>
    public enum OneriTercihi
    {
        /// <summary>Önce yapay zekâ (Ollama) denenir; olmazsa kural tabanlıya geçilir.</summary>
        [Display(Name = "Yapay zekâ (Ollama)")] YapayZeka,
        /// <summary>Doğrudan kural tabanlı (anında sonuç).</summary>
        [Display(Name = "Kural tabanlı")] KuralTabanli,
    }
}
