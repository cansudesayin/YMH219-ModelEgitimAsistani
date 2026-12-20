using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Projeler ekranı (<see cref="CrudView{T}"/>'ten türer). Yönetici tüm projeleri, diğer kullanıcılar
    /// yalnızca kendi projelerini görür (<see cref="ProjeServisi"/>). Projeyi silmek bağlı veri setlerini
    /// (ve onlara bağlı öneri/eğitim kayıtlarını) de siler; onay sorusu bunu açıkça söyler.
    /// </summary>
    public class ProjelerView(ProjeServisi servis, IRepository<Proje> repository, OturumBilgisi oturum)
        : CrudView<Proje>(repository, oturum)
    {
        // Form açılırken senkron kullanılacağı için sahip adayları liste yüklenirken önceden alınır.
        List<Kullanici> _sahipAdaylari = [];

        protected override string Baslik => "Projeler";

        protected override string BosListeMesaji =>
            "Henüz proje yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        protected override void SutunlariTanimla()
        {
            Liste.KolonEkle("Ad", "Proje", 240);
            Liste.KolonEkle("Kullanici.AdSoyad", "Sahip", 200);
            Liste.KolonEkle("VeriSetiSayisi", "Veri Seti", 100, "N0", sayisal: true);
            Liste.KolonEkle("Aciklama", "Açıklama");
            Liste.KolonEkle("OlusturmaTarihi", "Oluşturma", 130, "d");
        }

        protected override async Task<List<Proje>> VeriGetirAsync()
        {
            _sahipAdaylari = await servis.SahipAdaylariniGetirAsync();
            return await servis.ListeleAsync();
        }

        protected override KayitDialogu YeniDialogOlustur() =>
            new ProjeFormu(servis, duzenlenen: null, _sahipAdaylari, varsayilanSahipId: Oturum.AktifKullanici!.Id);

        protected override KayitDialogu DuzenleDialogOlustur(Proje kayit) =>
            new ProjeFormu(servis, kayit, _sahipAdaylari, varsayilanSahipId: kayit.KullaniciId);

        protected override string KayitAdi(Proje kayit) => kayit.Ad;

        protected override string SilmeSorusu(Proje kayit) =>
            kayit.VeriSetiSayisi == 0
                ? base.SilmeSorusu(kayit)
                : $"\"{kayit.Ad}\" projesini silmek istediğinize emin misiniz?\n\n" +
                  $"Projeye bağlı {kayit.VeriSetiSayisi} veri seti ve bunlara ait öneri ile eğitim kayıtları da silinecek.\n" +
                  "Bu işlem geri alınamaz.";

        protected override Task<string?> SilmeEngeliniBulAsync(Proje kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(Proje kayit) => servis.SilAsync(kayit.Id);
    }
}
