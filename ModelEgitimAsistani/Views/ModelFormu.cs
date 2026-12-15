using DevExpress.XtraEditors;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Model kataloğu ekle/düzenle penceresi (<see cref="KayitDialogu"/>'ndan türer).
    /// Asıl doğrulama <see cref="QwenModel"/> sınıfındadır (kapsülleme); form yalnızca değerleri iletir,
    /// domain'in fırlattığı <see cref="DogrulamaException"/> taban sınıfta ilgili kutuda gösterilir.
    /// </summary>
    public class ModelFormu : KayitDialogu
    {
        readonly ModelKatalogServisi _servis;
        readonly QwenModel? _duzenlenen;

        readonly TextEdit _ad = new();
        readonly TextEdit _aile = new();
        readonly SpinEdit _parametre = new();
        readonly SpinEdit _baglam = new();
        readonly ImageComboBoxEdit _uzmanlik = EnumKutusu.Olustur<ModelUzmanligi>(ModelUzmanligi.Genel);
        readonly CheckEdit _aktif = new() { Text = "Katalogda aktif", Checked = true };
        readonly TextEdit _hfId = new();
        readonly TextEdit _ollama = new();
        readonly TextEdit _lisans = new();
        readonly MemoEdit _aciklama = new();

        public ModelFormu(ModelKatalogServisi servis, QwenModel? duzenlenen)
            : base(duzenlenen is null ? "Yeni Model" : "Modeli Düzenle", genislik: 560)
        {
            _servis = servis;
            _duzenlenen = duzenlenen;

            _ad.Properties.MaxLength = 100;
            _aile.Properties.MaxLength = 50;
            _hfId.Properties.MaxLength = 150;
            _ollama.Properties.MaxLength = 100;
            _lisans.Properties.MaxLength = 50;
            _aciklama.Properties.MaxLength = 500;

            _parametre.Properties.IsFloatValue = true;
            _parametre.Properties.Increment = 0.5m;
            _parametre.Properties.MinValue = 0.1m;
            _parametre.Properties.MaxValue = 1000m;
            _parametre.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _parametre.Properties.DisplayFormat.FormatString = "0.0##";
            _parametre.Value = 1.5m;

            _baglam.Properties.IsFloatValue = false;
            _baglam.Properties.Increment = 1024;
            _baglam.Properties.MinValue = 512;
            _baglam.Properties.MaxValue = 1_048_576;
            _baglam.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _baglam.Properties.DisplayFormat.FormatString = "N0";
            _baglam.Value = 32768;

            var adOgesi = AlanEkle("Model adı", _ad, zorunlu: true);
            AlanEkle("Model ailesi", _aile, zorunlu: true, yanina: adOgesi);

            var paramOgesi = AlanEkle("Parametre sayısı (milyar)", _parametre, zorunlu: true);
            AlanEkle("Bağlam uzunluğu (token)", _baglam, zorunlu: true, yanina: paramOgesi);

            var uzmanlikOgesi = AlanEkle("Uzmanlık", _uzmanlik);
            AlanEkle("Durum", _aktif, yanina: uzmanlikOgesi);

            AlanEkle("Hugging Face kimliği", _hfId, zorunlu: true);
            IpucuEkle("\"kurum/model\" biçiminde, ör. Qwen/Qwen2.5-0.5B-Instruct");

            var ollamaOgesi = AlanEkle("Ollama etiketi", _ollama);
            AlanEkle("Lisans", _lisans, zorunlu: true, yanina: ollamaOgesi);

            AlanEkle("Açıklama", _aciklama, yukseklik: 70);

            // Domain bu alanları "Parametre sayısı (milyar)" vb. adlarla bildirir; formdaki başlıklarla aynıdır.
            HataAlaniEsle("Hugging Face kimliği", _hfId);

            if (duzenlenen is not null)
            {
                _ad.Text = duzenlenen.Ad;
                _aile.Text = duzenlenen.Aile;
                _parametre.Value = (decimal)duzenlenen.ParametreMilyar;
                _baglam.Value = duzenlenen.BaglamUzunlugu;
                _uzmanlik.EditValue = duzenlenen.Uzmanlik;
                _aktif.Checked = duzenlenen.AktifMi;
                _hfId.Text = duzenlenen.HuggingFaceId;
                _ollama.Text = duzenlenen.OllamaEtiketi;
                _lisans.Text = duzenlenen.Lisans;
                _aciklama.Text = duzenlenen.Aciklama;
            }
        }

        protected override async Task KaydetAsync()
        {
            var uzmanlik = (ModelUzmanligi)_uzmanlik.EditValue;
            var parametre = (double)_parametre.Value;
            var baglam = (int)_baglam.Value;

            if (_duzenlenen is null)
                await _servis.EkleAsync(_ad.Text, _aile.Text, parametre, baglam, uzmanlik,
                                        _hfId.Text, _ollama.Text, _lisans.Text, _aciklama.Text);
            else
                await _servis.GuncelleAsync(_duzenlenen.Id, _ad.Text, _aile.Text, parametre, baglam, uzmanlik,
                                            _hfId.Text, _ollama.Text, _lisans.Text, _aciklama.Text, _aktif.Checked);
        }
    }
}
