using DevExpress.XtraEditors;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Kullanıcı ekleme / düzenleme penceresi. <see cref="KayitDialogu"/>'ndan türer; yalnızca alanları
    /// ve "ne kaydedilecek" adımını (<see cref="KaydetAsync"/>) tanımlar. Doğrulama, hata gösterimi,
    /// düğmeler ve boyutlandırma taban sınıftan gelir (KALITIM).
    /// </summary>
    public class KullaniciFormu : KayitDialogu
    {
        readonly KullaniciServisi _servis;
        readonly Kullanici? _duzenlenen;   // null ise yeni kayıt

        readonly TextEdit _kullaniciAdi = new();
        readonly TextEdit _adSoyad = new();
        readonly TextEdit _eposta = new();
        readonly ImageComboBoxEdit _rol = EnumKutusu.Olustur<KullaniciRolu>(KullaniciRolu.Kullanici);
        readonly CheckEdit _aktif = new() { Text = "Hesap aktif", Checked = true };
        readonly TextEdit _sifre = new();
        readonly TextEdit _sifreTekrar = new();

        /// <param name="kendiHesabi">Oturum açan kullanıcı kendi kaydını düzenliyorsa rol ve durum kilitlenir.</param>
        public KullaniciFormu(KullaniciServisi servis, Kullanici? duzenlenen, bool kendiHesabi)
            : base(duzenlenen is null ? "Yeni Kullanıcı" : "Kullanıcıyı Düzenle")
        {
            _servis = servis;
            _duzenlenen = duzenlenen;
            var yeni = duzenlenen is null;

            _kullaniciAdi.Properties.MaxLength = 50;
            _adSoyad.Properties.MaxLength = 100;
            _eposta.Properties.MaxLength = 150;
            foreach (var kutu in new[] { _sifre, _sifreTekrar })
            {
                kutu.Properties.UseSystemPasswordChar = true;
                kutu.Properties.MaxLength = 100;
            }

            AlanEkle("Kullanıcı adı", _kullaniciAdi, zorunlu: true);
            AlanEkle("Ad soyad", _adSoyad, zorunlu: true);
            AlanEkle("E-posta", _eposta);

            var rolOgesi = AlanEkle("Rol", _rol);
            AlanEkle("Durum", _aktif, yanina: rolOgesi);

            var sifreOgesi = AlanEkle("Şifre", _sifre, zorunlu: yeni);
            AlanEkle("Şifre (tekrar)", _sifreTekrar, zorunlu: yeni, yanina: sifreOgesi);

            if (!yeni)
            {
                IpucuEkle("Şifreyi değiştirmek istemiyorsanız şifre alanlarını boş bırakın.");
                _kullaniciAdi.Text = duzenlenen!.KullaniciAdi;
                _adSoyad.Text = duzenlenen.AdSoyad;
                _eposta.Text = duzenlenen.Eposta;
                _rol.EditValue = duzenlenen.Rol;
                _aktif.Checked = duzenlenen.AktifMi;
            }

            if (kendiHesabi)
            {
                _rol.Enabled = false;
                _aktif.Enabled = false;
                IpucuEkle("Oturum açtığınız hesabın rolünü ve durumunu değiştiremezsiniz.");
            }
        }

        protected override async Task KaydetAsync()
        {
            if (_sifre.Text != _sifreTekrar.Text)
                throw new DogrulamaException("Şifre ile şifre tekrarı aynı değil.", "Şifre (tekrar)");

            var rol = (KullaniciRolu)_rol.EditValue;

            if (_duzenlenen is null)
                await _servis.EkleAsync(_kullaniciAdi.Text, _adSoyad.Text, _eposta.Text, rol, _sifre.Text);
            else
                await _servis.GuncelleAsync(_duzenlenen.Id, _kullaniciAdi.Text, _adSoyad.Text, _eposta.Text,
                                            rol, _aktif.Checked, _sifre.Text);
        }
    }
}
