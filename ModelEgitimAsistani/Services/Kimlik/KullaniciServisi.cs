using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;

namespace ModelEgitimAsistani.Services.Kimlik
{
    /// <summary>
    /// Kullanıcı yönetimi iş kuralları. Repository yalnızca "kaydet / sil" bilir; "kim neyi yapabilir"
    /// bilgisi bu serviste toplanır (katmanlı mimari: ekran → servis → repository → veritabanı).
    ///
    /// Kurallar:
    ///  - Oturum açan kullanıcı kendi hesabını silemez, pasif yapamaz, yönetici yetkisini kaldıramaz.
    ///  - Sistemde her zaman en az bir AKTİF yönetici kalmalıdır.
    ///  - Şifre değiştirirken mevcut şifre doğrulanır.
    /// İhlalde Türkçe mesajlı <see cref="IsKuraliException"/> fırlatılır.
    /// </summary>
    public class KullaniciServisi(IRepository<Kullanici> kullanicilar, IRepository<Proje> projeler, OturumBilgisi oturum)
    {
        const string SonYoneticiMesaji =
            "Sistemde en az bir aktif yönetici bulunmalıdır. Son yönetici silinemez, pasif yapılamaz veya yetkisi alınamaz.";

        public Task<Kullanici> EkleAsync(string kullaniciAdi, string adSoyad, string? eposta, KullaniciRolu rol, string sifre) =>
            kullanicilar.EkleAsync(new Kullanici(kullaniciAdi, adSoyad, eposta, rol, sifre));

        /// <param name="yeniSifre">Boş bırakılırsa şifre değişmez.</param>
        public async Task GuncelleAsync(int id, string kullaniciAdi, string adSoyad, string? eposta,
                                        KullaniciRolu rol, bool aktifMi, string? yeniSifre)
        {
            var mevcut = await MevcutuGetirAsync(id);
            var kendisi = id == oturum.AktifKullanici?.Id;
            var yoneticiydi = mevcut.Rol == KullaniciRolu.Yonetici;

            if (kendisi && !aktifMi)
                throw new IsKuraliException("Oturum açtığınız hesabı pasif yapamazsınız.");
            if (kendisi && yoneticiydi && rol != KullaniciRolu.Yonetici)
                throw new IsKuraliException("Kendi yönetici yetkinizi kaldıramazsınız.");

            // Aktif bir yöneticinin yöneticiliği veya aktifliği kalkıyorsa, geride başka aktif yönetici olmalı.
            var yoneticiligiKaybediyor = yoneticiydi && mevcut.AktifMi && (rol != KullaniciRolu.Yonetici || !aktifMi);
            if (yoneticiligiKaybediyor)
                await SonAktifYoneticiDegilseGecAsync();

            await kullanicilar.GuncelleAsync(id, k =>
            {
                k.Guncelle(kullaniciAdi, adSoyad, eposta, rol, aktifMi);
                if (!string.IsNullOrEmpty(yeniSifre))
                    k.SifreDegistir(yeniSifre);
            });
        }

        /// <summary>
        /// Kullanıcı silinemiyorsa nedenini (Türkçe) döndürür, silinebiliyorsa null.
        /// Ekran bunu onaydan ÖNCE çağırır; <see cref="SilAsync"/> da aynı kuralı yeniden uygular (güvenlik ağı).
        /// Kural tek yerde (burada) durur, kod tekrarı yoktur.
        /// </summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            if (id == oturum.AktifKullanici?.Id)
                return "Oturum açtığınız hesabı silemezsiniz.";

            var mevcut = await MevcutuGetirAsync(id);

            if (mevcut.Rol == KullaniciRolu.Yonetici && mevcut.AktifMi
                && await kullanicilar.SayAsync(k => k.Rol == KullaniciRolu.Yonetici && k.AktifMi) <= 1)
                return SonYoneticiMesaji;

            var projeSayisi = await projeler.SayAsync(p => p.KullaniciId == id);
            if (projeSayisi > 0)
                return $"Bu kullanıcının {projeSayisi} projesi olduğu için silinemez.\nÖnce projelerini silin ya da kullanıcıyı pasif yapın.";

            return null;
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);

            await kullanicilar.SilAsync(id);
        }

        /// <summary>Kullanıcının kendi şifresini değiştirmesi: önce mevcut şifre doğrulanır.</summary>
        public async Task SifreDegistirAsync(int id, string mevcutSifre, string yeniSifre)
        {
            var kullanici = await MevcutuGetirAsync(id);
            if (!kullanici.SifreDogruMu(mevcutSifre ?? string.Empty))
                throw new DogrulamaException("Mevcut şifre yanlış.", "Mevcut şifre");
            if (mevcutSifre == yeniSifre)
                throw new DogrulamaException("Yeni şifre mevcut şifreyle aynı olamaz.", "Yeni şifre");

            await kullanicilar.GuncelleAsync(id, k => k.SifreDegistir(yeniSifre));
        }

        async Task<Kullanici> MevcutuGetirAsync(int id) =>
            await kullanicilar.GetirAsync(id)
            ?? throw new VeriErisimException("Kullanıcı kaydı bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        /// <summary>Aktif yönetici sayısı 1 veya daha azsa (yani işlem yapılan son yöneticiyse) kural ihlali fırlatır.</summary>
        async Task SonAktifYoneticiDegilseGecAsync()
        {
            var aktifYoneticiSayisi = await kullanicilar.SayAsync(k => k.Rol == KullaniciRolu.Yonetici && k.AktifMi);
            if (aktifYoneticiSayisi <= 1)
                throw new IsKuraliException(SonYoneticiMesaji);
        }
    }
}
