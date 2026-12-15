using DevExpress.Images;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Uygulama açılışında gösterilen giriş penceresi.
    ///
    /// Tasarım kuralları: alanlar LayoutControl ile hizalı, zorunlu alanlarda uyarı simgesi
    /// (DXValidationProvider), hata mesajları Türkçe ve formun altında gösterilir.
    /// Form, doğrulama işini kendisi yapmaz; <see cref="IKimlikDogrulamaServisi"/>'ne devreder.
    /// </summary>
    public class GirisForm : XtraForm
    {
        readonly IKimlikDogrulamaServisi _servis;
        readonly OturumBilgisi _oturum;

        readonly LayoutControl _yerlesim = new();
        readonly TextEdit _kullaniciAdiKutusu = new();
        readonly TextEdit _sifreKutusu = new();
        readonly CheckEdit _sifreGoster = new();
        readonly LabelControl _hataEtiketi = new();
        readonly SimpleButton _girisDugmesi = new();
        readonly SimpleButton _cikisDugmesi = new();
        readonly DXValidationProvider _dogrulama = new();

        public GirisForm(IKimlikDogrulamaServisi servis, OturumBilgisi oturum)
        {
            _servis = servis;
            _oturum = oturum;
            FormuKur();
            YerlesimiKur();
            DogrulamaKurallariniKur();
        }

        void FormuKur()
        {
            Text = "Giriş";
            ClientSize = new Size(420, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AcceptButton = _girisDugmesi;     // Enter tuşu giriş yapar
            CancelButton = _cikisDugmesi;     // Esc tuşu kapatır
        }

        void YerlesimiKur()
        {
            _yerlesim.Dock = DockStyle.Fill;
            Controls.Add(_yerlesim);
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(28);

            // --- Başlık ve alt başlık ---
            var baslik = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Text = "Model Eğitim Asistanı" };
            baslik.Appearance.Font = new Font(baslik.Appearance.Font.FontFamily, 18f, FontStyle.Bold);
            var baslikOgesi = _yerlesim.AddItem(string.Empty, baslik);
            baslikOgesi.TextVisible = false;
            SabitYukseklik(baslikOgesi, 40);

            var altBaslik = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Text = "Devam etmek için giriş yapın." };
            altBaslik.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
            var altBaslikOgesi = _yerlesim.AddItem(string.Empty, altBaslik);
            altBaslikOgesi.TextVisible = false;
            SabitYukseklik(altBaslikOgesi, 28);

            // --- Alanlar ---
            _kullaniciAdiKutusu.Properties.NullValuePrompt = "Kullanıcı adınız";
            _kullaniciAdiKutusu.Properties.MaxLength = 50;
            AlanEkle("Kullanıcı adı", _kullaniciAdiKutusu);

            _sifreKutusu.Properties.NullValuePrompt = "Şifreniz";
            _sifreKutusu.Properties.UseSystemPasswordChar = true;
            _sifreKutusu.Properties.MaxLength = 100;
            AlanEkle("Şifre", _sifreKutusu);

            _sifreGoster.Text = "Şifreyi göster";
            _sifreGoster.CheckedChanged += (_, _) => _sifreKutusu.Properties.UseSystemPasswordChar = !_sifreGoster.Checked;
            var gosterOgesi = _yerlesim.AddItem(string.Empty, _sifreGoster);
            gosterOgesi.TextVisible = false;

            // --- Hata mesajı alanı (yer her zaman ayrılır; mesaj gelince yerleşim kaymaz) ---
            _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
            _hataEtiketi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _hataEtiketi.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
            var hataOgesi = _yerlesim.AddItem(string.Empty, _hataEtiketi);
            hataOgesi.TextVisible = false;
            SabitYukseklik(hataOgesi, 44);

            // --- Düğmeler yan yana ---
            _girisDugmesi.Text = "Giriş Yap";
            _girisDugmesi.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage("svgimages/business objects/bo_user.svg");
            _girisDugmesi.ImageOptions.SvgImageSize = new Size(18, 18);
            _girisDugmesi.Click += GirisDugmesi_Click;

            _cikisDugmesi.Text = "Çıkış";
            _cikisDugmesi.DialogResult = DialogResult.Cancel;

            var girisOgesi = _yerlesim.AddItem(string.Empty, _girisDugmesi);
            girisOgesi.TextVisible = false;
            SabitYukseklik(girisOgesi, 36);
            var cikisOgesi = new LayoutControlItem { Control = _cikisDugmesi, TextVisible = false };
            _yerlesim.Root.AddItem(cikisOgesi, girisOgesi, DevExpress.XtraLayout.Utils.InsertType.Right);
            SabitYukseklik(cikisOgesi, 36);
        }

        void AlanEkle(string baslik, Control kontrol)
        {
            var oge = _yerlesim.AddItem(baslik, kontrol);
            oge.TextLocation = DevExpress.Utils.Locations.Top;
        }

        static void SabitYukseklik(LayoutControlItem oge, int yukseklik)
        {
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(40, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);   // 0 = genişlikte sınır yok
        }

        void DogrulamaKurallariniKur()
        {
            // Zorunlu alan boşsa kutunun yanında uyarı simgesi çıkar.
            _dogrulama.SetValidationRule(_kullaniciAdiKutusu,
                new ConditionValidationRule("Kullanıcı adı boş bırakılamaz.", ConditionOperator.IsNotBlank) { ErrorType = ErrorType.Warning });
            _dogrulama.SetValidationRule(_sifreKutusu,
                new ConditionValidationRule("Şifre boş bırakılamaz.", ConditionOperator.IsNotBlank) { ErrorType = ErrorType.Warning });
        }

        async void GirisDugmesi_Click(object? sender, EventArgs e)
        {
            _hataEtiketi.Text = string.Empty;
            if (!_dogrulama.Validate())
                return;

            Mesgul(true);
            try
            {
                var kullanici = await _servis.GirisYapAsync(_kullaniciAdiKutusu.Text, _sifreKutusu.Text);
                _oturum.OturumAc(kullanici);
                DialogResult = DialogResult.OK;   // pencereyi kapatır; çağıran taraf devam eder
            }
            catch (Exception ex) when (ex is DogrulamaException or KimlikDogrulamaException or VeriErisimException)
            {
                HataGoster(ex.Message);
            }
            catch (Exception ex)
            {
                // Beklenmeyen bir durum: uygulama çökmesin, kullanıcıya bilgi verilsin.
                HataGoster($"Beklenmeyen bir hata oluştu: {ex.Message}");
            }
            finally
            {
                if (!IsDisposed)
                    Mesgul(false);
            }
        }

        void HataGoster(string mesaj)
        {
            _hataEtiketi.Text = mesaj;
            _sifreKutusu.SelectAll();
            _sifreKutusu.Focus();
        }

        void Mesgul(bool mesgul)
        {
            _girisDugmesi.Enabled = !mesgul;
            _kullaniciAdiKutusu.Enabled = !mesgul;
            _sifreKutusu.Enabled = !mesgul;
            _girisDugmesi.Text = mesgul ? "Giriş yapılıyor..." : "Giriş Yap";
            UseWaitCursor = mesgul;
        }
    }
}
