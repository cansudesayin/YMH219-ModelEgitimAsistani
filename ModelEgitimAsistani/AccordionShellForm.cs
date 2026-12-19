using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using Microsoft.Extensions.DependencyInjection;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani
{
    /// <summary>
    /// Ana pencere (kabuk). Solda Accordion menü, sağda seçilen ekranı gösteren NavigationFrame bulunur.
    /// Menü öğeleri <see cref="MenuTanimlari"/> listesinden kodla oluşturulur.
    /// </summary>
    public partial class AccordionShellForm : DevExpress.XtraBars.Ribbon.RibbonForm, IEkranGezgini
    {
        // Tasarımcı (Visual Studio Designer) parametresiz yapıcıya ihtiyaç duyar.
        AccordionShellForm()
        {
            InitializeComponent();
        }

        public AccordionShellForm(IServiceProvider serviceProvider) : this()
        {
            Services = serviceProvider;

            // Başlık çubuğunda oturum açan kullanıcı görünsün.
            var kullanici = serviceProvider.GetRequiredService<OturumBilgisi>().AktifKullanici;
            if (kullanici is not null)
                Text = $"{Text} — {kullanici.AdSoyad}";

            MenuyuOlustur();
            OturumGrubunuHazirla();
            YapayZekaGrubunuHazirla();
            GezinmeyiHazirla();
            FormClosing += KapanirkenEgitimleriDurdur;
        }

        bool _egitimlerDurduruldu;

        /// <summary>
        /// Pencere kapanırken (X ya da Çıkış Yap) arka planda süren simülasyon varsa kullanıcıya sorulur; onaylarsa
        /// eğitimler durdurulur ("Bekliyor"a döner), sonra pencere kapanır.
        /// </summary>
        async void KapanirkenEgitimleriDurdur(object? sender, FormClosingEventArgs e)
        {
            if (_egitimlerDurduruldu || !Services.GetRequiredService<Egitim.EgitimYoneticisi>().HerhangiBiriCalisiyor)
                return;

            e.Cancel = true;   // önce sor; await'ten sonra kapanmayı kendimiz yeniden başlatırız
            if (await CalisanEgitimleriDurdurAsync())
                Close();
        }

        /// <summary>
        /// Çalışan eğitim yoksa hemen true. Varsa kullanıcıya sorar; onaylarsa hepsini durdurup true, vazgeçerse false döner.
        /// (Durdurma, oturum hâlâ açıkken yapılmalı: durum geçişi yetki denetiminden geçer.)
        /// </summary>
        async Task<bool> CalisanEgitimleriDurdurAsync()
        {
            var yonetici = Services.GetRequiredService<Egitim.EgitimYoneticisi>();
            if (_egitimlerDurduruldu || !yonetici.HerhangiBiriCalisiyor)
                return true;

            var cevap = XtraMessageBox.Show(this,
                $"{yonetici.CalisanSayisi} eğitim simülasyonu çalışıyor. Devam ederseniz durdurulur ve baştan başlatmanız gerekir.\n\n" +
                "Yine de devam edilsin mi?",
                "Çalışan eğitim var", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (cevap != DialogResult.Yes)
                return false;

            await yonetici.HepsiniDurdurAsync();
            _egitimlerDurduruldu = true;
            return true;
        }

        public IServiceProvider Services { get; private set; } = null!;

        /// <summary>
        /// Her menü öğesi için bir Accordion elemanı ve ona bağlı bir NavigationPage oluşturur.
        /// İkisinin Tag alanına aynı <see cref="MenuOgesi"/> nesnesi konur; seçimde eşleştirme bununla yapılır.
        /// </summary>
        void MenuyuOlustur()
        {
            // Yönetici olmayan kullanıcıya yalnızca yöneticilere ayrılmış öğeler gösterilmez.
            var yoneticiMi = Services.GetRequiredService<OturumBilgisi>().YoneticiMi;
            var gorunenOgeler = MenuTanimlari.Tumu.Where(m => !m.YalnizcaYonetici || yoneticiMi);

            navigationAccordion.BeginUpdate();
            try
            {
                foreach (var grup in gorunenOgeler.GroupBy(m => m.Grup))
                {
                    var grupElemani = new AccordionControlElement(ElementStyle.Group)
                    {
                        Text = grup.Key,
                        Expanded = true,
                    };
                    navigationAccordion.Elements.Add(grupElemani);

                    foreach (var oge in grup)
                    {
                        var eleman = new AccordionControlElement(ElementStyle.Item)
                        {
                            Text = oge.Baslik,
                            Tag = oge,
                        };
                        eleman.ImageOptions.SvgImage = Simgeler.Al(oge.IkonYolu);
                        eleman.ImageOptions.SvgImageSize = new Size(20, 20);
                        grupElemani.Elements.Add(eleman);

                        var sayfa = new NavigationPage { Caption = oge.Baslik, Tag = oge };
                        viewNavigationFrame.Pages.Add(sayfa);
                    }
                }
            }
            finally
            {
                navigationAccordion.EndUpdate();
            }

            navigationAccordion.SelectElement(navigationAccordion.Elements[0].Elements[0]);
        }

        void OnSelectedAccordionElementChanged(object sender, SelectedElementChangedEventArgs e)
        {
            if (e.Element?.Tag is not MenuOgesi oge)
                return;
            GecmiseEkle(oge);
            viewNavigationFrame.SelectedPage = (NavigationPage)viewNavigationFrame.Pages.First(p => Equals(p.Tag, oge));
        }

        /// <summary>
        /// <see cref="IEkranGezgini"/>: menüde ekranı seçer (ör. ana sayfadaki karta tıklanınca). Menü seçimi değişince
        /// sayfa da değişir; böylece menü ile ekran her zaman uyumlu kalır.
        /// </summary>
        public bool EkranaGit(Type gorunumTipi)
        {
            var eleman = navigationAccordion.Elements.SelectMany(g => g.Elements)
                .FirstOrDefault(x => x.Tag is MenuOgesi m && m.GorunumTipi == gorunumTipi);
            if (eleman is null) return false;   // menüde yok (ör. yetki)
            navigationAccordion.SelectElement(eleman);
            return true;
        }

        /// <summary>
        /// Bir sayfa ilk kez açıldığında içeriği (ekran) burada üretilir (lazy loading).
        /// Ekran DI konteynerinden alınır; böylece ihtiyaç duyduğu servisler yapıcısına otomatik verilir.
        /// </summary>
        void OnNavigationFrameQueryControl(object sender, QueryControlEventArgs e)
        {
            if (((NavigationPage)e.Page).Tag is not MenuOgesi oge)
                return;
            e.Control = oge.GorunumTipi is null
                ? new YapimAsamasindaView(oge.Baslik)
                : (Control)Services.GetRequiredService(oge.GorunumTipi);
        }

        /// <summary>Şerit (ribbon) üzerindeki oturum bilgisi ve "Çıkış Yap" düğmesini hazırlar.</summary>
        void OturumGrubunuHazirla()
        {
            var kullanici = Services.GetRequiredService<OturumBilgisi>().AktifKullanici;
            bsiKullanici.Caption = kullanici is null ? "Oturum yok" : $"{kullanici.AdSoyad} ({kullanici.Rol.GorunenAd()})";
            bsiKullanici.ImageOptions.SvgImage = Simgeler.Al("svgimages/business objects/bo_user.svg");
            bbiCikis.ImageOptions.SvgImage = Simgeler.Al("svgimages/outlook inspired/close.svg");
            bbiSifreDegistir.ImageOptions.SvgImage = Simgeler.Al("svgimages/business objects/bo_security_permission.svg");
        }

        // ------------------------------------------------------------ Yapay zekâ durumu

        readonly BarStaticItem _yzDurum = new() { AllowHtmlText = DefaultBoolean.True };
        readonly BarButtonItem _yzYeniden = new() { Caption = "Yeniden Dene" };
        OllamaIsitici? _isitici;

        /// <summary>
        /// Şeride "Yapay Zekâ" grubu ekler: modelin arka planda ısınma durumu (Hazır / Yükleniyor / Ulaşılamadı) canlı görünür.
        /// "Yeniden Dene" Ollama'yı tekrar kontrol eder (ör. WSL'de ollama serve sonradan başlatıldıysa).
        /// </summary>
        void YapayZekaGrubunuHazirla()
        {
            _isitici = Services.GetRequiredService<OllamaIsitici>();
            _yzYeniden.ImageOptions.SvgImage = Simgeler.Al("svgimages/icon builder/actions_refresh.svg");
            _yzYeniden.ItemClick += (_, _) => _ = _isitici.IsitAsync();
            ribbonControl1.Items.AddRange(new BarItem[] { _yzDurum, _yzYeniden });

            var grup = new RibbonPageGroup("Yapay Zekâ") { AllowTextClipping = false };
            grup.ItemLinks.Add(_yzDurum);
            grup.ItemLinks.Add(_yzYeniden);
            ribbonPageGenel.Groups.Add(grup);

            // Isıtıcı arka plan iş parçacığından haber verir; şerit yalnızca arayüz iş parçacığında güncellenir.
            _isitici.DurumDegisti += IsiticiDurumuDegisti;
            FormClosed += (_, _) => _isitici.DurumDegisti -= IsiticiDurumuDegisti;
            YapayZekaDurumunuGoster();
        }

        void IsiticiDurumuDegisti(object? sender, EventArgs e)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(YapayZekaDurumunuGoster);
        }

        void YapayZekaDurumunuGoster()
        {
            if (_isitici is null) return;
            var (renk, kisa) = _isitici.Durum switch
            {
                IsinmaDurumu.Hazir => (TemaRenkleri.Yesil, $"Hazır ({_isitici.Model})"),
                IsinmaDurumu.Yukleniyor => (TemaRenkleri.Turuncu, "Model yükleniyor…"),
                IsinmaDurumu.Kontrol => (TemaRenkleri.Turuncu, "Kontrol ediliyor…"),
                IsinmaDurumu.Baslamadi => (TemaRenkleri.Gri, "Bekleniyor"),
                IsinmaDurumu.ModelYok => (TemaRenkleri.Gri, "Model indirilmemiş"),
                IsinmaDurumu.Erisilemedi => (TemaRenkleri.Gri, "Ollama'ya ulaşılamadı"),
                _ => (TemaRenkleri.Gri, "Hazırlanamadı"),
            };
            _yzDurum.Caption = $"<color={renk.R},{renk.G},{renk.B}>●</color> Yapay zekâ: {kisa}";
            _yzDurum.Hint = _isitici.Aciklama;   // ayrıntı fareyle üzerine gelince
            _yzYeniden.Enabled = _isitici.Durum is not (IsinmaDurumu.Kontrol or IsinmaDurumu.Yukleniyor);
        }

        /// <summary>Şerit düğmesi: oturum açan kullanıcının kendi şifresini değiştirmesi.</summary>
        void OnSifreDegistirClick(object? sender, DevExpress.XtraBars.ItemClickEventArgs e) => SifreDegistirPenceresiAc();

        void SifreDegistirPenceresiAc()
        {
            using var pencere = new SifreDegistirFormu(
                Services.GetRequiredService<KullaniciServisi>(), Services.GetRequiredService<OturumBilgisi>());
            if (pencere.ShowDialog(this) == DialogResult.OK)
                XtraMessageBox.Show(this, "Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.",
                    "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Pencere ilk açıldığında: hâlâ varsayılan şifreyi (admin123) kullanan kullanıcıyı uyarır
        /// ve şifresini hemen değiştirmeyi önerir.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            var kullanici = Services.GetRequiredService<OturumBilgisi>().AktifKullanici;
            if (kullanici is null || !kullanici.SifreDogruMu(VeritabaniBaslatici.VarsayilanYoneticiSifresi))
                return;

            var cevap = XtraMessageBox.Show(this,
                $"Varsayılan şifreyi ({VeritabaniBaslatici.VarsayilanYoneticiSifresi}) kullanıyorsunuz. " +
                "Güvenliğiniz için şifrenizi değiştirmeniz önerilir.\n\nŞimdi değiştirmek ister misiniz?",
                "Güvenlik Uyarısı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (cevap == DialogResult.Yes)
                SifreDegistirPenceresiAc();
        }

        /// <summary>Oturumu kapatır ve pencereyi kapatır; Program.cs bunu görüp giriş ekranını yeniden açar.</summary>
        async void OnCikisYapClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var cevap = XtraMessageBox.Show(this, "Oturumu kapatmak istiyor musunuz?", "Çıkış",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;
            if (!await CalisanEgitimleriDurdurAsync()) return;   // oturum kapanmadan ÖNCE (yetki için)

            Services.GetRequiredService<OturumBilgisi>().OturumKapat();
            Close();
        }
    }
}
