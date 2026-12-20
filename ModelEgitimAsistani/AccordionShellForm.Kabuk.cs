using System.Drawing.Drawing2D;
using System.Reflection;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani
{
    /// <summary>
    /// Ana pencerenin "kabuk" parçaları (partial sınıfın bu dosyası):
    ///  - ÜST ÇUBUK (pencere başlığı): solda logo + Geri/İleri, sağda yuvarlak avatar + ad + rol (menü: Şifremi Değiştir, Çıkış Yap),
    ///  - EYLEM ŞERİDİ (Ribbon): yalnızca açık ekranın eylemleri (<see cref="IEkranEylemleri"/>); eylemi olmayan ekranda gizli,
    ///  - DURUM ÇUBUĞU (alt): yapay zekâ durumu + Yeniden Dene, veritabanı, sürüm,
    ///  - SOL MENÜ: tepede logo ve uygulama adı, daraltılabilir (yalnızca simgeler).
    /// </summary>
    public partial class AccordionShellForm
    {
        void KabuguHazirla()
        {
            BasligiGuncelle(navigationAccordion.SelectedElement?.Tag as MenuOgesi);
            Icon = SimgeOlustur();
            SeridiSadelestir();
            UstCubuguHazirla();
            DurumCubugunuHazirla();
            SolMenuyuHazirla();
            EkranEylemleriniGoster(SeciliEkran);
        }

        int Ol(int piksel) => LogicalToDeviceUnits(piksel);

        /// <summary>
        /// Üst çubuğun ortasında açık ekranın adı yazar ("Projeler"); görev çubuğunda "Projeler – Model Eğitim Asistanı" görünür.
        /// </summary>
        void BasligiGuncelle(MenuOgesi? oge)
        {
            // Sıra önemli: şeridin başlığı atanınca DevExpress form metnini de ona eşitler; görev çubuğu metni SONRA verilir.
            ribbonControl1.ApplicationCaption = oge?.Baslik ?? Logo.UygulamaAdi;            // üst çubuğun ortası
            ribbonControl1.ApplicationDocumentCaption = "";
            Text = oge is null ? Logo.UygulamaAdi : $"{oge.Baslik} – {Logo.UygulamaAdi}";   // görev çubuğu
        }

        /// <summary>Pencere ve görev çubuğu simgesi: logodan üretilir (9b'de .ico dosyası da eklenecek).</summary>
        static Icon SimgeOlustur()
        {
            using var resim = Logo.Resim(64);
            return Icon.FromHandle(resim.GetHicon());
        }

        // ================================================================ Eylem şeridi

        /// <summary>
        /// Şablondan kalan şerit öğeleri kaldırılır: "Dosya" sekmesi (uygulama düğmesi), sekme başlıkları, hızlı erişim çubuğu,
        /// daraltma düğmeleri. Geriye yalnızca ekranın eylem grupları kalır (tek satırlık sade görünüm).
        /// </summary>
        void SeridiSadelestir()
        {
            var r = ribbonControl1;
            r.RibbonStyle = RibbonControlStyle.OfficeUniversal;
            r.ShowApplicationButton = DefaultBoolean.False;
            r.ShowPageHeadersMode = ShowPageHeadersMode.Hide;
            r.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
            r.ShowExpandCollapseButton = DefaultBoolean.False;
            r.ShowDisplayOptionsMenuButton = DefaultBoolean.False;
            r.ShowMoreCommandsButton = DefaultBoolean.False;
            r.ShowToolbarCustomizeItem = false;
            r.ShowQatLocationSelector = false;
            r.AllowMinimizeRibbon = false;
            r.AllowMinimizeRibbonOnDoubleClick = false;
            r.ShowSearchItem = false;
            r.DrawGroupCaptions = DefaultBoolean.False;   // grup adları görünmez; gruplar ayraçla ayrılır
            r.ShowItemCaptionsInCaptionBar = true;
            r.RibbonCaptionAlignment = RibbonCaptionAlignment.Center;   // başlık ortada; Geri/İleri solda, profil sağda
        }

        /// <summary>Şu an açık ekranın kontrolü (henüz açılmadıysa null).</summary>
        Control? SeciliEkran => viewNavigationFrame.SelectedPage is NavigationPage s && s.Controls.Count > 0 ? s.Controls[0] : null;

        /// <summary>Şeritteki düğme ↔ eylem bağları (ekran değişince çözülür; eski ekranın olayları sızmasın).</summary>
        readonly List<(EkranEylemi Eylem, BarButtonItem Dugme, EventHandler Isleyici)> _seritBaglari = [];

        /// <summary>
        /// Şeridi açık ekranın eylemleriyle yeniden kurar. Ekran türü bilinmez; yalnızca <see cref="IEkranEylemleri"/> arayüzüne
        /// bakılır (POLİMORFİZM). Eylem yoksa (ör. Ana Sayfa) şerit gövdesi gizlenir, başlık çubuğu kalır.
        /// </summary>
        void EkranEylemleriniGoster(Control? ekran)
        {
            foreach (var (eylem, dugme, isleyici) in _seritBaglari)
            {
                eylem.Degisti -= isleyici;
                ribbonControl1.Items.Remove(dugme);
                dugme.Dispose();
            }
            _seritBaglari.Clear();

            var eylemler = (ekran as IEkranEylemleri)?.Eylemler ?? [];
            ribbonControl1.SuspendLayout();
            try
            {
                ribbonPageGenel.Groups.Clear();
                foreach (var grup in eylemler.GroupBy(e => e.Grup))
                {
                    var seritGrubu = new RibbonPageGroup(grup.Key) { AllowTextClipping = false, ShowCaptionButton = false };
                    foreach (var eylem in grup)
                    {
                        var dugme = new BarButtonItem(ribbonControl1.Manager, eylem.Baslik);
                        dugme.ImageOptions.SvgImage = Simgeler.Al(eylem.IkonYolu);
                        if (eylem.Ipucu is not null) dugme.SuperTip = Ipucu(eylem.Baslik, eylem.Ipucu);
                        var calisan = eylem;   // kapanış (closure) için yerel kopya
                        dugme.ItemClick += async (_, _) => await calisan.CalistirAsync();
                        EventHandler isleyici = (_, _) => DugmeyiEsle(calisan, dugme);
                        eylem.Degisti += isleyici;
                        DugmeyiEsle(eylem, dugme);
                        seritGrubu.ItemLinks.Add(dugme);
                        _seritBaglari.Add((eylem, dugme, isleyici));
                    }
                    ribbonPageGenel.Groups.Add(seritGrubu);
                }
            }
            finally
            {
                ribbonControl1.ResumeLayout(true);
            }
            SeritGovdesiniAyarla();
        }

        /// <summary>Düğmenin etkinliği ve görünürlüğü eylemi izler (eylem olayı arayüz iş parçacığından gelir).</summary>
        void DugmeyiEsle(EkranEylemi eylem, BarButtonItem dugme)
        {
            dugme.Enabled = eylem.Etkin;
            dugme.Visibility = eylem.Gorunur ? BarItemVisibility.Always : BarItemVisibility.Never;
            if (_seritBaglari.Count > 0) SeritGovdesiniAyarla();
        }

        /// <summary>Gösterilecek eylem yoksa şeridin gövdesi kapanır (yalnızca başlık çubuğu kalır).</summary>
        void SeritGovdesiniAyarla()
        {
            var eylemVar = _seritBaglari.Any(b => b.Eylem.Gorunur);
            ribbonPageGenel.Visible = eylemVar;
            ribbonControl1.Minimized = !eylemVar;
        }

        static SuperToolTip Ipucu(string baslik, string metin)
        {
            var ipucu = new SuperToolTip();
            ipucu.Items.AddTitle(baslik);
            ipucu.Items.Add(metin);
            return ipucu;
        }

        // ================================================================ Üst çubuk: avatar menüsü

        readonly BarButtonItem _profil = new() { AllowHtmlText = DefaultBoolean.True };

        /// <summary>
        /// Başlık çubuğunun sağına profil öğesi: yuvarlak avatar (baş harfler) + ad + rol. Tıklanınca açılan menüde
        /// Şifremi Değiştir ve Çıkış Yap bulunur. (Geri / İleri, <see cref="GezinmeyiHazirla"/> tarafından sola eklenir.)
        /// </summary>
        void UstCubuguHazirla()
        {
            var kullanici = Services.GetRequiredService<OturumBilgisi>().AktifKullanici;
            var ad = kullanici?.AdSoyad ?? "Oturum yok";
            var rol = kullanici?.Rol.GorunenAd() ?? "";

            var sifre = new BarButtonItem(ribbonControl1.Manager, "Şifremi Değiştir");
            sifre.ImageOptions.SvgImage = Simgeler.Al("svgimages/business objects/bo_security_permission.svg");
            sifre.ItemClick += (_, _) => SifreDegistirPenceresiAc();
            var cikis = new BarButtonItem(ribbonControl1.Manager, "Çıkış Yap");
            cikis.ImageOptions.SvgImage = Simgeler.Al("svgimages/outlook inspired/close.svg");
            cikis.ItemClick += (_, _) => CikisYap();

            var menu = new PopupMenu(components) { Ribbon = ribbonControl1 };
            menu.ItemLinks.Add(sifre);
            menu.ItemLinks.Add(cikis, beginGroup: true);

            _profil.Caption = $"<b>{KartYardimcisi.Html(ad)}</b>  ·  {KartYardimcisi.Html(rol)}";
            _profil.Hint = $"{ad} ({rol})";
            _profil.ImageOptions.Image = AvatarCiz(ad, Ol(24));
            _profil.ButtonStyle = BarButtonStyle.DropDown;
            _profil.ActAsDropDown = true;
            _profil.DropDownControl = menu;
            _profil.Alignment = BarItemLinkAlignment.Right;
            ribbonControl1.Items.AddRange(new BarItem[] { _profil, sifre, cikis });
            ribbonControl1.CaptionBarItemLinks.Add(_profil);
        }

        /// <summary>Ad soyaddan baş harfler: "Ayşe Yılmaz" → "AY", "admin" → "A" (Türkçe büyük harf).</summary>
        internal static string BasHarfler(string adSoyad)
        {
            var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var tr = new System.Globalization.CultureInfo("tr-TR");
            return parcalar.Length switch
            {
                0 => "?",
                1 => parcalar[0][..1].ToUpper(tr),
                _ => (parcalar[0][..1] + parcalar[^1][..1]).ToUpper(tr),
            };
        }

        /// <summary>
        /// Yuvarlak avatar resmi: beyaz daire, vurgu renginde baş harfler. Başlık çubuğu vurgu renginde olduğundan daire beyaz,
        /// harfler vurgu rengindedir (kontrast). Ekran ölçeğine göre (<paramref name="boyut"/> cihaz pikseli) çizilir; DevExpress'in
        /// SVG çizicisi yazı (text) öğesini desteklemediği için SVG değil, GDI+ ile çizilir.
        /// </summary>
        static Bitmap AvatarCiz(string adSoyad, int boyut)
        {
            var resim = new Bitmap(boyut, boyut);
            using var g = Graphics.FromImage(resim);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.FillEllipse(Brushes.White, 0, 0, boyut - 1, boyut - 1);
            using var yazi = new Font("Segoe UI", boyut * 0.40f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var firca = new SolidBrush(TemaRenkleri.Vurgu);
            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(BasHarfler(adSoyad), yazi, firca, new RectangleF(0, 0, boyut, boyut + 1), bicim);
            return resim;
        }

        // ================================================================ Durum çubuğu

        readonly RibbonStatusBar _durumCubugu = new();
        readonly BarStaticItem _yzDurum = new() { AllowHtmlText = DefaultBoolean.True };
        readonly BarButtonItem _yzYeniden = new() { Caption = "Yeniden Dene" };
        readonly BarStaticItem _vtDurum = new() { Alignment = BarItemLinkAlignment.Right };
        readonly BarStaticItem _surum = new() { Alignment = BarItemLinkAlignment.Right };
        OllamaIsitici? _isitici;

        /// <summary>
        /// Alt durum çubuğu: yapay zekâ modelinin durumu (Hazır / Yükleniyor / Ulaşılamadı; ayrıntı ipucunda) ve Yeniden Dene;
        /// sağda veritabanı dosyası ve uygulama sürümü.
        /// </summary>
        void DurumCubugunuHazirla()
        {
            _durumCubugu.Ribbon = ribbonControl1;
            _durumCubugu.Dock = DockStyle.Bottom;
            Controls.Add(_durumCubugu);
            StatusBar = _durumCubugu;

            _isitici = Services.GetRequiredService<OllamaIsitici>();
            _yzYeniden.ImageOptions.SvgImage = Simgeler.Al("svgimages/icon builder/actions_refresh.svg");
            _yzYeniden.PaintStyle = BarItemPaintStyle.CaptionGlyph;
            _yzYeniden.Hint = "Ollama'yı yeniden kontrol et (ör. WSL'de \"ollama serve\" sonradan başlatıldıysa)";
            _yzYeniden.ItemClick += (_, _) => _ = _isitici.IsitAsync();

            var yol = VeritabaniBaslatici.VeritabaniYolu;
            _vtDurum.Caption = $"Veritabanı: SQLite · {Path.GetFileName(yol)}";
            _vtDurum.Hint = yol;
            _vtDurum.ImageOptions.SvgImage = Simgeler.Al("svgimages/dashboards/newdatasource.svg");

            var surum = Assembly.GetExecutingAssembly().GetName().Version;
            _surum.Caption = surum is null ? "Sürüm -" : $"Sürüm {surum.Major}.{surum.Minor}.{surum.Build}";

            ribbonControl1.Items.AddRange(new BarItem[] { _yzDurum, _yzYeniden, _vtDurum, _surum });
            _durumCubugu.ItemLinks.Add(_yzDurum);
            _durumCubugu.ItemLinks.Add(_yzYeniden);
            _durumCubugu.ItemLinks.Add(_vtDurum);
            _durumCubugu.ItemLinks.Add(_surum, beginGroup: true);

            // Isıtıcı arka plan iş parçacığından haber verir; durum çubuğu yalnızca arayüz iş parçacığında güncellenir.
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
                IsinmaDurumu.ModelYok => (TemaRenkleri.Kirmizi, "Model indirilmemiş"),
                IsinmaDurumu.Erisilemedi => (TemaRenkleri.Kirmizi, "Ulaşılamadı"),
                _ => (TemaRenkleri.Kirmizi, "Hazırlanamadı"),
            };
            _yzDurum.Caption = $"<color={renk.R},{renk.G},{renk.B}>●</color> Yapay zekâ: {kisa}";
            _yzDurum.Hint = _isitici.Aciklama;   // ayrıntı fareyle üzerine gelince
            // Yeniden Dene yalnızca bir şey yapılabilecekken görünür (hazırken ya da kontrol sürerken gereksiz).
            _yzYeniden.Visibility = _isitici.Durum is IsinmaDurumu.Hazir or IsinmaDurumu.Kontrol or IsinmaDurumu.Yukleniyor
                ? BarItemVisibility.Never : BarItemVisibility.Always;
        }

        // ================================================================ Sol menü

        /// <summary>Menünün açık genişliği (mantıksal piksel). Her açılışta bu genişliğe dönülür.</summary>
        const int MenuGenisligi = 240;

        readonly Panel _solPanel = new() { BackColor = TemaRenkleri.MenuZemini };
        readonly MenuBasligi _menuBasligi = new();
        readonly ToolTipController _menuIpucu = new();

        /// <summary>
        /// Sol menünün tepesine logo + uygulama adı konur; menü daraltılabilir (yalnızca simgeler, ad ipucunda).
        /// Menü ve başlık bir panelde durur; panelin genişliği menüyü izler (daraltınca panel de daralır).
        /// </summary>
        void SolMenuyuHazirla()
        {
            var menu = navigationAccordion;
            var sira = Controls.GetChildIndex(menu);
            SuspendLayout();
            Controls.Remove(menu);
            _solPanel.Dock = DockStyle.Left;
            menu.Dock = DockStyle.Left;
            _menuBasligi.Dock = DockStyle.Top;
            _menuBasligi.Height = Ol(64);
            _solPanel.Controls.Add(menu);
            _solPanel.Controls.Add(_menuBasligi);   // en son eklenen önce yerleşir: başlık tepede, tam genişlikte
            Controls.Add(_solPanel);
            Controls.SetChildIndex(_solPanel, sira);
            // Sol panel pencerenin EN TEPESİNE kadar uzanır (başlık çubuğunun solu menünün başlığıdır); şerit ve başlık
            // yalnızca içerik alanının üstündedir. Böylece şerit açılıp kapanınca menü yerinden oynamaz.
            NavigationControl = _solPanel;
            NavigationControlLayoutMode = RibbonFormNavigationControlLayoutMode.StretchToTop;
            ResumeLayout(true);

            menu.OptionsMinimizing.AllowMinimizing = true;
            menu.OptionsMinimizing.NormalWidth = Ol(MenuGenisligi);
            menu.Width = Ol(MenuGenisligi);
            _solPanel.Width = menu.Width;
            menu.SizeChanged += (_, _) => _solPanel.Width = menu.Width;
            menu.StateChanged += (_, _) =>
            {
                var daraltilmis = menu.OptionsMinimizing.State == AccordionControlState.Minimized;
                _menuBasligi.Daraltilmis = daraltilmis;
                var secili = menu.SelectedElement?.Tag as MenuOgesi;
                MenuElemanlariniKur(duz: daraltilmis);   // daraltılmışken gruplar yok: yalnızca simgeler
                if (secili is not null) MenudeSec(secili); // aynı ekran: geçmişe yeni kayıt düşmez
                // DevExpress açarken genişliği ekran ölçeğiyle bir kez daha büyütüyordu (%125'te 240 → 300 → ...):
                // açık genişlik her seferinde aynı değere sabitlenir.
                if (!daraltilmis)
                {
                    menu.OptionsMinimizing.NormalWidth = Ol(MenuGenisligi);
                    menu.Width = Ol(MenuGenisligi);
                }
            };

            MenuGorunumunuHazirla(menu);

            // Daraltılmış menüde simgenin üzerine gelince ekranın adı ipucu olarak çıkar.
            menu.ToolTipController = _menuIpucu;
            _menuIpucu.GetActiveObjectInfo += (_, e) =>
            {
                if (e.SelectedControl != menu || MenuIpucu(e.ControlMousePosition) is not { } metin) return;
                e.Info = new ToolTipControlInfo(metin, metin) { ToolTipLocation = ToolTipLocation.RightCenter };
            };

            // Logo alanı üst çubukla aynı yükseklikte: logo ile başlık çubuğu aynı hizada, arada boşluk/kopukluk yok.
            ribbonControl1.SizeChanged += (_, _) => MenuBasligiYuksekliginiEsle();
            Shown += (_, _) => MenuBasligiYuksekliginiEsle();
            _menuBasligi.Tiklandi += (_, _) => menu.OptionsMinimizing.State =
                menu.OptionsMinimizing.State == AccordionControlState.Minimized ? AccordionControlState.Normal : AccordionControlState.Minimized;
        }
    }

    /// <summary>
    /// Sol menünün tepesindeki başlık: lacivert zeminde logo + uygulama adı (daraltılmışken yalnızca logo). Kendi çizilir.
    /// Tıklanınca menüyü daraltır / genişletir.
    /// </summary>
    sealed class MenuBasligi : Control
    {
        bool _daraltilmis;

        public MenuBasligi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                     | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            BackColor = TemaRenkleri.MenuZemini;
            new ToolTip().SetToolTip(this, "Menüyü daralt / genişlet");
            Click += (_, _) => Tiklandi?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? Tiklandi;

        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Daraltilmis
        {
            get => _daraltilmis;
            set { if (_daraltilmis == value) return; _daraltilmis = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var logoBoyut = LogicalToDeviceUnits(32);
            var y = (Height - logoBoyut) / 2;
            var x = _daraltilmis ? (Width - logoBoyut) / 2 : LogicalToDeviceUnits(16);
            using (var logo = Logo.Resim(logoBoyut))
                g.DrawImage(logo, x, y, logoBoyut, logoBoyut);
            if (_daraltilmis) return;

            var metinX = x + logoBoyut + LogicalToDeviceUnits(10);
            var alan = new Rectangle(metinX, 0, Math.Max(0, Width - metinX - LogicalToDeviceUnits(8)), Height);
            using var yazi = new Font("Segoe UI Semibold", 11f);
            TextRenderer.DrawText(g, Logo.UygulamaAdi, yazi, alan, Color.White,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
