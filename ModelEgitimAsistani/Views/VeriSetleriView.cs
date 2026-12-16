using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Veri setleri ekranı (<see cref="CrudView{T}"/>'ten türer). Kullanıcı yalnızca kendi projelerindeki
    /// veri setlerini görür (<see cref="VeriSetiServisi"/>). Analiz sütunları 5b'de "Analiz Et" ile dolar.
    /// </summary>
    public class VeriSetleriView(VeriSetiServisi servis, IRepository<VeriSeti> repository)
        : CrudView<VeriSeti>(repository)
    {
        List<Proje> _projeAdaylari = [];

        protected override string Baslik => "Veri Setleri";

        protected override string BosListeMesaji => _projeAdaylari.Count == 0
            ? "Veri seti eklemek için önce bir proje oluşturun (Projeler ekranı)."
            : "Henüz veri seti yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        protected override string? YeniKayitEngeli => _projeAdaylari.Count == 0
            ? "Veri seti bir projeye bağlı olmalıdır.\nÖnce Projeler ekranından bir proje oluşturun."
            : null;

        protected override void SutunlariTanimla()
        {
            // Sayılar sütun PAYLARIDIR; toplamları ne olursa olsun tablo pencereye sığdırılır.
            Liste.KolonEkle("Ad", "Veri Seti", 160);
            Liste.KolonEkle("Proje.Ad", "Proje", 140);
            Liste.KolonEkle("Format", "Biçim", 90);
            Liste.KolonEkle("DosyaAdi", "Dosya", 190);
            Liste.KolonEkle("OrnekSayisi", "Örnek", 70, "N0", sayisal: true);
            Liste.KolonEkle("GorevTuru", "Görev", 120);

            var durum = Liste.KolonEkle("AnalizEdildiMi", "Analiz", 125);
            Liste.Gorunum.RozetKolonuYap(durum, deger => TemaRenkleri.AnalizRozeti(deger is true));
        }

        protected override async Task<List<VeriSeti>> VeriGetirAsync()
        {
            _projeAdaylari = await servis.ProjeAdaylariniGetirAsync();
            Liste.BosListeMesaji = BosListeMesaji;   // proje olup olmamasına göre mesaj değişir
            return await servis.ListeleAsync();
        }

        protected override KayitDialogu YeniDialogOlustur() =>
            new VeriSetiFormu(servis, duzenlenen: null, _projeAdaylari,
                              varsayilanProjeId: SeciliKayit?.ProjeId ?? _projeAdaylari.FirstOrDefault()?.Id);

        protected override KayitDialogu DuzenleDialogOlustur(VeriSeti kayit) =>
            new VeriSetiFormu(servis, kayit, _projeAdaylari, kayit.ProjeId);

        protected override string KayitAdi(VeriSeti kayit) => kayit.Ad;

        protected override string SilmeSorusu(VeriSeti kayit) =>
            kayit.Oneriler.Count == 0
                ? $"\"{kayit.Ad}\" veri setini silmek istediğinize emin misiniz?\n(Diskteki dosya silinmez, yalnızca kayıt kaldırılır.)"
                : $"\"{kayit.Ad}\" veri setini silmek istediğinize emin misiniz?\n\n" +
                  $"Bu veri setine ait {kayit.Oneriler.Count} öneri ve bunlara bağlı eğitim işleri de silinecek.\n" +
                  "(Diskteki dosya silinmez.) Bu işlem geri alınamaz.";

        protected override Task<string?> SilmeEngeliniBulAsync(VeriSeti kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(VeriSeti kayit) => servis.SilAsync(kayit.Id);
    }
}
