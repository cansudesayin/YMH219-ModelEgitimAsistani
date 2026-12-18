using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Öneri iş kuralları ve yetki:
    ///  - Yönetici tüm önerileri, diğer kullanıcılar yalnızca KENDİ projelerindeki veri setlerine ait önerileri görür/yönetir.
    ///  - Öneri yalnızca analiz edilmiş veri seti için yapılabilir.
    ///  - Öneriyi bir <see cref="IModelRecommender"/> stratejisi üretir (yapay zekâ ya da kural tabanlı);
    ///    yapay zekâ başarısız olursa kural tabanlıya geçilir. Servis üretilen taslağı kaydeder.
    /// </summary>
    public class OneriServisi(IRepository<Oneri> oneriler, IRepository<VeriSeti> veriSetleri, IRepository<QwenModel> modeller,
                              OturumBilgisi oturum, RuleBasedRecommender kuralTabanli, LlmRecommender yapayZeka)
    {
        /// <summary>Yapay zekâ yanıtı için beklenecek en uzun süre (saniye).</summary>
        public int YapayZekaZamanAsimiSaniye => yapayZeka.ZamanAsimiSaniye;

        Kullanici Aktif => oturum.AktifKullanici
            ?? throw new IsKuraliException("Oturum açık olmadığı için bu işlem yapılamaz.");

        public Task<List<Oneri>> ListeleAsync()
        {
            if (oturum.YoneticiMi) return oneriler.ListeleAsync();
            var benimId = Aktif.Id;
            return oneriler.ListeleAsync(o => o.VeriSeti!.Proje!.KullaniciId == benimId);
        }

        /// <summary>Yeni öneri formundaki "Veri seti" listesi: kullanıcının görebildiği, ANALİZ EDİLMİŞ veri setleri.</summary>
        public Task<List<VeriSeti>> AnalizEdilmisVeriSetleriniGetirAsync()
        {
            if (oturum.YoneticiMi) return veriSetleri.ListeleAsync(v => v.AnalizTarihi != null);
            var benimId = Aktif.Id;
            return veriSetleri.ListeleAsync(v => v.AnalizTarihi != null && v.Proje!.KullaniciId == benimId);
        }

        /// <summary>
        /// Veri seti için öneri üretir ve kaydeder. Kaydedilen öneri (ilişkileriyle birlikte) döner.
        ///
        /// <paramref name="tercih"/> yapay zekâ ise önce <see cref="LlmRecommender"/> denenir. Ollama'ya ulaşılamaz, model
        /// yok, zaman aşımı olur ya da yanıt okunamazsa (<see cref="OllamaException"/>) OTOMATİK olarak kural tabanlı
        /// yönteme geçilir ve nedeni önerinin "strateji notu"na yazılır; kullanıcı kartta bunu açıkça görür.
        /// Kullanıcı iptal ederse <see cref="OperationCanceledException"/> yukarı çıkar ve hiçbir şey kaydedilmez.
        /// </summary>
        public async Task<Oneri> OlusturAsync(int veriSetiId, GpuProfili gpu, OneriTercihi tercih = OneriTercihi.KuralTabanli,
                                              IProgress<OneriIlerlemesi>? ilerleme = null, CancellationToken iptal = default)
        {
            if (veriSetiId <= 0)
                throw new DogrulamaException("Lütfen bir veri seti seçin.", "Veri seti");
            ArgumentNullException.ThrowIfNull(gpu);

            var veriSeti = await veriSetleri.GetirAsync(veriSetiId)
                ?? throw new VeriErisimException("Veri seti bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");
            if (!oturum.YoneticiMi && veriSeti.Proje?.KullaniciId != Aktif.Id)
                throw new IsKuraliException("Bu veri seti size ait bir projede olmadığı için öneri alamazsınız.");
            if (!veriSeti.AnalizEdildiMi)
                throw new IsKuraliException($"\"{veriSeti.Ad}\" henüz analiz edilmedi. Önce Veri Setleri ekranında \"Analiz Et\" düğmesine tıklayın.");

            var girdi = new OneriGirdisi(veriSeti, await modeller.ListeleAsync(m => m.AktifMi), gpu);

            // STRATEGY + POLİMORFİZM: değişkenin türü ARAYÜZ; hangi sınıfın kodunun çalışacağı burada seçilir.
            IModelRecommender strateji = tercih == OneriTercihi.YapayZeka ? yapayZeka : kuralTabanli;
            OneriTaslagi taslak;
            string? geriDonusNotu = null;
            try
            {
                taslak = await strateji.OnerAsync(girdi, ilerleme, iptal);
            }
            catch (OllamaException ex)
            {
                // Otomatik geri dönüş: yapay zekâ olmazsa kural tabanlı (her zaman çalışır).
                ilerleme?.Report(new OneriIlerlemesi("Yapay zekâdan yanıt alınamadı, kural tabanlı yönteme geçiliyor…"));
                strateji = kuralTabanli;
                taslak = await strateji.OnerAsync(girdi, ilerleme, iptal);
                geriDonusNotu = $"{ex.Message} Bu yüzden öneri kural tabanlı yöntemle üretildi.";
            }

            var not = string.Join(" ", new[] { geriDonusNotu, taslak.Not }.Where(n => !string.IsNullOrWhiteSpace(n)));
            if (not.Length > 500) not = not[..497] + "…";

            var oneri = new Oneri(veriSeti.Id, taslak.Model.Id, strateji.Strateji, taslak.Ayarlar, taslak.Gerekce,
                                  gpu.VramGb, not, taslak.YapayZekaModeli, taslak.YanitSuresi);
            var kayitli = await oneriler.EkleAsync(oneri);
            return await oneriler.GetirAsync(kayitli.Id) ?? kayitli;   // listede/kartta gereken ilişkilerle
        }

        /// <summary>Kullanıcının önerilen LoRA ayarlarını elle değiştirmesi (CRUD: güncelle).</summary>
        public async Task AyarlariGuncelleAsync(int id, LoraAyarlari yeniAyarlar)
        {
            var mevcut = await MevcutuGetirAsync(id);
            YetkiyiDenetle(mevcut, "Bu öneri size ait bir projede olmadığı için değiştiremezsiniz.");

            // İş kuralı: 16-bit LoRA hedef GPU'ya sığmıyorsa QLoRA kapatılamaz.
            if (!yeniAyarlar.QLoraKullan && mevcut.QwenModel is { } model && model.TahminiLoraVramGb > mevcut.HedefVramGb)
                throw new DogrulamaException(
                    $"{model.Ad} LoRA ile ~{model.TahminiLoraVramGb:0.#} GB bellek ister; hedef GPU {mevcut.HedefVramGb} GB. " +
                    "Bu model için QLoRA (4-bit) açık kalmalıdır.", "QLoRA");

            await oneriler.GuncelleAsync(id, o => o.AyarlariGuncelle(yeniAyarlar));
        }

        /// <summary>Öneri silinemiyorsa nedenini (Türkçe) döndürür; silinebiliyorsa null.</summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            var mevcut = await MevcutuGetirAsync(id);
            if (!YetkiliMi(mevcut))
                return "Bu öneri size ait bir projede olmadığı için silemezsiniz.";
            if (mevcut.EgitimIsleri.FirstOrDefault(e => e.Durum == EgitimDurumu.Calisiyor) is { } calisan)
                return $"Bu öneriye bağlı \"{calisan.Ad}\" eğitimi şu an çalışıyor. Önce Eğitim İşleri ekranından eğitimi durdurun.";
            return null;
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);
            await oneriler.SilAsync(id);   // bağlı eğitim işleri CASCADE ile silinir
        }

        // ------------------------------------------------------------ yardımcılar

        async Task<Oneri> MevcutuGetirAsync(int id) =>
            await oneriler.GetirAsync(id)
            ?? throw new VeriErisimException("Öneri kaydı bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        bool YetkiliMi(Oneri oneri) => oturum.YoneticiMi || oneri.VeriSeti?.Proje?.KullaniciId == Aktif.Id;

        void YetkiyiDenetle(Oneri oneri, string mesaj)
        {
            if (!YetkiliMi(oneri))
                throw new IsKuraliException(mesaj);
        }
    }
}
