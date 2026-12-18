using DevExpress.XtraEditors.Repository;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Eğitim İşleri ekranı (<see cref="CrudView{T}"/>'ten türer).
    /// Listede durum renkli rozetle (Bekliyor gri, Çalışıyor turuncu, Bitti yeşil) ve ilerleme çubuğuyla görünür.
    /// Kullanıcı yalnızca kendi projelerindeki önerilere ait işleri görür (<see cref="EgitimServisi"/>).
    /// </summary>
    public class EgitimIsleriView : CrudView<TrainingJob>
    {
        readonly EgitimServisi servis;
        List<Oneri> _oneriAdaylari = [];

        public EgitimIsleriView(EgitimServisi servis, IRepository<TrainingJob> repository) : base(repository)
        {
            this.servis = servis;
        }

        protected override string Baslik => "Eğitim İşleri";

        protected override string BosListeMesaji => _oneriAdaylari.Count == 0
            ? "Eğitim işi bir öneriye dayanır. Önce Öneriler ekranında bir veri seti için öneri alın."
            : "Henüz eğitim işi yok. Bir öneriyi eğitmek için \"Yeni\" düğmesine tıklayın.";

        protected override string? YeniKayitEngeli => _oneriAdaylari.Count == 0
            ? "Eğitim işi oluşturmak için önce bir öneri gerekir.\n" +
              "Öneriler ekranında \"Yeni\" ile analiz edilmiş bir veri seti için öneri alın."
            : null;

        protected override void SutunlariTanimla()
        {
            Liste.KolonEkle("Ad", "İş Adı", 190);
            Liste.KolonEkle("Oneri.VeriSeti.Proje.Ad", "Proje", 110);
            Liste.KolonEkle("Oneri.QwenModel.Ad", "Model", 160);
            Liste.KolonEkle("ModAdi", "Yöntem", 100);
            var durum = Liste.KolonEkle("DurumAdi", "Durum", 95);
            Liste.Gorunum.RozetKolonuYap<TrainingJob>(durum, j => TemaRenkleri.EgitimDurumuRozeti(j.Durum));

            // İlerleme: hücrede yüzde yazılı bir çubuk (ekran yalnızca gösterir, değeri durum makinesi değiştirir).
            var ilerleme = Liste.KolonEkle("IlerlemeYuzdesi", "İlerleme", 110, sayisal: true);
            var cubuk = new RepositoryItemProgressBar { Minimum = 0, Maximum = 100, ShowTitle = true, PercentView = true };
            Liste.Tablo.RepositoryItems.Add(cubuk);
            ilerleme.ColumnEdit = cubuk;

            Liste.KolonEkle("SonKayip", "Loss", 70, "0.000", sayisal: true);
            Liste.KolonEkle("OlusturmaTarihi", "Oluşturma", 120, "g");
        }

        protected override async Task<List<TrainingJob>> VeriGetirAsync()
        {
            _oneriAdaylari = await servis.OneriAdaylariniGetirAsync();
            Liste.BosListeMesaji = BosListeMesaji;
            return await servis.ListeleAsync();
        }

        protected override KayitDialogu YeniDialogOlustur() =>
            new EgitimIsiFormu(servis, null, _oneriAdaylari, SeciliKayit?.OneriId);

        protected override KayitDialogu DuzenleDialogOlustur(TrainingJob kayit) =>
            new EgitimIsiFormu(servis, kayit, _oneriAdaylari, null);

        protected override string KayitAdi(TrainingJob kayit) => kayit.Ad;

        protected override string SilmeSorusu(TrainingJob kayit) =>
            kayit.Durum == EgitimDurumu.Bitti
                ? $"\"{kayit.Ad}\" tamamlanmış bir eğitim. Silinirse sonucu (loss, süre) da silinir.\nSilmek istediğinize emin misiniz?"
                : $"\"{kayit.Ad}\" eğitim işini silmek istediğinize emin misiniz?\nBu işlem geri alınamaz.";

        protected override Task<string?> SilmeEngeliniBulAsync(TrainingJob kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(TrainingJob kayit) => servis.SilAsync(kayit.Id);
    }
}
