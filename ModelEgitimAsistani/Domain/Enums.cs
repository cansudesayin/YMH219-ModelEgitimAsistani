using System.ComponentModel.DataAnnotations;

namespace ModelEgitimAsistani.Domain
{
    // [Display(Name = ...)] öznitelikleri, DevExpress tablolarında ve açılır listelerinde
    // enum değerlerinin Türkçe ve okunaklı görünmesini sağlar.

    public enum KullaniciRolu
    {
        [Display(Name = "Yönetici")] Yonetici,
        [Display(Name = "Kullanıcı")] Kullanici,
    }

    public enum VeriFormati
    {
        [Display(Name = "CSV")] Csv,
        [Display(Name = "JSON / JSONL")] Json,
        [Display(Name = "Düz Metin")] Metin,
    }

    /// <summary>Veri setinden tahmin edilen ince ayar görevi.</summary>
    public enum GorevTuru
    {
        [Display(Name = "Belirsiz")] Belirsiz,
        [Display(Name = "Soru-Cevap")] SoruCevap,
        [Display(Name = "Sohbet / Talimat")] Sohbet,
        [Display(Name = "Sınıflandırma")] Siniflandirma,
        [Display(Name = "Özetleme")] Ozetleme,
        [Display(Name = "Kod Üretimi")] KodUretimi,
        [Display(Name = "Metin Üretimi")] MetinUretimi,
    }

    public enum ModelUzmanligi
    {
        [Display(Name = "Genel")] Genel,
        [Display(Name = "Kod")] Kod,
        [Display(Name = "Matematik")] Matematik,
    }

    public enum OneriStratejisi
    {
        [Display(Name = "Kural Tabanlı")] KuralTabanli,
        [Display(Name = "Yapay Zekâ (Ollama)")] YapayZeka,
    }

    public enum EgitimDurumu
    {
        [Display(Name = "Bekliyor")] Bekliyor,
        [Display(Name = "Çalışıyor")] Calisiyor,
        [Display(Name = "Bitti")] Bitti,
    }

    public enum EgitimModu
    {
        [Display(Name = "Simülasyon")] Simulasyon,
        [Display(Name = "Colab'a Aktarım")] Colab,
    }
}
