using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Qwen model kataloğu iş kuralları. Ekran "silinebilir mi?" sorusunu buraya sorar;
    /// kural tek yerde durur (ekran → servis → repository).
    /// </summary>
    public class ModelKatalogServisi(IRepository<QwenModel> modeller, IRepository<Oneri> oneriler)
    {
        public Task<QwenModel> EkleAsync(string ad, string aile, double parametreMilyar, int baglamUzunlugu,
            ModelUzmanligi uzmanlik, string huggingFaceId, string? ollamaEtiketi, string lisans, string? aciklama) =>
            modeller.EkleAsync(new QwenModel(ad, aile, parametreMilyar, baglamUzunlugu, uzmanlik,
                                             huggingFaceId, ollamaEtiketi, lisans, aciklama));

        public Task GuncelleAsync(int id, string ad, string aile, double parametreMilyar, int baglamUzunlugu,
            ModelUzmanligi uzmanlik, string huggingFaceId, string? ollamaEtiketi, string lisans, string? aciklama, bool aktifMi) =>
            modeller.GuncelleAsync(id, m => m.Guncelle(ad, aile, parametreMilyar, baglamUzunlugu, uzmanlik,
                                                       huggingFaceId, ollamaEtiketi, lisans, aciklama, aktifMi));

        /// <summary>Model silinemiyorsa nedenini (Türkçe) döndürür; silinebiliyorsa null.</summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            var oneriSayisi = await oneriler.SayAsync(o => o.QwenModelId == id);
            return oneriSayisi > 0
                ? $"Bu model için yapılmış {oneriSayisi} öneri olduğu için katalogdan silinemez.\nBunun yerine modeli pasif yapabilirsiniz."
                : null;
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);
            await modeller.SilAsync(id);
        }
    }
}
