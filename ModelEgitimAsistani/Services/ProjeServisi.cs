using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Proje iş kuralları ve yetki:
    ///  - Yönetici tüm projeleri görür/yönetir ve proje sahibini seçebilir.
    ///  - Normal kullanıcı yalnızca KENDİ projelerini görür/yönetir; yeni projenin sahibi kendisidir.
    ///  - Proje sahibi aktif bir kullanıcı olmalıdır.
    /// Yetki burada denetlenir (yalnızca ekranı gizlemek yetmez, kural servistedir).
    /// </summary>
    public class ProjeServisi(IRepository<Proje> projeler, IRepository<Kullanici> kullanicilar, OturumBilgisi oturum)
    {
        Kullanici Aktif => oturum.AktifKullanici
            ?? throw new IsKuraliException("Oturum açık olmadığı için bu işlem yapılamaz.");

        /// <summary>Yönetici hepsini, diğerleri yalnızca kendi projelerini görür.</summary>
        public Task<List<Proje>> ListeleAsync()
        {
            if (oturum.YoneticiMi) return projeler.ListeleAsync();
            var benimId = Aktif.Id;
            return projeler.ListeleAsync(p => p.KullaniciId == benimId);
        }

        /// <summary>Formdaki "Sahip" listesi: yöneticiye aktif kullanıcılar, diğerlerine yalnızca kendisi.</summary>
        public async Task<List<Kullanici>> SahipAdaylariniGetirAsync() =>
            oturum.YoneticiMi
                ? await kullanicilar.ListeleAsync(k => k.AktifMi)
                : [Aktif];

        public async Task<Proje> EkleAsync(string ad, string? aciklama, int sahipId)
        {
            await SahipKuraliniDenetleAsync(sahipId);
            return await projeler.EkleAsync(new Proje(ad, aciklama, sahipId));
        }

        public async Task GuncelleAsync(int id, string ad, string? aciklama, int sahipId)
        {
            var mevcut = await MevcutuGetirAsync(id);
            ErisimiDenetle(mevcut);
            // Sahip değişmiyorsa (ör. pasif kullanıcıya ait eski proje düzenleniyor) yeniden denetlenmez.
            if (sahipId != mevcut.KullaniciId)
                await SahipKuraliniDenetleAsync(sahipId);
            await projeler.GuncelleAsync(id, p => p.Guncelle(ad, aciklama, sahipId));
        }

        /// <summary>Proje silinemiyorsa nedenini (Türkçe) döndürür; silinebiliyorsa null.</summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            var mevcut = await MevcutuGetirAsync(id);
            return oturum.YoneticiMi || mevcut.KullaniciId == Aktif.Id
                ? null
                : "Bu proje size ait olmadığı için silemezsiniz.";
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);
            await projeler.SilAsync(id);
        }

        async Task<Proje> MevcutuGetirAsync(int id) =>
            await projeler.GetirAsync(id)
            ?? throw new VeriErisimException("Proje kaydı bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        void ErisimiDenetle(Proje proje)
        {
            if (!oturum.YoneticiMi && proje.KullaniciId != Aktif.Id)
                throw new IsKuraliException("Bu proje size ait olmadığı için değiştiremezsiniz.");
        }

        async Task SahipKuraliniDenetleAsync(int sahipId)
        {
            if (!oturum.YoneticiMi && sahipId != Aktif.Id)
                throw new IsKuraliException("Yalnızca kendi adınıza proje oluşturabilirsiniz.");

            var sahip = await kullanicilar.GetirAsync(sahipId);
            if (sahip is null || !sahip.AktifMi)
                throw new DogrulamaException("Proje sahibi aktif bir kullanıcı olmalıdır.", "Sahip");
        }
    }
}
