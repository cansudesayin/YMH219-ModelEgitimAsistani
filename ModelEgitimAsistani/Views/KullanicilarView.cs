using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Kullanıcılar ekranı (liste, ekle, düzenle, sil). Tüm akış <see cref="CrudView{T}"/>'ten gelir;
    /// bu sınıf yalnızca Kullanıcı'ya özgü olanı yazar: sütunlar, pencereler ve yetki kuralı.
    /// Silme işlemi iş kurallarını uygulayan <see cref="KullaniciServisi"/> üzerinden yapılır.
    /// </summary>
    public class KullanicilarView(KullaniciServisi servis, IRepository<Kullanici> repository, OturumBilgisi oturum)
        : CrudView<Kullanici>(repository, oturum)
    {
        protected override string Baslik => "Kullanıcılar";

        // Yetki kuralı: bu ekranı yalnızca yöneticiler kullanabilir.
        protected override string? ErisimEngeli =>
            Oturum.YoneticiMi ? null : "Kullanıcı yönetimi yalnızca yöneticilere açıktır.";

        protected override string BosListeMesaji =>
            "Henüz kullanıcı yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        protected override void SutunlariTanimla()
        {
            Liste.KolonEkle("AdSoyad", "Ad Soyad");
            Liste.KolonEkle("KullaniciAdi", "Kullanıcı Adı");
            Liste.KolonEkle("Eposta", "E-posta");
            Liste.KolonEkle("Rol", "Rol", 130);

            var durum = Liste.KolonEkle("AktifMi", "Durum", 90);
            Liste.Gorunum.RozetKolonuYap(durum, deger => TemaRenkleri.AktiflikRozeti(deger is true));

            Liste.KolonEkle("SonGirisTarihi", "Son Giriş", 160, "g");
        }

        protected override KayitDialogu YeniDialogOlustur() =>
            new KullaniciFormu(servis, duzenlenen: null, kendiHesabi: false);

        protected override KayitDialogu DuzenleDialogOlustur(Kullanici kayit) =>
            new KullaniciFormu(servis, kayit, kendiHesabi: kayit.Id == Oturum.AktifKullanici?.Id);

        protected override string KayitAdi(Kullanici kayit) => $"{kayit.AdSoyad} ({kayit.KullaniciAdi})";

        // Kendini silme, son yönetici ve projesi olan kullanıcı kontrolleri serviste; onaydan önce sorulur.
        protected override Task<string?> SilmeEngeliniBulAsync(Kullanici kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);

        // Silme doğrudan repository'ye değil, iş kurallarını uygulayan servise gider.
        protected override Task KayitSilAsync(Kullanici kayit) => servis.SilAsync(kayit.Id);
    }
}
