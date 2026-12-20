using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Öneriler ekranı (<see cref="CrudView{T}"/>'ten türer).
    ///  - Yeni: analiz edilmiş bir veri seti için öneri üretilir, ardından öneri kartı açılır.
    ///  - Düzenle: önerilen LoRA ayarları elle değiştirilir.
    ///  - Öneri Kartı: önerilen model, strateji etiketi, LoRA ayarları ve gerekçe.
    /// Kullanıcı yalnızca kendi projelerindeki veri setlerine ait önerileri görür (<see cref="OneriServisi"/>).
    /// </summary>
    public class OnerilerView : CrudView<Oneri>
    {
        readonly OneriServisi servis;
        readonly OllamaIsitici isitici;
        List<VeriSeti> _veriSetiAdaylari = [];

        public OnerilerView(OneriServisi servis, OllamaIsitici isitici, IRepository<Oneri> repository, OturumBilgisi oturum)
            : base(repository, oturum)
        {
            this.servis = servis;
            this.isitici = isitici;
            Liste.EkEylemEkle("Öneri Kartı", "svgimages/icon builder/actions_zoom.svg",
                () => KartiGosterAsync(SeciliKayit?.Id), "Öneri", secimGerekir: true,
                ipucu: "Seçili önerinin modelini, LoRA ayarlarını ve gerekçesini büyük kartta göster");
        }

        protected override string Baslik => "Öneriler";

        protected override string BosListeMesaji => _veriSetiAdaylari.Count == 0
            ? "Öneri almak için önce bir veri setini analiz edin (Veri Setleri ekranı → \"Analiz Et\")."
            : "Henüz öneri yok. Bir veri seti için öneri almak üzere \"Yeni\" düğmesine tıklayın.";

        protected override string? YeniKayitEngeli => _veriSetiAdaylari.Count == 0
            ? "Öneri yalnızca analiz edilmiş bir veri seti için yapılabilir.\n" +
              "Veri Setleri ekranında bir veri setini seçip \"Analiz Et\" düğmesine tıklayın."
            : null;

        protected override void SutunlariTanimla()
        {
            Liste.KolonEkle("VeriSeti.Ad", "Veri Seti", 150);
            Liste.KolonEkle("VeriSeti.Proje.Ad", "Proje", 120);
            Liste.KolonEkle("QwenModel.Ad", "Önerilen Model", 190);
            Liste.KolonEkle("Yontem", "Yöntem", 100);
            Liste.KolonEkle("HedefVramGb", "GPU", 70, "0 'GB'", sayisal: true);
            var strateji = Liste.KolonEkle("StratejiEtiketi", "Strateji", 230);
            Liste.Gorunum.RozetKolonuYap<Oneri>(strateji, TemaRenkleri.StratejiRozeti);   // etiket + renk satırdaki öneriden
            Liste.KolonEkle("OlusturmaTarihi", "Tarih", 120, "g");
        }

        protected override async Task<List<Oneri>> VeriGetirAsync()
        {
            _veriSetiAdaylari = await servis.AnalizEdilmisVeriSetleriniGetirAsync();
            Liste.BosListeMesaji = BosListeMesaji;
            return await servis.ListeleAsync();
        }

        protected override KayitDialogu YeniDialogOlustur() =>
            new OneriOlusturFormu(servis, isitici, _veriSetiAdaylari, SeciliKayit?.VeriSetiId);

        protected override KayitDialogu DuzenleDialogOlustur(Oneri kayit) => new OneriDuzenleFormu(servis, kayit);

        /// <summary>Yeni öneri kaydedilince kartı hemen gösterilir (kullanıcı sonucu aramak zorunda kalmaz).</summary>
        protected override Task YeniKayitEklendiAsync(KayitDialogu dialog) => KartiGosterAsync(dialog.KaydedilenId);

        protected override string KayitAdi(Oneri kayit) => $"{kayit.QwenModel?.Ad} – {kayit.VeriSeti?.Ad}";

        protected override string SilmeSorusu(Oneri kayit) =>
            kayit.EgitimIsleri.Count == 0
                ? $"\"{KayitAdi(kayit)}\" önerisini silmek istediğinize emin misiniz?\nBu işlem geri alınamaz."
                : $"\"{KayitAdi(kayit)}\" önerisini silmek istediğinize emin misiniz?\n\n" +
                  $"Bu öneriye bağlı {kayit.EgitimIsleri.Count} eğitim işi de silinecek. Bu işlem geri alınamaz.";

        protected override Task<string?> SilmeEngeliniBulAsync(Oneri kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(Oneri kayit) => servis.SilAsync(kayit.Id);

        /// <summary>Önerinin kartını (veritabanındaki taze haliyle) açar.</summary>
        async Task KartiGosterAsync(int? id)
        {
            if (id is null) return;
            Oneri? oneri;
            try { oneri = await Repository.GetirAsync(id.Value); }
            catch (VeriErisimException ex) { Hata("Öneri açılamadı", ex.Message); return; }

            if (oneri is null)
            {
                Uyari("Bu öneri artık yok. Başka bir yerden silinmiş olabilir; liste yenileniyor.");
                await YenileAsync();
                return;
            }
            using var form = new OneriKartiFormu(oneri);
            form.ShowDialog(FindForm());
        }
    }
}
