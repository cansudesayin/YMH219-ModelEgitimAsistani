using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Uygulama açılışında gösterilen giriş penceresi. İKİ PARÇALIDIR: solda vurgu renginde tanıtım paneli
    /// (<see cref="GirisVitrini"/>: logo, ad, slogan), sağda giriş formu.
    ///
    /// Tasarım kuralları: alanlar LayoutControl ile hizalı, zorunlu alanlarda uyarı simgesi
    /// (<see cref="ZorunluAlanKontrolu"/>), hata mesajları Türkçe ve formun altında gösterilir.
    /// Pencere boyutu içeriğe göre hesaplanır; hiçbir ekran ölçeğinde kaydırma çubuğu çıkmaz.
    /// Form, kimlik doğrulamayı kendisi yapmaz; <see cref="IKimlikDogrulamaServisi"/>'ne devreder.
    /// </summary>
    public class GirisForm : XtraForm
    {
        const int MantiksalGenislik = 400;   // sağdaki formun genişliği (%100 ölçekte piksel; geçerli DPI'a göre büyütülür)
        const int SolPanelGenisligi = 300;   // soldaki tanıtım panelinin genişliği (mantıksal piksel)

        readonly IKimlikDogrulamaServisi _servis;
        readonly OturumBilgisi _oturum;

        readonly LayoutControl _yerlesim = new();
        readonly GirisVitrini _vitrin = new() { Dock = DockStyle.Left };
        readonly TextEdit _kullaniciAdiKutusu = new();
        readonly TextEdit _sifreKutusu = new();
        readonly CheckEdit _sifreGoster = new();
        readonly LabelControl _hataEtiketi = new();
        readonly SimpleButton _girisDugmesi = new();
        readonly SimpleButton _cikisDugmesi = new();
        readonly ZorunluAlanKontrolu _zorunlu;

        public GirisForm(IKimlikDogrulamaServisi servis, OturumBilgisi oturum)
        {
            _servis = servis;
            _oturum = oturum;
            _zorunlu = new ZorunluAlanKontrolu(this);
            FormuKur();
            YerlesimiKur();
        }

        void FormuKur()
        {
            Text = $"Giriş – {Logo.UygulamaAdi}";
            Icon = Logo.Simge;             // görev çubuğunda ve başlıkta uygulama simgesi
            ShowIcon = true;
            ShowInTaskbar = true;          // ana pencereden önce açılır: görev çubuğunda görünmeli
            ClientSize = new Size(LogicalToDeviceUnits(MantiksalGenislik + SolPanelGenisligi), LogicalToDeviceUnits(420));  // OnLoad'da içeriğe göre düzeltilir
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
            _yerlesim.AutoScroll = false;   // kaydırma çubuğu hiç çıkmasın; pencere zaten içeriğe göre boyutlanıyor
            // Sıra önemli: Dock'ta SON eklenen ÖNCE yerleşir; sol panel önce kenara yapışır, form kalan yeri doldurur.
            Controls.Add(_yerlesim);
            _vitrin.Width = LogicalToDeviceUnits(SolPanelGenisligi);
            Controls.Add(_vitrin);
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(36, 36, 28, 28);

            // Üstte ve altta boşluk öğesi: sol panel formdan uzunsa form dikeyde ORTADA durur (boşluk ikisine eşit bölünür).
            BoslukEkle();

            // --- Başlık ve alt başlık ---
            var baslik = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Text = "Hoş geldiniz" };
            baslik.Appearance.Font = new Font(baslik.Appearance.Font.FontFamily, 16f, FontStyle.Bold);
            var baslikOgesi = _yerlesim.AddItem(string.Empty, baslik);
            baslikOgesi.TextVisible = false;
            SabitYukseklik(baslikOgesi, 40);

            var altBaslik = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Text = "Devam etmek için giriş yapın." };
            altBaslik.Appearance.ForeColor = TemaRenkleri.Gri;   // soluk "devre dışı" rengi okunmuyordu
            var altBaslikOgesi = _yerlesim.AddItem(string.Empty, altBaslik);
            altBaslikOgesi.TextVisible = false;
            SabitYukseklik(altBaslikOgesi, 28);

            // --- Alanlar ---
            _kullaniciAdiKutusu.Properties.NullValuePrompt = "Kullanıcı adınız";
            _kullaniciAdiKutusu.Properties.MaxLength = 50;
            AlanEkle("Kullanıcı adı", _kullaniciAdiKutusu);
            _zorunlu.Ekle(_kullaniciAdiKutusu, "Kullanıcı adı boş bırakılamaz.");

            _sifreKutusu.Properties.NullValuePrompt = "Şifreniz";
            _sifreKutusu.Properties.UseSystemPasswordChar = true;
            _sifreKutusu.Properties.MaxLength = 100;
            AlanEkle("Şifre", _sifreKutusu);
            _zorunlu.Ekle(_sifreKutusu, "Şifre boş bırakılamaz.");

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
            _girisDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/business objects/bo_user.svg");
            _girisDugmesi.ImageOptions.SvgImageSize = new Size(18, 18);
            _girisDugmesi.Click += GirisDugmesi_Click;
            Stil.BirincilDugme(_girisDugmesi);   // asıl eylem vurgu renginde

            _cikisDugmesi.Text = "Çıkış";
            _cikisDugmesi.DialogResult = DialogResult.Cancel;

            var girisOgesi = _yerlesim.AddItem(string.Empty, _girisDugmesi);
            girisOgesi.TextVisible = false;
            SabitYukseklik(girisOgesi, 36);
            var cikisOgesi = new LayoutControlItem { Control = _cikisDugmesi, TextVisible = false };
            _yerlesim.Root.AddItem(cikisOgesi, girisOgesi, DevExpress.XtraLayout.Utils.InsertType.Right);
            SabitYukseklik(cikisOgesi, 36);

            BoslukEkle();
        }

        /// <summary>Esnek boşluk öğesi (en az yüksekliği yok; artan yükseklik boşluk öğeleri arasında paylaşılır).</summary>
        void BoslukEkle()
        {
            var bosluk = new EmptySpaceItem { SizeConstraintsType = SizeConstraintsType.Custom, MinSize = new Size(1, 1), MaxSize = new Size(0, 0) };
            _yerlesim.Root.AddItem(bosluk);
        }

        void AlanEkle(string baslik, Control kontrol)
        {
            var oge = _yerlesim.AddItem(baslik, kontrol);
            oge.TextLocation = DevExpress.Utils.Locations.Top;
        }

        static void SabitYukseklik(LayoutControlItem oge, int yukseklik)
        {
            // Değerler %100 ölçek içindir; DevExpress bunları ekran ölçeğine göre kendisi büyütür.
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(40, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);   // 0 = genişlikte sınır yok
        }

        // ---------------------------------------------------------------- Boyutlandırma

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Boyutlandir();
        }

        /// <summary>Form = sol panel + sağdaki yerleşim; yükseklik ikisinden hangisi daha çok yer istiyorsa ona göre.</summary>
        bool Boyutlandir() =>
            FormBoyutlandirma.Uygula(this, _yerlesim, MantiksalGenislik, _vitrin.Width, _vitrin.EnAzYukseklik(_vitrin.Width));

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (IsDisposed) return;   // Shown olayında kapatıldıysa (ör. otomatik testte) ölçülecek bir şey yok
            // Yerleşim ilk çizimden sonra kesinleşir; gerekirse bir kez daha düzelt ve ortala.
            if (Boyutlandir())
                CenterToScreen();
            _kullaniciAdiKutusu.Focus();
        }

        // ---------------------------------------------------------------- Giriş işlemi

        async void GirisDugmesi_Click(object? sender, EventArgs e)
        {
            _hataEtiketi.Text = string.Empty;
            if (!_zorunlu.Dogrula())
            {
                _hataEtiketi.Text = "Lütfen kullanıcı adınızı ve şifrenizi girin.";
                return;
            }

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
