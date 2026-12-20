using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Uygulamanın ORTAK görünüm kuralları tek yerde: gölgeli yuvarlak kart çizimi, kart boşlukları, birincil (vurgu renkli) düğme,
    /// tablo başlık satırı, form kenar boşlukları, simgeyi beyaza boyama. Ana Sayfa, liste ekranları ve formlar hep bunu kullanır;
    /// böylece her yerde aynı ölçü ve görünüm olur (bir değer burada değişince her ekran birlikte değişir).
    /// Renkler <see cref="TemaRenkleri"/>'nden gelir.
    /// </summary>
    public static class Stil
    {
        /// <summary>Kart köşe yarıçapı (mantıksal piksel).</summary>
        public const int KartYaricapi = 10;

        /// <summary>Kartlar ve paneller arasındaki boşluk (mantıksal piksel).</summary>
        public const int Bosluk = 16;

        /// <summary>Gölge için kartın çevresinde bırakılan pay (mantıksal piksel): yanlarda ve üstte az, altta çok (ışık yukarıdan).</summary>
        public static readonly Padding GolgePayi = new(4, 2, 4, 6);

        /// <summary>Formların (ekle/düzenle, analiz sonucu, öneri kartı, eğitim ekranı) kenar boşluğu: hepsinde aynı.</summary>
        public static DevExpress.XtraLayout.Utils.Padding FormKenari => new(20, 20, 16, 12);

        /// <summary>Kartın gölge payı düşülmüş iç dikdörtgeni.</summary>
        public static Rectangle KartAlani(Rectangle dis, Func<int, int> px) =>
            new(dis.X + px(GolgePayi.Left), dis.Y + px(GolgePayi.Top),
                dis.Width - px(GolgePayi.Horizontal) - 1, dis.Height - px(GolgePayi.Vertical) - 1);

        /// <summary>Yuvarlak köşeli dikdörtgen yolu.</summary>
        public static GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
        {
            var d = Math.Max(2, Math.Min(yaricap * 2, Math.Min(r.Width, r.Height)));
            var yol = new GraphicsPath();
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        /// <summary>
        /// Hafif gölgeli, yuvarlak köşeli beyaz kart çizer ve kartın iç dikdörtgenini döndürür.
        /// Gölge, aşağı kaydırılmış, giderek büyüyen ve soluklaşan birkaç yarı saydam katmandan oluşur (yumuşak kenar).
        /// <paramref name="vurgulu"/> true ise (fare üzerinde) gölge biraz koyulaşır ve kenarlık vurgu rengine döner.
        /// </summary>
        public static Rectangle KartCiz(Graphics g, Rectangle dis, Func<int, int> px, bool vurgulu = false)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var kart = KartAlani(dis, px);
            var r = px(KartYaricapi);
            var katman = Math.Max(3, px(4));
            for (var i = katman; i >= 1; i--)
            {
                var golge = kart;
                golge.Inflate(i, i);
                golge.Offset(0, px(2));
                var saydamlik = (vurgulu ? 16 : 9) * (katman - i + 1) / katman;
                using var yol = YuvarlakYol(golge, r + i);
                using var firca = new SolidBrush(Color.FromArgb(saydamlik, 15, 23, 42));
                g.FillPath(firca, yol);
            }
            using (var yol = YuvarlakYol(kart, r))
            {
                using (var zemin = new SolidBrush(TemaRenkleri.KartZemini)) g.FillPath(zemin, yol);
                using var kalem = new Pen(vurgulu ? TemaRenkleri.Vurgu : TemaRenkleri.Kenarlik, 1);
                g.DrawPath(kalem, yol);
            }
            return kart;
        }

        /// <summary>
        /// Simge resmini BEYAZA boyar (saydamlık korunur): renkli DevExpress simgeleri renkli daire ya da koyu menü üzerinde
        /// beyaz görünsün diye. Renk matrisi her pikselin R, G, B'sini 1'e (beyaz) çeker.
        /// </summary>
        public static Bitmap BeyazaBoya(Image kaynak, float opaklik = 1f)
        {
            var sonuc = new Bitmap(kaynak.Width, kaynak.Height);
            using var g = Graphics.FromImage(sonuc);
            var matris = new ColorMatrix(
            [
                [0, 0, 0, 0, 0],
                [0, 0, 0, 0, 0],
                [0, 0, 0, 0, 0],
                [0, 0, 0, opaklik, 0],
                [1, 1, 1, 0, 1],
            ]);
            using var ozellik = new ImageAttributes();
            ozellik.SetColorMatrix(matris);
            g.DrawImage(kaynak, new Rectangle(0, 0, kaynak.Width, kaynak.Height), 0, 0, kaynak.Width, kaynak.Height, GraphicsUnit.Pixel, ozellik);
            return sonuc;
        }

        /// <summary>Birincil (asıl) eylem düğmesi: vurgu renginde zemin, beyaz yazı (ör. Kaydet, Başlat, Giriş Yap).</summary>
        public static void BirincilDugme(SimpleButton dugme)
        {
            dugme.Appearance.BackColor = DXSkinColors.FillColors.Primary;   // DevExpress kontrolü sembolik rengi kendisi çözer
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Font = new Font(AppearanceObject.DefaultFont, FontStyle.Bold);
            dugme.Appearance.Options.UseBackColor = dugme.Appearance.Options.UseForeColor = dugme.Appearance.Options.UseFont = true;
            // Simge de beyaz olsun (koyu simge mavi zeminde kayboluyordu): SVG ekran ölçeğinde çizilip beyaza boyanır.
            if (dugme.ImageOptions.SvgImage is { } svg)
            {
                var mantiksal = dugme.ImageOptions.SvgImageSize.IsEmpty ? new Size(16, 16) : dugme.ImageOptions.SvgImageSize;
                var boyut = dugme.LogicalToDeviceUnits(mantiksal.Width);
                using var renkli = svg.Render(null, boyut / Math.Max(1.0, svg.Width));
                dugme.ImageOptions.SvgImage = null;
                dugme.ImageOptions.Image = BeyazaBoya(renkli);
            }
        }

        /// <summary>
        /// Tablo görünümü: başlık satırı gri; dikey çizgi ve kenarlık yok (tablo zaten bir kartın içinde).
        /// Liste ekranları, raporlar ve ana sayfadaki son işlemler aynı görünür.
        /// </summary>
        public static void TabloGorunumu(GridView g)
        {
            g.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            // Başlık yazısı KALIN DEĞİL: kalın yazı başlıkları genişletir, en küçük pencerede kesilirdi ("Ol…").
            g.Appearance.HeaderPanel.ForeColor = TemaRenkleri.Gri;
            g.Appearance.HeaderPanel.Options.UseForeColor = true;
        }
    }

    /// <summary>Alt toplam satırı (tablo altbilgisi) görünümü.</summary>
    public static class AltToplamGorunumu
    {
        /// <summary>
        /// Alt toplam satırını DÜZ bir satır olarak çizer: üstünde ince çizgi, kalın yazı, hücre kutusu YOK.
        /// (Temanın varsayılan çizimi her hücreyi çerçeveli kutu yapıyordu, giriş kutusuna benziyordu.)
        /// Satırın ve hücrelerin çizimi DevExpress'in yerine olaylarla yapılır (<c>e.Handled = true</c>).
        /// </summary>
        public static void Uygula(GridView g)
        {
            g.CustomDrawFooter += (_, e) =>
            {
                using (var zemin = new SolidBrush(TemaRenkleri.KartZemini)) e.Cache.Graphics.FillRectangle(zemin, e.Bounds);
                using (var kalem = new Pen(TemaRenkleri.Kenarlik, Math.Max(1, g.GridControl.LogicalToDeviceUnits(1))))
                    e.Cache.Graphics.DrawLine(kalem, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);
                e.Handled = true;
            };
            g.CustomDrawFooterCell += (_, e) =>
            {
                // Hizalama sütunun hücreleriyle aynı: sayılar sağda, metin solda.
                var sagda = e.Column.AppearanceCell.HAlignment == HorzAlignment.Far ||
                            (e.Column.AppearanceCell.HAlignment == HorzAlignment.Default && e.Appearance.HAlignment != HorzAlignment.Near);
                var ic = g.GridControl.LogicalToDeviceUnits(4);   // hücre metniyle aynı hizada
                var alan = Rectangle.Inflate(e.Bounds, -ic, 0);
                using var yazi = new Font(AppearanceObject.DefaultFont, FontStyle.Bold);
                TextRenderer.DrawText(e.Cache.Graphics, e.Info.DisplayText, yazi, alan, TemaRenkleri.Yazi,
                    (sagda ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                e.Handled = true;
            };
        }
    }

    /// <summary>
    /// Gölgeli, yuvarlak köşeli kart görünümünde KAP (container): içine konan kontrol (tablo, grafik) kartın içini doldurur.
    /// İsteğe bağlı başlık kartın tepesine kalın yazılır. Ana Sayfa panelleri ve liste ekranlarındaki tablo bunu kullanır.
    /// Kendisi çizilir (OnPaint); çift arabellekli (titreme olmaz).
    /// </summary>
    public sealed class KartPaneli : Panel
    {
        string _baslik;

        public KartPaneli(string baslik = "", Control? icerik = null)
        {
            _baslik = baslik;
            // SAYDAM DEĞİL: saydam kontrol her çizimde ana kontrolün tema zeminini yeniden çizdirir; kaydırırken her adımda
            // her kart için bu tekrarlanıyor ve sayfa takılıyordu (adım başına ~14 zemin çizimi). BackColor ana kontrolden
            // miras alınır (ambient), zemin onunla düz doldurulur; gölge bu zeminin üzerine çizilir.
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            if (icerik is not null)
            {
                icerik.Dock = DockStyle.Fill;
                Controls.Add(icerik);
            }
        }

        [System.ComponentModel.Browsable(false),
         System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Baslik
        {
            get => _baslik;
            set { _baslik = value; PerformLayout(); Invalidate(); }
        }

        int Px(int v) => LogicalToDeviceUnits(v);

        int BaslikYuksekligi => string.IsNullOrEmpty(_baslik) ? 0 : Px(40);

        /// <summary>İçerik, gölge payı + kart içi boşluk + başlık kadar içeride durur (köşelerin yuvarlağı kesilmesin).</summary>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            var ic = Px(6);
            Padding = new Padding(Px(Stil.GolgePayi.Left) + ic, Px(Stil.GolgePayi.Top) + ic + BaslikYuksekligi,
                                  Px(Stil.GolgePayi.Right) + ic, Px(Stil.GolgePayi.Bottom) + ic);
            base.OnLayout(levent);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var kart = Stil.KartCiz(e.Graphics, ClientRectangle, Px);
            if (BaslikYuksekligi == 0) return;
            using var yazi = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size + 1f, FontStyle.Bold);
            var alan = new Rectangle(kart.X + Px(16), kart.Y, kart.Width - Px(32), BaslikYuksekligi);
            TextRenderer.DrawText(e.Graphics, _baslik, yazi, alan, TemaRenkleri.Yazi,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using var kalem = new Pen(TemaRenkleri.Kenarlik);
            e.Graphics.DrawLine(kalem, kart.X + 1, kart.Y + BaslikYuksekligi, kart.Right - 1, kart.Y + BaslikYuksekligi);
        }
    }
}
