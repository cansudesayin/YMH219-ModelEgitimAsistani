using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Veri seti ekle/düzenle penceresi (<see cref="KayitDialogu"/>'ndan türer).
    /// Dosya "..." düğmesiyle seçilir; ad boşsa dosya adından doldurulur, format uzantıdan otomatik belirlenir.
    /// </summary>
    public class VeriSetiFormu : KayitDialogu
    {
        readonly VeriSetiServisi _servis;
        readonly VeriSeti? _duzenlenen;

        readonly TextEdit _ad = new();
        readonly ImageComboBoxEdit _proje = new();
        readonly ButtonEdit _dosya = new();
        readonly LabelControl _formatBilgisi = new();

        public VeriSetiFormu(VeriSetiServisi servis, VeriSeti? duzenlenen, IReadOnlyList<Proje> projeAdaylari, int? varsayilanProjeId)
            : base(duzenlenen is null ? "Yeni Veri Seti" : "Veri Setini Düzenle", genislik: 560)
        {
            _servis = servis;
            _duzenlenen = duzenlenen;

            _ad.Properties.MaxLength = 100;
            _dosya.Properties.MaxLength = 500;
            _dosya.ButtonClick += (_, _) => DosyaSec();
            _dosya.EditValueChanged += (_, _) => FormatiGoster();

            _proje.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var p in projeAdaylari)
                _proje.Properties.Items.Add(new ImageComboBoxItem(p.Ad, (object)p.Id));   // (object): int simge indeksi sanılmasın
            _proje.EditValue = duzenlenen?.ProjeId ?? varsayilanProjeId;

            AlanEkle("Dosya yolu", _dosya, zorunlu: true);
            AlanEkle("Biçim", _formatBilgisi);
            AlanEkle("Veri seti adı", _ad, zorunlu: true);
            AlanEkle("Proje", _proje, zorunlu: true);
            IpucuEkle($"Desteklenen dosyalar: .csv, .json, .jsonl, .txt (en fazla {VeriSetiServisi.EnBuyukDosyaMb} MB).");
            if (duzenlenen is { AnalizEdildiMi: true })
                IpucuEkle("Dosyayı değiştirirseniz önceki analiz sonucu silinir.");

            HataAlaniEsle("proje", _proje);   // domain "Lütfen bir proje seçin." hatasını "proje" adıyla verir

            if (duzenlenen is not null)
            {
                _ad.Text = duzenlenen.Ad;
                _dosya.Text = duzenlenen.DosyaYolu;
            }
            FormatiGoster();
        }

        void DosyaSec()
        {
            using var pencere = new OpenFileDialog
            {
                Title = "Veri seti dosyası seçin",
                Filter = "Veri dosyaları (*.csv;*.json;*.jsonl;*.txt)|*.csv;*.json;*.jsonl;*.txt|Tüm dosyalar (*.*)|*.*",
                CheckFileExists = true,
            };
            if (File.Exists(_dosya.Text))
                pencere.InitialDirectory = Path.GetDirectoryName(_dosya.Text);
            if (pencere.ShowDialog(this) != DialogResult.OK) return;

            _dosya.Text = pencere.FileName;
            if (string.IsNullOrWhiteSpace(_ad.Text))
                _ad.Text = Path.GetFileNameWithoutExtension(pencere.FileName);
        }

        /// <summary>Uzantıdan anlaşılan biçimi kullanıcıya hemen gösterir (kaydetmeden önce geri bildirim).</summary>
        void FormatiGoster()
        {
            var uzanti = Path.GetExtension(_dosya.Text ?? "");
            _formatBilgisi.Text = string.IsNullOrEmpty(uzanti)
                ? "Dosya seçildiğinde otomatik belirlenir"
                : VeriSeti.DesteklenenUzantilar.TryGetValue(uzanti, out var format)
                    ? format.GorunenAd()
                    : $"Desteklenmiyor ({uzanti})";
        }

        protected override async Task KaydetAsync()
        {
            var projeId = _proje.EditValue is int id ? id : 0;   // 0 → domain "Lütfen bir proje seçin." der
            if (_duzenlenen is null)
                await _servis.EkleAsync(_ad.Text, _dosya.Text, projeId);
            else
                await _servis.GuncelleAsync(_duzenlenen.Id, _ad.Text, _dosya.Text, projeId);
        }
    }
}
