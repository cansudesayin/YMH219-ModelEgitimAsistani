using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Yeni öneri penceresi (<see cref="KayitDialogu"/>'ndan türer). Kullanıcı analiz edilmiş bir veri seti ve
    /// hedef GPU'yu seçer; "Öneri Oluştur" düğmesi öneriyi üretip kaydeder.
    /// Seçilen veri setinin analiz özeti hemen altında gösterilir (öneri neye göre yapılacak, görülsün).
    /// </summary>
    public class OneriOlusturFormu : KayitDialogu
    {
        readonly OneriServisi _servis;
        readonly IReadOnlyList<VeriSeti> _veriSetleri;

        readonly ImageComboBoxEdit _veriSeti = new();
        readonly LabelControl _ozet = new();
        readonly ImageComboBoxEdit _gpu = new();

        public OneriOlusturFormu(OneriServisi servis, IReadOnlyList<VeriSeti> analizEdilmisVeriSetleri, int? varsayilanVeriSetiId)
            : base("Yeni Öneri", genislik: 560)
        {
            _servis = servis;
            _veriSetleri = analizEdilmisVeriSetleri;
            KaydetDugmesiMetni = "Öneri Oluştur";

            _veriSeti.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var v in analizEdilmisVeriSetleri)
                _veriSeti.Properties.Items.Add(new ImageComboBoxItem($"{v.Ad}  ({v.Proje?.Ad})", (object)v.Id));   // (object): simge indeksi sanılmasın
            _veriSeti.EditValue = analizEdilmisVeriSetleri.Any(v => v.Id == varsayilanVeriSetiId)
                ? varsayilanVeriSetiId
                : analizEdilmisVeriSetleri.FirstOrDefault()?.Id;
            _veriSeti.EditValueChanged += (_, _) => OzetiGoster();

            _ozet.AllowHtmlString = true;
            _ozet.AutoSizeMode = LabelAutoSizeMode.None;
            _ozet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _gpu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var p in GpuProfili.Tumu)
                _gpu.Properties.Items.Add(new ImageComboBoxItem(p.Ad, (object)p.VramGb));
            _gpu.EditValue = GpuProfili.ColabT4.VramGb;

            AlanEkle("Veri seti", _veriSeti, zorunlu: true);
            AlanEkle("Analiz özeti", _ozet, yukseklik: 66);   // başlık + iki satır
            AlanEkle("Hedef GPU", _gpu, zorunlu: true);
            IpucuEkle("Model, seçilen GPU belleğine sığanlar arasından seçilir. Ücretsiz Colab'da eğitecekseniz T4'ü seçin.");

            OzetiGoster();
        }

        /// <summary>Seçilen veri setinin analiz sonucunu tek satırda gösterir.</summary>
        void OzetiGoster()
        {
            var v = _veriSetleri.FirstOrDefault(x => Equals(x.Id, _veriSeti.EditValue));
            _ozet.Text = v is null
                ? $"<color={GriHtml}>Veri seti seçin.</color>"
                : $"<b>{v.OrnekSayisi:N0}</b> örnek · <b>{v.GorevTuru.GorunenAd()}</b> · {Html(v.Dil)} · " +
                  $"ortalama ~{v.OrtalamaTokenSayisi:N0}, en uzun ~{v.MaksimumTokenSayisi:N0} token<br>" +
                  $"<color={GriHtml}>{Html(v.DosyaAdi)} · analiz: {v.AnalizTarihi:g}</color>";
        }

        protected override async Task KaydetAsync()
        {
            var veriSetiId = _veriSeti.EditValue is int id ? id : 0;
            var gpu = GpuProfili.Bul(_gpu.EditValue is int gb ? gb : GpuProfili.ColabT4.VramGb);
            var oneri = await _servis.OlusturAsync(veriSetiId, gpu);
            KaydedilenId = oneri.Id;
        }
    }
}
