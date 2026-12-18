using DevExpress.XtraEditors.Repository;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Egitim;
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
        readonly EgitimYoneticisi yonetici;
        List<Oneri> _oneriAdaylari = [];

        /// <summary>
        /// Canlı liste: yönetici bir olay yayınlayınca "değişti" işaretlenir; zamanlayıcı en fazla saniyede bir listeyi
        /// sessizce yeniler (her nokta için veritabanına gitmemek ve titremeyi önlemek için).
        /// </summary>
        readonly System.Windows.Forms.Timer _canliYenileme = new() { Interval = 1000 };
        volatile bool _degisti;
        bool _yenileniyor;

        public EgitimIsleriView(EgitimServisi servis, EgitimYoneticisi yonetici, IRepository<TrainingJob> repository) : base(repository)
        {
            this.servis = servis;
            this.yonetici = yonetici;
            Liste.EkDugmeEkle("Eğitim Ekranı", "svgimages/spreadsheet/createlinechart.svg",
                async (_, _) => await EgitimEkraniniAcAsync(SeciliKayit?.Id), genislik: 150, secimGerekir: true);

            // Olaylar arka plan iş parçacığından gelir; burada yalnızca bayrak kaldırılır (arayüze dokunulmaz).
            yonetici.Ilerledi += YoneticiOlayi;
            yonetici.DurumDegisti += YoneticiOlayi;
            _canliYenileme.Tick += async (_, _) => await CanliYenileAsync();
            _canliYenileme.Start();
        }

        void YoneticiOlayi(object? sender, EventArgs e) => _degisti = true;

        async Task CanliYenileAsync()
        {
            if (!_degisti || _yenileniyor || !Visible) return;
            _degisti = false;
            _yenileniyor = true;
            try
            {
                // Sessiz yenileme: "Yükleniyor" göstergesi ve düğme kilitleme yok; seçim ve kaydırma konumu korunur.
                var veri = await servis.ListeleAsync();
                var ust = Liste.Gorunum.TopRowIndex;
                Liste.VeriKaynagiAta(veri, SeciliKayit?.Id);
                Liste.Gorunum.TopRowIndex = ust;
            }
            catch (Exception ex) when (ex is VeriErisimException or IsKuraliException)
            {
                // Bir sonraki olayda yeniden denenir; arka planda sürekli hata kutusu açılmasın.
            }
            finally
            {
                _yenileniyor = false;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                yonetici.Ilerledi -= YoneticiOlayi;
                yonetici.DurumDegisti -= YoneticiOlayi;
                _canliYenileme.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>Seçili işin eğitim ekranını (veritabanındaki güncel haliyle) açar.</summary>
        async Task EgitimEkraniniAcAsync(int? id)
        {
            if (id is null) return;
            TrainingJob? is_;
            try { is_ = await Repository.GetirAsync(id.Value); }
            catch (VeriErisimException ex) { Hata("Eğitim işi açılamadı", ex.Message); return; }

            if (is_ is null)
            {
                Uyari("Bu eğitim işi artık yok. Başka bir yerden silinmiş olabilir; liste yenileniyor.");
                await YenileAsync();
                return;
            }
            EgitimEkraniFormu.Ac(is_, yonetici, Repository, FindForm());
        }

        /// <summary>Yeni simülasyon işi kaydedilince eğitim ekranı hemen açılır (kullanıcı "Başlat"a basabilsin).</summary>
        protected override async Task YeniKayitEklendiAsync(KayitDialogu dialog)
        {
            if (dialog.KaydedilenId is int id && SeciliKayit is { Id: var secili, Mod: EgitimModu.Simulasyon } && secili == id)
                await EgitimEkraniniAcAsync(id);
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
