using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani
{
    /// <summary>
    /// Ana pencerenin GEZİNME kısmı (partial sınıf: aynı sınıfın ikinci dosyası).
    /// Tarayıcıdaki gibi Geri / İleri: şeritteki düğmeler, Alt+Sol / Alt+Sağ ok, farenin geri/ileri tuşları,
    /// klavyedeki tarayıcı tuşları ve dokunmatik yüzeyde (touchpad) iki parmakla yatay kaydırma.
    /// Geçmişi <see cref="GezinmeGecmisi{T}"/> tutar; burada yalnızca girdiler ona bağlanır.
    /// <see cref="IMessageFilter"/> arayüzü: fare mesajları hangi alt kontrolün üzerinde olursa olsun yakalanır.
    /// </summary>
    public partial class AccordionShellForm : IMessageFilter
    {
        readonly GezinmeGecmisi<MenuOgesi> _gecmis = new();
        readonly BarButtonItem _geriDugmesi = new() { Caption = "" };   // yalnızca ok; ad ipucunda (Hint)
        readonly BarButtonItem _ileriDugmesi = new() { Caption = "" };

        /// <summary>Geçmişten gidilirken menü seçimi geçmişe YENİDEN eklenmesin diye.</summary>
        bool _gecmistenGeziliyor;

        /// <summary>Pencerenin en küçük boyutu (mantıksal piksel; ekran ölçeğine göre büyütülür).</summary>
        static readonly Size EnKucukBoyut = new(1000, 660);

        void GezinmeyiHazirla()
        {
            MinimumSize = new Size(LogicalToDeviceUnits(EnKucukBoyut.Width), LogicalToDeviceUnits(EnKucukBoyut.Height));

            _geriDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/navigation/backward.svg");
            _ileriDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/navigation/forward.svg");
            _geriDugmesi.Alignment = _ileriDugmesi.Alignment = BarItemLinkAlignment.Left;
            _geriDugmesi.PaintStyle = _ileriDugmesi.PaintStyle = BarItemPaintStyle.Standard;   // yalnızca ok; ad ipucunda
            _geriDugmesi.ItemClick += (_, _) => GeriGit();
            _ileriDugmesi.ItemClick += (_, _) => IleriGit();
            ribbonControl1.Items.AddRange(new BarItem[] { _geriDugmesi, _ileriDugmesi });

            // Geri / İleri başlık çubuğunun solunda (logonun yanında), yalnızca simge olarak durur.
            ribbonControl1.CaptionBarItemLinks.Insert(0, _ileriDugmesi);
            ribbonControl1.CaptionBarItemLinks.Insert(0, _geriDugmesi);

            _gecmis.Degisti += (_, _) => DugmeleriGuncelle();
            DugmeleriGuncelle();

            Application.AddMessageFilter(this);
            FormClosed += (_, _) => Application.RemoveMessageFilter(this);
        }

        /// <summary>Menüde bir öğe seçilince çağrılır (menü tıklaması, kart, çift tıklama — hepsi menü seçimine dönüşür).</summary>
        void GecmiseEkle(MenuOgesi oge)
        {
            if (!_gecmistenGeziliyor) _gecmis.Git(oge);
        }

        /// <summary>Bir önceki ekrana döner. Geçmiş boşsa false.</summary>
        public bool GeriGit() => GecmistenGit(_gecmis.Geri());

        /// <summary>"Geri" ile ayrılınan ekrana yeniden gider. Gidilecek yer yoksa false.</summary>
        public bool IleriGit() => GecmistenGit(_gecmis.Ileri());

        /// <summary>Şu anki gezinme geçmişi (salt okunur erişim; test ve durum çubuğu için).</summary>
        public GezinmeGecmisi<MenuOgesi> Gecmis => _gecmis;

        bool GecmistenGit(MenuOgesi? oge)
        {
            if (oge is null) return false;
            var eleman = navigationAccordion.GetElements().FirstOrDefault(x => Equals(x.Tag, oge));
            if (eleman is null) return false;
            _gecmistenGeziliyor = true;
            try { navigationAccordion.SelectElement(eleman); }
            finally { _gecmistenGeziliyor = false; }
            return true;
        }

        void DugmeleriGuncelle()
        {
            _geriDugmesi.Enabled = _gecmis.GeriGidilebilir;
            _ileriDugmesi.Enabled = _gecmis.IleriGidilebilir;
            _geriDugmesi.Hint = _gecmis.OncekiOge is { } o ? $"Geri: {o.Baslik} (Alt+Sol ok)" : "Geri (Alt+Sol ok)";
            _ileriDugmesi.Hint = _gecmis.SonrakiOge is { } s ? $"İleri: {s.Baslik} (Alt+Sağ ok)" : "İleri (Alt+Sağ ok)";
        }

        // ------------------------------------------------------------ klavye

        /// <summary>Alt+Sol / Alt+Sağ ok: hangi kontrolde odak olursa olsun (form tuşu önce görür).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Alt | Keys.Left: GeriGit(); return true;
                case Keys.Alt | Keys.Right: IleriGit(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------ fare ve dokunmatik yüzey

        const int WM_XBUTTONDOWN = 0x020B, WM_XBUTTONUP = 0x020C, WM_MOUSEHWHEEL = 0x020E, WM_APPCOMMAND = 0x0319;
        const int XBUTTON1 = 1, XBUTTON2 = 2;                                   // fare yan tuşları: geri / ileri
        const int APPCOMMAND_BROWSER_BACKWARD = 1, APPCOMMAND_BROWSER_FORWARD = 2;

        /// <summary>Yatay kaydırma bu kadar birikince (1 çentik = 120) bir gezinme yapılır.</summary>
        const int KaydirmaEsigi = 360;

        /// <summary>Bu süre yatay kaydırma gelmezse hareket bitmiş sayılır.</summary>
        static readonly TimeSpan HareketAraligi = TimeSpan.FromMilliseconds(350);

        int _yatayBirikim;
        DateTime _sonYatayKaydirma;
        bool _hareketKullanildi;   // bir kaydırma hareketi en fazla BİR kez gezinir

        /// <summary>
        /// Uygulamanın mesaj kuyruğundaki her mesaj önce buraya gelir. Yalnızca BU pencerenin içindeki kontrollere
        /// giden fare yan tuşu ve yatay kaydırma mesajlarıyla ilgilenir; geri kalanını olduğu gibi geçirir.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is not (WM_XBUTTONDOWN or WM_XBUTTONUP or WM_MOUSEHWHEEL)) return false;
            if (Control.FromChildHandle(m.HWnd)?.TopLevelControl != this) return false;

            var ust = (int)((long)m.WParam >> 16);   // HIWORD(wParam)
            switch (m.Msg)
            {
                case WM_XBUTTONDOWN:
                    return true;   // basışı yut: yalnızca bırakınca gezin (çift işlem olmasın)
                case WM_XBUTTONUP:
                    if ((ust & 0xFFFF) == XBUTTON1) GeriGit();
                    else if ((ust & 0xFFFF) == XBUTTON2) IleriGit();
                    return true;
                default:
                    YatayKaydirma((short)ust);
                    return false;  // yatay kaydırabilen bir kontrol varsa o da kaydırsın
            }
        }

        /// <summary>
        /// Dokunmatik yüzeyde iki parmakla yatay kaydırma çok sayıda küçük WM_MOUSEHWHEEL mesajı üretir.
        /// Değerler biriktirilir; eşik aşılınca tarayıcıdaki gibi gezinilir: parmaklar SAĞA → geri, SOLA → ileri
        /// (Windows sağa kaydırmayı pozitif bildirir; parmaklar sağa gidince içerik sola kayar → negatif).
        /// </summary>
        void YatayKaydirma(int miktar)
        {
            var simdi = DateTime.UtcNow;
            if (simdi - _sonYatayKaydirma > HareketAraligi)
            {
                _yatayBirikim = 0;
                _hareketKullanildi = false;
            }
            _sonYatayKaydirma = simdi;
            if (_hareketKullanildi) return;

            _yatayBirikim += miktar;
            if (Math.Abs(_yatayBirikim) < KaydirmaEsigi) return;
            _hareketKullanildi = true;
            if (_yatayBirikim < 0) GeriGit(); else IleriGit();
        }

        /// <summary>Klavyedeki "tarayıcı geri/ileri" tuşları ve bazı farelerin sürücüleri WM_APPCOMMAND gönderir.</summary>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_APPCOMMAND)
            {
                var komut = (int)(((long)m.LParam >> 16) & 0x0FFF);
                if (komut is APPCOMMAND_BROWSER_BACKWARD or APPCOMMAND_BROWSER_FORWARD)
                {
                    if (komut == APPCOMMAND_BROWSER_BACKWARD) GeriGit(); else IleriGit();
                    m.Result = 1;   // "işlendi": Windows mesajı üst pencerelere iletmez
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }
}
