using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraBars.Helpers;
using DevExpress.XtraBars.Navigation;
using Microsoft.Extensions.DependencyInjection;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views;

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
            InitAccentColors();
        }

        public IServiceProvider Services { get; private set; } = null!;

        /// <summary>
        /// Her menü öğesi için bir Accordion elemanı ve ona bağlı bir NavigationPage oluşturur.
        /// İkisinin Tag alanına aynı <see cref="MenuOgesi"/> nesnesi konur; seçimde eşleştirme bununla yapılır.
        /// </summary>
        void MenuyuOlustur()
        {
            navigationAccordion.BeginUpdate();
            try
            {
                foreach (var grup in MenuTanimlari.Tumu.GroupBy(m => m.Grup))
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
                        eleman.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage(oge.IkonYolu);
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

        void InitAccentColors()
        {
            SkinHelper.InitTrackWindowsAppMode(bciTrackWindowsAppMode);
            bciTrackWindowsAppMode.SuperTip = BaslikliIpucu("Bu ayar WXI, Basic ve Bezier temalarında kullanılabilir.");
            SkinHelper.InitResetToOriginalPalette(bciOriginalPalette);
            SkinHelper.InitTrackWindowsAccentColor(bciTrackWindowsAccentColor);
            SkinHelper.InitCustomAccentColor(Ribbon.Manager, bbiCustomColors);
            bbiCustomColors.SuperTip = BaslikliIpucu("Özel vurgu rengi.");
            SkinHelper.InitCustomAccentColor2(Ribbon.Manager, bbiCustomColors2);
            bbiCustomColors2.SuperTip = BaslikliIpucu("Özel vurgu rengi 2.");
        }

        static SuperToolTip BaslikliIpucu(string metin)
        {
            var ipucu = new SuperToolTip();
            ipucu.Items.Add(metin);
            ipucu.Items[0].Appearance.FontStyleDelta = FontStyle.Bold;
            return ipucu;
        }
    }
}
