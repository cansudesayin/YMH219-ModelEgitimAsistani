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
        : CrudView<QwenModel>(repository)
    {
        protected override string Baslik => "Model Kataloğu";

        // Katalogu herkes görür, ama ekleme/düzenleme/silme yalnızca yöneticiye açıktır.
        protected override bool DegisiklikYapilabilir => oturum.YoneticiMi;

        protected override string BosListeMesaji =>
            "Katalogda model yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        protected override void SutunlariTanimla()
        {
            Liste.KolonEkle("Ad", "Model", 200);
            Liste.KolonEkle("Aile", "Aile", 130);
            Liste.KolonEkle("ParametreMilyar", "Parametre (milyar)", 140, "0.0##", sayisal: true);
            Liste.KolonEkle("BaglamUzunlugu", "Bağlam (token)", 130, "N0", sayisal: true);
            Liste.KolonEkle("Uzmanlik", "Uzmanlık", 110);
            Liste.KolonEkle("TahminiLoraVramGb", "LoRA VRAM (GB)", 130, "0.0", sayisal: true);
            Liste.KolonEkle("TahminiQLoraVramGb", "QLoRA VRAM (GB)", 140, "0.0", sayisal: true);
            Liste.KolonEkle("OllamadaVarMi", "Ollama", 90);

            var durum = Liste.KolonEkle("AktifMi", "Durum", 100);
            Liste.Gorunum.RozetKolonuYap(durum, deger => TemaRenkleri.AktiflikRozeti(deger is true));
        }

        protected override KayitDialogu YeniDialogOlustur() => new ModelFormu(servis, duzenlenen: null);
        protected override KayitDialogu DuzenleDialogOlustur(QwenModel kayit) => new ModelFormu(servis, kayit);
        protected override string KayitAdi(QwenModel kayit) => kayit.Ad;

        protected override Task<string?> SilmeEngeliniBulAsync(QwenModel kayit) => servis.SilmeEngeliniBulAsync(kayit.Id);
        protected override Task KayitSilAsync(QwenModel kayit) => servis.SilAsync(kayit.Id);
    }
}
