using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Eğitim işi iş kuralları ve yetki:
    ///  - Yönetici tüm işleri, diğer kullanıcılar yalnızca KENDİ projelerindeki önerilere ait işleri görür/yönetir.
    ///  - Her iş bir öneriye dayanır (öneri yoksa iş oluşturulamaz).
    ///  - Durum geçişleri <see cref="TrainingJob"/> içindeki durum makinesindedir; servis yalnızca yetkiyi denetleyip
    ///    ilgili metodu çağırır (kural tek yerde).
    ///  - Çalışan bir iş silinemez (önce durdurulmalı).
    /// </summary>
    public class EgitimServisi(IRepository<TrainingJob> isler, IRepository<Oneri> oneriler, OturumBilgisi oturum)
    {
        Kullanici Aktif => oturum.AktifKullanici
            ?? throw new IsKuraliException("Oturum açık olmadığı için bu işlem yapılamaz.");

        public Task<List<TrainingJob>> ListeleAsync()
        {
            if (oturum.YoneticiMi) return isler.ListeleAsync();
            var benimId = Aktif.Id;
            return isler.ListeleAsync(e => e.Oneri!.VeriSeti!.Proje!.KullaniciId == benimId);
        }

        /// <summary>Formdaki "Öneri" listesi: kullanıcının görebildiği öneriler (en yenisi üstte).</summary>
        public Task<List<Oneri>> OneriAdaylariniGetirAsync()
        {
            if (oturum.YoneticiMi) return oneriler.ListeleAsync();
            var benimId = Aktif.Id;
            return oneriler.ListeleAsync(o => o.VeriSeti!.Proje!.KullaniciId == benimId);
        }

        /// <summary>Yeni eğitim işi (durumu "Bekliyor"). Kaydedilen iş döner.</summary>
        public async Task<TrainingJob> EkleAsync(int oneriId, string ad, EgitimModu mod)
        {
            if (oneriId <= 0)
                throw new DogrulamaException("Lütfen bir öneri seçin.", "Öneri");
            var oneri = await oneriler.GetirAsync(oneriId)
                ?? throw new VeriErisimException("Öneri bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");
            if (!oturum.YoneticiMi && oneri.VeriSeti?.Proje?.KullaniciId != Aktif.Id)
                throw new IsKuraliException("Bu öneri size ait bir projede olmadığı için eğitim işi oluşturamazsınız.");

            return await isler.EkleAsync(new TrainingJob(oneriId, ad, mod));
        }

        /// <summary>Ad her zaman, yöntem yalnızca iş "Bekliyor" iken değiştirilebilir (kural <see cref="TrainingJob.ModDegistir"/>'de).</summary>
        public async Task GuncelleAsync(int id, string ad, EgitimModu mod)
        {
            await YetkiliIsiGetirAsync(id, "değiştiremezsiniz");
            await isler.GuncelleAsync(id, e =>
            {
                e.AdDegistir(ad);
                e.ModDegistir(mod);
            });
        }

        // ------------------------------------------------------------ durum geçişleri (Egitim/EgitimYoneticisi kullanır)

        public async Task BaslatAsync(int id)
        {
            await YetkiliIsiGetirAsync(id, "başlatamazsınız");
            await isler.GuncelleAsync(id, e => e.Baslat());
        }

        /// <summary>Simülasyonun bir noktasını kaydeder (yetki başlatırken denetlendi; bu çağrı saniyede birkaç kez gelir).</summary>
        public async Task IlerlemeKaydetAsync(int id, double epoch, double yuzde, double kayip) =>
            await isler.GuncelleAsync(id, e => e.IlerlemeKaydet(epoch, yuzde, kayip));

        /// <summary>
        /// Uygulama açılışında çağrılır: önceki oturumda eğitim sürerken uygulama kapandıysa iş veritabanında "Çalışıyor"
        /// kalmıştır ama onu çalıştıran kimse yoktur. Bu işler "Bekliyor"a döndürülür (yeniden başlatılabilsinler).
        /// Oturumdan bağımsız bir sistem işidir; etkilenen iş sayısını döndürür.
        /// </summary>
        public async Task<int> YarimKalanlariSifirlaAsync()
        {
            var yarim = await isler.ListeleAsync(e => e.Durum == EgitimDurumu.Calisiyor);
            foreach (var e in yarim)
                await isler.GuncelleAsync(e.Id, x => x.Durdur());
            return yarim.Count;
        }

        public async Task DurdurAsync(int id)
        {
            await YetkiliIsiGetirAsync(id, "durduramazsınız");
            await isler.GuncelleAsync(id, e => e.Durdur());
        }

        public async Task TamamlaAsync(int id)
        {
            await YetkiliIsiGetirAsync(id, "tamamlayamazsınız");
            await isler.GuncelleAsync(id, e => e.Tamamla());
        }

        // ------------------------------------------------------------ silme

        /// <summary>İş silinemiyorsa nedenini (Türkçe) döndürür; silinebiliyorsa null.</summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            var mevcut = await MevcutuGetirAsync(id);
            if (!YetkiliMi(mevcut))
                return "Bu eğitim işi size ait bir projede olmadığı için silemezsiniz.";
            if (mevcut.Durum == EgitimDurumu.Calisiyor)
                return $"\"{mevcut.Ad}\" şu an çalışıyor; çalışan bir eğitim silinemez. Önce eğitimi durdurun.";
            return null;
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);
            await isler.SilAsync(id);
        }

        // ------------------------------------------------------------ yardımcılar

        async Task<TrainingJob> MevcutuGetirAsync(int id) =>
            await isler.GetirAsync(id)
            ?? throw new VeriErisimException("Eğitim işi bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        bool YetkiliMi(TrainingJob is_) => oturum.YoneticiMi || is_.Oneri?.VeriSeti?.Proje?.KullaniciId == Aktif.Id;

        /// <summary>İşi getirir; kullanıcının değilse Türkçe <see cref="IsKuraliException"/> ("... {islem}"). Dışa aktarım servisi de kullanır.</summary>
        public async Task<TrainingJob> YetkiliIsiGetirAsync(int id, string islem)
        {
            var mevcut = await MevcutuGetirAsync(id);
            if (!YetkiliMi(mevcut))
                throw new IsKuraliException($"Bu eğitim işi size ait bir projede olmadığı için {islem}.");
            return mevcut;
        }
    }
}
