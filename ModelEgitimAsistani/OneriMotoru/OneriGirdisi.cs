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
    public sealed record OneriTaslagi(QwenModel Model, LoraAyarlari Ayarlar, string Gerekce, string? Not = null);
}
