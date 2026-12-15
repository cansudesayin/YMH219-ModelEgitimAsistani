using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Proje ekle/düzenle penceresi (<see cref="KayitDialogu"/>'ndan türer).
    /// "Sahip" listesini ekran verir: yönetici için aktif kullanıcılar, diğerleri için yalnızca kendisi
    /// (tek seçenek olduğu için kutu kilitlidir).
    /// </summary>
    public class ProjeFormu : KayitDialogu
    {
        readonly ProjeServisi _servis;
        readonly Proje? _duzenlenen;

        readonly TextEdit _ad = new();
        readonly ImageComboBoxEdit _sahip = new();
        readonly MemoEdit _aciklama = new();

        public ProjeFormu(ProjeServisi servis, Proje? duzenlenen, IReadOnlyList<Kullanici> sahipAdaylari, int varsayilanSahipId)
            : base(duzenlenen is null ? "Yeni Proje" : "Projeyi Düzenle", genislik: 520)
        {
            _servis = servis;
            _duzenlenen = duzenlenen;

            _ad.Properties.MaxLength = 100;
            _aciklama.Properties.MaxLength = 500;

            _sahip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var k in sahipAdaylari)
                _sahip.Properties.Items.Add(new ImageComboBoxItem($"{k.AdSoyad} ({k.KullaniciAdi})", (object)k.Id));

            // Düzenlenen projenin sahibi (artık pasif olsa bile) listede görünsün.
            if (duzenlenen?.Kullanici is { } mevcutSahip && sahipAdaylari.All(k => k.Id != mevcutSahip.Id))
                _sahip.Properties.Items.Add(new ImageComboBoxItem($"{mevcutSahip.AdSoyad} ({mevcutSahip.KullaniciAdi})", (object)mevcutSahip.Id));

            _sahip.EditValue = duzenlenen?.KullaniciId ?? varsayilanSahipId;
            _sahip.Enabled = _sahip.Properties.Items.Count > 1;   // tek seçenek varsa değiştirilemez

            AlanEkle("Proje adı", _ad, zorunlu: true);
            AlanEkle("Sahip", _sahip, zorunlu: true);
            if (!_sahip.Enabled)
                IpucuEkle("Projeler adınıza oluşturulur; yalnızca yönetici sahibi değiştirebilir.");
            AlanEkle("Açıklama", _aciklama, yukseklik: 80);

            if (duzenlenen is not null)
            {
                _ad.Text = duzenlenen.Ad;
                _aciklama.Text = duzenlenen.Aciklama;
            }
        }

        protected override async Task KaydetAsync()
        {
            if (_sahip.EditValue is not int sahipId)
                throw new DogrulamaException("Lütfen proje sahibini seçin.", "Sahip");

            if (_duzenlenen is null)
                await _servis.EkleAsync(_ad.Text, _aciklama.Text, sahipId);
            else
                await _servis.GuncelleAsync(_duzenlenen.Id, _ad.Text, _aciklama.Text, sahipId);
        }
    }
}
