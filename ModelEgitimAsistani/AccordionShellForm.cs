using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraBars.Navigation;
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
    public partial class AccordionShellForm : DevExpress.XtraBars.Ribbon.RibbonForm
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
            viewNavigationFrame.SelectedPage = (NavigationPage)viewNavigationFrame.Pages.First(p => Equals(p.Tag, oge));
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
        void OnCikisYapClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var cevap = XtraMessageBox.Show(this, "Oturumu kapatmak istiyor musunuz?", "Çıkış",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;

            Services.GetRequiredService<OturumBilgisi>().OturumKapat();
            Close();
        }
    }
}
