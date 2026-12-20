using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Qwen model kataloğu ekranı (<see cref="CrudView{T}"/>'ten türer). Katalog herkese açıktır;
    /// önerilerde kullanılmış model silinemez (onaydan önce uyarılır), pasif yapılabilir.
    /// Değişiklik yalnızca yöneticiye açıktır; diğer kullanıcılar listeyi salt okunur görür.
    /// </summary>
    public class ModelKatalogView(ModelKatalogServisi servis, IRepository<QwenModel> repository, OturumBilgisi oturum)
        : CrudView<QwenModel>(repository, oturum)
    {
        protected override string Baslik => "Model Kataloğu";

        // Katalogu herkes görür, ama ekleme/düzenleme/silme yalnızca yöneticiye açıktır.
        protected override bool DegisiklikYapilabilir => Oturum.YoneticiMi;

        protected override string BosListeMesaji =>
            "Katalogda model yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        protected override void SutunlariTanimla()
        {
            // Sayılar sütun PAYLARIDIR (tablo her zaman pencereye sığdırılır). Başlıklar kısa tutuldu,
            // birimler hücredeki biçimde yazılır (ör. "0,5 B", "2,2 GB").
            Liste.KolonEkle("Ad", "Model", 190);
            Liste.KolonEkle("Aile", "Aile", 95, ornek: "Qwen2.5");
            Liste.KolonEkle("ParametreMilyar", "Parametre", 95, "0.0## 'B'", sayisal: true);
            Liste.KolonEkle("BaglamUzunlugu", "Bağlam (token)", 115, "N0", sayisal: true);
            Liste.KolonEkle("Uzmanlik", "Uzmanlık", 95);
            Liste.KolonEkle("TahminiLoraVramGb", "LoRA VRAM", 95, "0.0 'GB'", sayisal: true);
            Liste.KolonEkle("TahminiQLoraVramGb", "QLoRA VRAM", 100, "0.0 'GB'", sayisal: true);
            Liste.KolonEkle("OllamadaVarMi", "Ollama", 70);

            var durum = Liste.KolonEkle("AktifMi", "Durum", 80);
            Liste.Gorunum.RozetKolonuYap(durum, deger => TemaRenkleri.AktiflikRozeti(deger is true));
        }

        protected override KayitDialogu YeniDialogOlustur() => new ModelFormu(servis, duzenlenen: null);
        protected override KayitDialogu DuzenleDialogOlustur(QwenModel kayit) => new ModelFormu(servis, kayit);
        protected override string KayitAdi(QwenModel kayit) => kayit.Ad;

        protected override Task<string?> SilmeEngeliniBulAsync(QwenModel kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(QwenModel kayit) => servis.SilAsync(kayit.Id);
    }
}
