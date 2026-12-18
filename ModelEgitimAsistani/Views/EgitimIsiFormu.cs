using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Eğitim işi ekle/düzenle penceresi (<see cref="KayitDialogu"/>'ndan türer).
    ///  - Yeni: bir öneri seçilir; iş adı öneriden otomatik doldurulur (kullanıcı değiştirebilir), yöntem seçilir.
    ///  - Düzenle: öneri değiştirilemez (iş o önerinin ayarlarıyla eğitilir); yöntem yalnızca iş "Bekliyor" iken değişir.
    /// </summary>
    public class EgitimIsiFormu : KayitDialogu
    {
        readonly EgitimServisi _servis;
        readonly TrainingJob? _duzenlenen;
        readonly IReadOnlyList<Oneri> _oneriler;

        readonly ImageComboBoxEdit _oneri = new();
        readonly LabelControl _oneriOzeti = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None };
        readonly TextEdit _ad = new();
        readonly RadioGroup _mod = new();
        readonly LabelControl _modAciklamasi = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None };

        /// <summary>Ad kutusundaki metin otomatik mi üretildi? (Kullanıcı kendisi yazdıysa öneri değişince EZİLMEZ.)</summary>
        string _otomatikAd = "";

        public EgitimIsiFormu(EgitimServisi servis, TrainingJob? duzenlenen, IReadOnlyList<Oneri> oneriler, int? varsayilanOneriId)
            : base(duzenlenen is null ? "Yeni Eğitim İşi" : "Eğitim İşini Düzenle", genislik: 560)
        {
            _servis = servis;
            _duzenlenen = duzenlenen;
            _oneriler = oneriler;

            _oneri.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var o in oneriler)
                _oneri.Properties.Items.Add(new ImageComboBoxItem(OneriMetni(o), (object)o.Id));   // (object): simge indeksi sanılmasın
            // Düzenlenen işin önerisi listede yoksa (ör. yönetici olmayan başka kayıt) yine de görünsün.
            if (duzenlenen?.Oneri is { } mevcut && oneriler.All(o => o.Id != mevcut.Id))
                _oneri.Properties.Items.Add(new ImageComboBoxItem(OneriMetni(mevcut), (object)mevcut.Id));
            _oneri.EditValueChanged += (_, _) => OneriDegisti();

            _oneriOzeti.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _modAciklamasi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _ad.Properties.MaxLength = 100;

            _mod.Properties.Columns = 2;
            _mod.Properties.Items.Add(new RadioGroupItem(EgitimModu.Simulasyon, EgitimModu.Simulasyon.GorunenAd()));
            _mod.Properties.Items.Add(new RadioGroupItem(EgitimModu.Colab, EgitimModu.Colab.GorunenAd()));
            _mod.EditValue = duzenlenen?.Mod ?? EgitimModu.Simulasyon;
            _mod.EditValueChanged += (_, _) => ModAciklamasiniGoster();

            AlanEkle("Öneri", _oneri, zorunlu: true);
            // Yükseklikler başlık satırını da içerir (başlık + iki satır ≈ 66).
            AlanEkle("Öneri ayarları", _oneriOzeti, yukseklik: 66);
            AlanEkle("İş adı", _ad, zorunlu: true);
            AlanEkle("Yöntem", _mod, yukseklik: 60);
            var aciklamaOgesi = AlanEkle("Yöntem açıklaması", _modAciklamasi, yukseklik: 44);
            aciklamaOgesi.TextVisible = false;   // başlıksız: yöntem seçeneklerinin hemen altındaki açıklama

            if (duzenlenen is null)
            {
                _oneri.EditValue = varsayilanOneriId is int id && oneriler.Any(o => o.Id == id) ? id : oneriler.FirstOrDefault()?.Id;
            }
            else
            {
                _oneri.EditValue = duzenlenen.OneriId;
                _oneri.Enabled = false;
                _ad.Text = duzenlenen.Ad;
                _mod.Enabled = duzenlenen.Durum == EgitimDurumu.Bekliyor;
                IpucuEkle(_mod.Enabled
                    ? "Öneri değiştirilemez: iş, oluşturulduğu önerinin modeli ve LoRA ayarlarıyla eğitilir."
                    : $"İş \"{duzenlenen.Durum.GorunenAd()}\" durumunda; yalnızca adı değiştirilebilir.");
            }
            OneriDegisti();
            ModAciklamasiniGoster();
        }

        Oneri? SeciliOneri => _oneri.EditValue is int id
            ? _oneriler.FirstOrDefault(o => o.Id == id) ?? _duzenlenen?.Oneri
            : null;

        static string OneriMetni(Oneri o) =>
            $"{o.VeriSeti?.Ad} · {o.QwenModel?.Ad}  ({o.Strateji.GorunenAd()}, {o.OlusturmaTarihi:dd.MM.yyyy HH:mm})";

        void OneriDegisti()
        {
            var o = SeciliOneri;
            if (o is null)
            {
                _oneriOzeti.Text = $"<color={GriHtml}>Öneri seçin.</color>";
                return;
            }
            var a = o.Ayarlar;
            _oneriOzeti.Text =
                $"<b>{Html(o.QwenModel?.Ad)}</b> · {o.Yontem} · r={a.Rank}, α={a.Alpha} · öğrenme oranı {a.OgrenmeOrani:0.######}<br>" +
                $"<color={GriHtml}>{a.EpochSayisi} epoch · batch {a.BatchBoyutu}×{a.GradyanBirikimi} · dizi {a.MaksimumDiziUzunlugu:N0} token · " +
                $"hedef GPU {o.HedefVramGb} GB</color>";

            // Yeni işte ad, kullanıcı kendisi yazmadıysa öneriden üretilir.
            if (_duzenlenen is null && (_ad.Text.Length == 0 || _ad.Text == _otomatikAd))
            {
                _otomatikAd = $"{o.VeriSeti?.Ad} – {o.QwenModel?.Ad}";
                if (_otomatikAd.Length > 100) _otomatikAd = _otomatikAd[..100];
                _ad.Text = _otomatikAd;
            }
        }

        void ModAciklamasiniGoster() =>
            _modAciklamasi.Text = (_mod.EditValue as EgitimModu? ?? EgitimModu.Simulasyon) == EgitimModu.Simulasyon
                ? $"<color={GriHtml}>Eğitim bu bilgisayarda <b>simüle edilir</b> (gerçek GPU kullanılmaz): ilerleme ve epoch'a göre " +
                  "düşen loss grafiği canlı izlenir.</color>"
                : $"<color={GriHtml}>Google Colab için yapılandırma dosyası ve notebook <b>dışa aktarılır</b>; eğitimi Colab'ın " +
                  "ücretsiz GPU'sunda siz çalıştırırsınız.</color>";

        protected override async Task KaydetAsync()
        {
            if (_oneri.EditValue is not int oneriId)
                throw new DogrulamaException("Lütfen bir öneri seçin.", "Öneri");
            var mod = _mod.EditValue as EgitimModu? ?? EgitimModu.Simulasyon;

            if (_duzenlenen is null)
                KaydedilenId = (await _servis.EkleAsync(oneriId, _ad.Text, mod)).Id;
            else
                await _servis.GuncelleAsync(_duzenlenen.Id, _ad.Text, mod);
        }
    }
}
