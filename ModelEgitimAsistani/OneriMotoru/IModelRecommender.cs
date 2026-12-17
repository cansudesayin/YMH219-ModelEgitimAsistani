using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// Model + LoRA ayarı öneren stratejilerin ortak ARAYÜZÜ (STRATEGY deseni).
    ///
    /// Aynı soruya ("bu veri seti için hangi model ve ayarlar?") iki farklı yoldan cevap verilir:
    ///  - <see cref="RuleBasedRecommender"/>: açıkça yazılmış kurallarla (her zaman çalışır),
    ///  - <see cref="LlmRecommender"/>: Ollama'daki yerel Qwen modeline sorarak (yapay zekâ).
    ///
    /// Öneriyi kullanan kod (OneriServisi) yalnızca bu arayüzü bilir: strateji değişse de servis ve ekran değişmez.
    /// Bu, POLİMORFİZM'in tipik kullanımıdır: <c>IModelRecommender strateji = ...; strateji.OnerAsync(girdi)</c>
    /// çağrısında hangi sınıfın kodunun çalışacağı çalışma zamanında belli olur.
    /// </summary>
    public interface IModelRecommender
    {
        /// <summary>Bu stratejinin veritabanına yazılan türü (listede rozet olarak görünür).</summary>
        OneriStratejisi Strateji { get; }

        /// <summary>Kullanıcıya gösterilen kısa ad, ör. "Kural tabanlı".</summary>
        string Ad { get; }

        /// <summary>
        /// Girdiye göre bir öneri taslağı üretir. Uzun sürebilecek stratejiler (yapay zekâ) ilerlemeyi
        /// <paramref name="ilerleme"/> ile bildirir ve <paramref name="iptal"/> ile durdurulabilir.
        /// Öneri yapılamıyorsa Türkçe mesajlı bir istisna fırlatır.
        /// </summary>
        Task<OneriTaslagi> OnerAsync(OneriGirdisi girdi, IProgress<OneriIlerlemesi>? ilerleme = null,
                                     CancellationToken iptal = default);
    }
}
