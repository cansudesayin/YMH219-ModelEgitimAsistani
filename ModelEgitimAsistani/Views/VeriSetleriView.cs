using DevExpress.XtraEditors;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Veri setleri ekranı (<see cref="CrudView{T}"/>'ten türer). Kullanıcı yalnızca kendi projelerindeki
    /// veri setlerini görür (<see cref="VeriSetiServisi"/>).
    /// Ek düğmeler: "Analiz Et" dosyayı uzantısına uygun analizciyle (CSV/JSON/TXT) inceler ve sonucu kaydeder;
    /// "Analiz Sonucu" kaydedilmiş sonucu ayrıntılı pencerede gösterir.
    /// </summary>
    public class VeriSetleriView : CrudView<VeriSeti>
    {
        readonly VeriSetiServisi servis;
        List<Proje> _projeAdaylari = [];

        public VeriSetleriView(VeriSetiServisi servis, IRepository<VeriSeti> repository, OturumBilgisi oturum)
            : base(repository, oturum)
        {
            this.servis = servis;
            // Ekrana özel eylemler; ana pencere bunları şeritte "Analiz" grubunda gösterir.
            Liste.EkEylemEkle("Analiz Et", "svgimages/business objects/bo_kpi_definition.svg",
                AnalizEtAsync, "Analiz", secimGerekir: true, ipucu: "Seçili veri setini analiz et (örnek sayısı, görev türü, dil, token)");
            Liste.EkEylemEkle("Analiz Sonucu", "svgimages/icon builder/actions_zoom.svg",
                () => SonucuGosterAsync(SeciliKayit?.Id), "Analiz", secimGerekir: true, ipucu: "Seçili veri setinin analiz sonucunu göster");
        }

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

        // ------------------------------------------------------------ Analiz

        /// <summary>
        /// Seçili veri setini analiz eder. Bozuk dosyada (ör. eksik parantezli JSON) analizcinin Türkçe
        /// mesajı gösterilir; analiz başarılıysa liste yenilenir ve sonuç penceresi açılır.
        /// </summary>
        async Task AnalizEtAsync()
        {
            var secili = SeciliKayit;
            if (secili is null) return;

            Liste.Mesgul(true);
            UseWaitCursor = true;
            try
            {
                await servis.AnalizEtAsync(secili.Id);
            }
            catch (AnalizException ex)
            {
                XtraMessageBox.Show(FindForm(),
                    $"\"{secili.Ad}\" analiz edilemedi.\n\n{ex.Message}\n\nDosyayı düzeltip yeniden \"Analiz Et\" düğmesine tıklayın.",
                    "Analiz Yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception ex) when (ex is IsKuraliException or VeriErisimException or DogrulamaException)
            {
                Uyari(ex.Message);
                return;
            }
            catch (Exception ex)
            {
                Hata("Analiz yapılamadı", $"Beklenmeyen bir hata oluştu: {ex.Message}");
                return;
            }
            finally
            {
                UseWaitCursor = false;
                Liste.Mesgul(false);
            }

            await YenileAsync(secili.Id);
            await SonucuGosterAsync(secili.Id);
        }

        /// <summary>Kaydedilmiş analiz sonucunu (veritabanındaki taze haliyle) ayrıntı penceresinde açar.</summary>
        async Task SonucuGosterAsync(int? id)
        {
            if (id is null) return;
            VeriSeti? kayit;
            try { kayit = await Repository.GetirAsync(id.Value); }
            catch (VeriErisimException ex) { Hata("Kayıt açılamadı", ex.Message); return; }

            if (kayit is null)
            {
                Uyari("Bu veri seti artık yok. Başka bir yerden silinmiş olabilir; liste yenileniyor.");
                await YenileAsync();
                return;
            }
            if (!kayit.AnalizEdildiMi)
            {
                Uyari($"\"{kayit.Ad}\" henüz analiz edilmedi.\nÖnce \"Analiz Et\" düğmesine tıklayın.");
                return;
            }

            using var form = new AnalizSonucuFormu(kayit, () => servis.OnizlemeGetirAsync(kayit));
            form.ShowDialog(FindForm());
        }
    }
}
