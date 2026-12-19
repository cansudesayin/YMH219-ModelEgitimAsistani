using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Ana sayfadaki özet kartı: solda vurgu çizgisi, yuvarlak zeminde simge, başlık, büyük değer ve alt bilgi.
    /// Tamamen KENDİSİ ÇİZİLİR (OnPaint'i ezer / override): hazır kontrollerle bu görünüm elde edilemiyordu.
    /// Tıklanabilir (fare üzerindeyken kenarlık vurgu rengine döner); tıklanınca <see cref="Control.Click"/> olayı tetiklenir.
    /// Boyutlar mantıksal pikseldir ve <see cref="Control.LogicalToDeviceUnits(int)"/> ile ekran ölçeğine (%125) uyarlanır.
    /// </summary>
    public sealed class OzetKarti : Control
    {
        readonly string _baslik;
        readonly SvgImage? _simge;
        string _deger = "–";
        string _alt = "";
        Color? _altRenk;
        bool _uzerinde;

        /// <summary>Simgenin çizilmiş hali; boyut değişince (DPI) yeniden üretilir.</summary>
        Image? _simgeResmi;

        public OzetKarti(string baslik, string simgeYolu)
        {
            _baslik = baslik;
            _simge = Simgeler.Al(simgeYolu);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AccessibleName = baslik;
        }

        // Mantıksal piksel ölçüleri (çizim ve en küçük genişlik hesabı AYNI değerleri kullanır)
        const int SimgeSol = 22, SimgeCapi = 52, YaziBosluk = 16, SagBosluk = 14, AltBilgiEnAz = 110;

        /// <summary>
        /// Başlığın ve değerin HİÇ kesilmeden sığdığı en küçük genişlik (cihaz pikseli). Yerleşim, kart sayısını
        /// (4 yan yana / 2x2) buna göre seçer. Alt bilgi uzunsa iki satıra kayar (gerekirse "…" ile kısalır); en az <see cref="AltBilgiEnAz"/> yer kalır.
        /// </summary>
        public int EnKucukGenislik
        {
            get
            {
                using var baslik = BaslikYazisi();
                using var deger = DegerYazisi();
                var metin = Math.Max(TextRenderer.MeasureText(_baslik, baslik).Width,
                            Math.Max(TextRenderer.MeasureText(_deger, deger).Width, LogicalToDeviceUnits(AltBilgiEnAz)));
                return LogicalToDeviceUnits(SimgeSol + SimgeCapi + YaziBosluk + SagBosluk) + metin;
            }
        }

        static Font BaslikYazisi() => new(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size + 1f);
        static Font DegerYazisi() => new(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size * 2.4f, FontStyle.Bold);

        /// <summary>Kartın değerini ve alt bilgisini değiştirir (veri yenilenince).</summary>
        public void Guncelle(string deger, string alt, Color? altRenk = null)
        {
            _deger = deger;
            _alt = alt;
            _altRenk = altRenk;
            AccessibleDescription = $"{deger} · {alt}";
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int Px(int v) => LogicalToDeviceUnits(v);

            // Zemin ve kenarlık (yuvarlak köşeli)
            var kutu = new Rectangle(0, 0, Width - 1, Height - 1);
            using var yol = Yuvarlak(kutu, Px(10));
            using (var zemin = new SolidBrush(TemaRenkleri.KartZemini)) g.FillPath(zemin, yol);
            g.SetClip(yol);
            using (var serit = new SolidBrush(TemaRenkleri.Vurgu)) g.FillRectangle(serit, 0, 0, Px(5), Height);
            g.ResetClip();
            using (var kalem = new Pen(_uzerinde ? TemaRenkleri.Vurgu : TemaRenkleri.Kenarlik, _uzerinde ? Px(2) : 1))
                g.DrawPath(kalem, yol);

            // Simge: vurgu renginin açık tonunda daire üzerinde
            var cap = Px(SimgeCapi);
            var daire = new Rectangle(Px(SimgeSol), (Height - cap) / 2, cap, cap);
            using (var acik = new SolidBrush(Color.FromArgb(28, TemaRenkleri.Vurgu))) g.FillEllipse(acik, daire);
            var simgeBoyu = Px(28);
            if (SimgeResmi(simgeBoyu) is { } resim)
                g.DrawImage(resim, daire.X + (cap - simgeBoyu) / 2, daire.Y + (cap - simgeBoyu) / 2, simgeBoyu, simgeBoyu);

            // Yazılar: başlık (gri), değer (büyük, vurgu), alt bilgi (gri ya da verilen renk)
            using var baslikYazisi = BaslikYazisi();
            using var degerYazisi = DegerYazisi();
            using var altYazi = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size);

            var x = daire.Right + Px(YaziBosluk);
            var genislik = Math.Max(10, Width - x - Px(SagBosluk));
            var bh = TextRenderer.MeasureText(g, "Ag", baslikYazisi).Height;
            var dh = TextRenderer.MeasureText(g, "0", degerYazisi).Height;
            // Alt bilgi en fazla İKİ satır: dar kartta alta kayar, daha uzunsa "…" ile biter.
            const TextFormatFlags AltBicim = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            var satir = TextRenderer.MeasureText(g, "Ag", altYazi).Height;
            var ah = Math.Min(2 * satir, TextRenderer.MeasureText(g, _alt, altYazi, new Size(genislik, int.MaxValue), AltBicim).Height);
            var y = (Height - (bh + dh + 2 * satir)) / 2;   // hep iki satırlık yer: tüm kartlarda başlıklar aynı hizada
            const TextFormatFlags Bicim = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

            TextRenderer.DrawText(g, _baslik, baslikYazisi, new Rectangle(x, y, genislik, bh), TemaRenkleri.Gri, Bicim);
            TextRenderer.DrawText(g, _deger, degerYazisi, new Rectangle(x, y + bh, genislik, dh), TemaRenkleri.Vurgu, Bicim);
            TextRenderer.DrawText(g, _alt, altYazi, new Rectangle(x, y + bh + dh, genislik, ah), _altRenk ?? TemaRenkleri.Gri, AltBicim);
        }

        Image? SimgeResmi(int boyut)
        {
            if (_simge is null) return null;
            if (_simgeResmi is { } eski && eski.Width == boyut) return eski;
            _simgeResmi?.Dispose();
            _simgeResmi = _simge.Render(null, boyut / Math.Max(1.0, _simge.Width));
            return _simgeResmi;
        }

        static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
        {
            var d = yaricap * 2;
            var yol = new GraphicsPath();
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _simgeResmi?.Dispose();
            base.Dispose(disposing);
        }
    }
}
