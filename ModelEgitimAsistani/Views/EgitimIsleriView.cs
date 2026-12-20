using DevExpress.XtraEditors.Repository;
using System.Diagnostics;
using DevExpress.XtraEditors;
using ModelEgitimAsistani.DisaAktarim;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Egitim;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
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
        readonly ColabDisaAktarmaServisi disaAktarma;

        /// <summary>Son seçilen dışa aktarım klasörü (oturum boyunca hatırlanır).</summary>
        static string? _sonKlasor;
        List<Oneri> _oneriAdaylari = [];

        /// <summary>
        /// Canlı liste: yönetici her olayda (ilerleme kaydedildikten SONRA yayınlanır) listeyi hemen sessizce yeniler; böylece
        /// liste eğitim ekranıyla aynı değeri gösterir. Yenileme sürerken gelen olaylar birleştirilir: yenileme bitince
        /// bir kez daha yenilenir (aynı anda iki sorgu çalışmaz, olay kaçmaz).
        /// </summary>
        volatile bool _degisti;
        bool _yenileniyor;

        public EgitimIsleriView(EgitimServisi servis, EgitimYoneticisi yonetici, ColabDisaAktarmaServisi disaAktarma,
                                IRepository<TrainingJob> repository, OturumBilgisi oturum) : base(repository, oturum)
        {
            this.servis = servis;
            this.yonetici = yonetici;
            this.disaAktarma = disaAktarma;
            Liste.EkEylemEkle("Eğitim Ekranı", "svgimages/spreadsheet/createlinechart.svg",
                () => EgitimEkraniniAcAsync(SeciliKayit?.Id), "Eğitim", secimGerekir: true,
                ipucu: "Seçili işin canlı eğitim ekranını aç (ilerleme, loss grafiği, Başlat/Durdur)");
            Liste.EkEylemEkle("Colab'a Aktar", "svgimages/export/exportfile.svg",
                ColabaAktarAsync, "Eğitim", secimGerekir: true,
                ipucu: "Seçili iş için Google Colab notebook'u ve yapılandırma dosyalarını oluştur");

            yonetici.Ilerledi += YoneticiOlayi;
            yonetici.DurumDegisti += YoneticiOlayi;
            VisibleChanged += async (_, _) => { if (Visible) await CanliYenileAsync(); };   // gizliyken kaçan değişiklikler
        }

        /// <summary>Olay ARKA PLAN iş parçacığından gelir: bayrağı kaldır, yenilemeyi arayüz iş parçacığına aktar.</summary>
        void YoneticiOlayi(object? sender, EventArgs e)
        {
            _degisti = true;
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(async () => await CanliYenileAsync());
        }

        async Task CanliYenileAsync()
        {
            if (_yenileniyor || !Visible || IsDisposed) return;   // sürmekte olan yenileme bayrağı görüp yeniden döner
            _yenileniyor = true;
            try
            {
                while (_degisti && !IsDisposed)
                {
                    _degisti = false;
                    // Sessiz yenileme: "Yükleniyor" göstergesi ve düğme kilitleme yok; seçim ve kaydırma konumu korunur.
                    var veri = await servis.ListeleAsync();
                    if (IsDisposed) return;
                    var ust = Liste.Gorunum.TopRowIndex;
                    Liste.VeriKaynagiAta(veri, SeciliKayit?.Id);
                    Liste.Gorunum.TopRowIndex = ust;
                }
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
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Seçili işi Google Colab için dışa aktarır: klasör seçtirir, servis işe ait yeni bir klasöre notebook + JSON + YAML +
        /// BENIOKU yazar ve veri setini kopyalar. Sonuçta dosyalar listelenir ve klasör açılabilir.
        /// </summary>
        async Task ColabaAktarAsync()
        {
            if (SeciliKayit is not { } is_) return;

            // Windows'un STANDART klasör seçme penceresi (Gezgin görünümü, Windows dilinde). DevExpress'in ağaç görünümlü
            // penceresi "Yeni Klasör" ile açılıp yeniden adlandırılan klasör için ESKİ adı ("Yeni Klasör") döndürüyordu;
            // standart pencere seçilen klasörün gerçek yolunu verir.
            using var dialog = new FolderBrowserDialog
            {
                Description = "Colab dosyalarının oluşturulacağı klasörü seçin (içinde işe ait yeni bir klasör açılır)",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true,
                InitialDirectory = _sonKlasor is { } son && Directory.Exists(son)
                    ? son
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath)) return;
            _sonKlasor = dialog.SelectedPath;

            DisaAktarimSonucu sonuc;
            Liste.Mesgul(true);
            try
            {
                sonuc = await disaAktarma.DisaAktarAsync(is_.Id, dialog.SelectedPath);
            }
            catch (Exception ex) when (ex is DisaAktarimException or IsKuraliException or DogrulamaException or VeriErisimException)
            {
                Hata("Colab'a aktarılamadı", ex.Message);
                return;
            }
            finally
            {
                Liste.Mesgul(false);
            }

            var mesaj =
                $"\"{is_.Ad}\" Google Colab için dışa aktarıldı.\n\n" +
                $"Klasör:\n{sonuc.Klasor}\n\n" +
                "Dosyalar:\n" + string.Join("\n", sonuc.Dosyalar.Select(d => "• " + d)) + "\n\n" +
                "Sonraki adım: colab.research.google.com → Dosya → Not defteri yükle → colab_egitim.ipynb; " +
                "ardından T4 GPU seçip tüm hücreleri çalıştırın (ayrıntılar BENIOKU.md'de).\n\n" +
                "Klasör açılsın mı?";
            if (XtraMessageBox.Show(FindForm(), mesaj, "Colab'a aktarıldı", MessageBoxButtons.YesNo, MessageBoxIcon.Information)
                != DialogResult.Yes)
                return;
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{sonuc.Klasor}\"") { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Hata("Klasör açılamadı", $"{sonuc.Klasor}\n\n{ex.Message}");
            }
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
            Liste.KolonEkle("ModAdi", "Yöntem", 100, ornek: "Simülasyon");
            var durum = Liste.KolonEkle("DurumAdi", "Durum", 95);
            Liste.Gorunum.RozetKolonuYap<TrainingJob>(durum, j => TemaRenkleri.EgitimDurumuRozeti(j.Durum));

            // İlerleme: hücrede yüzde yazılı bir çubuk (ekran yalnızca gösterir, değeri durum makinesi değiştirir).
            var ilerleme = Liste.KolonEkle("IlerlemeYuzdesiTam", "İlerleme", 110, sayisal: true);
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
