using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Utils;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Giriş ekranının SOL panelini oluşturan "vitrin": vurgu renginde zemin, beyaz logo, uygulama adı, kısa slogan ve
    /// uygulamanın üç temel yeteneği. Tamamen KENDİSİ ÇİZİLİR (OnPaint'i ezer); hiçbir girdi içermez.
    /// Gereken yükseklik (<see cref="EnAzYukseklik"/>) yazıların genişliğe göre kaç satır tuttuğuna bakılarak hesaplanır;
    /// giriş formu boyutunu buna göre ayarlar (hiçbir ekran ölçeğinde yazı kesilmez).
    /// </summary>
    public sealed class GirisVitrini : Control
    {
        public const string Slogan =
            "Veri setinizi analiz edin; size en uygun Qwen modelini ve LoRA ayarlarını gerekçesiyle önerelim.";

        static readonly string[] Ozellikler =
        [
            "CSV / JSON / TXT veri seti analizi",
            "Yapay zekâ destekli model önerisi",
            "Eğitim simülasyonu ve Colab'a aktarım",
        ];

        const string Alt = "YMH 219 · Nesne Tabanlı Programlama";

        // Mantıksal piksel ölçüleri (çizim ve yükseklik hesabı AYNI değerleri kullanır)
        const int Kenar = 32, LogoBoyu = 56, LogoAlti = 20, AdAlti = 12, SloganAlti = 28, OzellikAraligi = 12, Isaret = 18, AltPay = 120;   // AltPay: özelliklerin altında eğri bandı + ders adı

        Image? _logo;

        public GirisVitrini()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            AccessibleName = Logo.UygulamaAdi;
            AccessibleDescription = Slogan;
        }

        int Px(int v) => LogicalToDeviceUnits(v);

        static Font AdYazisi() => new(AppearanceObject.DefaultFont.FontFamily, 18f, FontStyle.Bold);
        static Font SloganYazisi() => new(AppearanceObject.DefaultFont.FontFamily, 10.5f);
        static Font OzellikYazisi() => new(AppearanceObject.DefaultFont.FontFamily, 9.5f);

        const TextFormatFlags Sarmali = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

        /// <summary>Verilen genişlikte tüm içeriğin sığdığı en küçük yükseklik (cihaz pikseli).</summary>
        public int EnAzYukseklik(int genislik)
        {
            var metin = Math.Max(10, genislik - 2 * Px(Kenar));
            using var ad = AdYazisi();
            using var slogan = SloganYazisi();
            using var ozellik = OzellikYazisi();
            var y = Px(Kenar + LogoBoyu + LogoAlti);
            y += TextRenderer.MeasureText(Logo.UygulamaAdi, ad, new Size(metin, int.MaxValue), Sarmali).Height + Px(AdAlti);
            y += TextRenderer.MeasureText(Slogan, slogan, new Size(metin, int.MaxValue), Sarmali).Height + Px(SloganAlti);
            foreach (var o in Ozellikler)
                y += Math.Max(Px(Isaret), TextRenderer.MeasureText(o, ozellik, new Size(metin - Px(Isaret + 10), int.MaxValue), Sarmali).Height) + Px(OzellikAraligi);
            return y + Px(AltPay);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var vurgu = TemaRenkleri.Vurgu;
            var koyu = Color.FromArgb(vurgu.R * 7 / 10, vurgu.G * 7 / 10, vurgu.B * 7 / 10);

            // Zemin: vurgu renginden biraz koyusuna eğimli geçiş
            using (var zemin = new LinearGradientBrush(ClientRectangle, vurgu, koyu, LinearGradientMode.ForwardDiagonal))
                g.FillRectangle(zemin, ClientRectangle);

            // Süs: soluk daireler ve logodaki YÜKSELEN EĞRİ'nin büyük, soluk bir kopyası (logoyla aynı tema).
            // Eğri, özellik listesi ile alttaki ders adı ARASINDAKİ boş bantta durur: hiçbir yazının üstünden geçmez.
            using (var daire = new SolidBrush(Color.FromArgb(14, Color.White)))
            {
                g.FillEllipse(daire, Width - Px(170), -Px(90), Px(260), Px(260));
                g.FillEllipse(daire, -Px(80), Height - Px(150), Px(220), Px(220));
            }
            var noktalar = new[]
            {
                new Point(Px(24), Height - Px(62)), new Point(Width * 38 / 100, Height - Px(86)),
                new Point(Width * 60 / 100, Height - Px(74)), new Point(Width - Px(24), Height - Px(110)),
            };
            using (var egri = new Pen(Color.FromArgb(40, Color.White), Px(4)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(egri, noktalar);
            using (var dugum = new SolidBrush(Color.FromArgb(55, Color.White)))
                foreach (var n in noktalar) g.FillEllipse(dugum, n.X - Px(6), n.Y - Px(6), Px(12), Px(12));

            // Logo (beyaz sürüm: beyaz kare, mavi eğri)
            var logoBoyu = Px(LogoBoyu);
            if (_logo is null || _logo.Width != logoBoyu)
            {
                _logo?.Dispose();
                _logo = Logo.Resim(logoBoyu, beyaz: true);
            }
            var x = Px(Kenar);
            var y = Px(Kenar);
            g.DrawImage(_logo, x, y, logoBoyu, logoBoyu);
            y += logoBoyu + Px(LogoAlti);

            var metin = Math.Max(10, Width - 2 * Px(Kenar));
            using var ad = AdYazisi();
            using var slogan = SloganYazisi();
            using var ozellik = OzellikYazisi();

            var adBoyu = TextRenderer.MeasureText(g, Logo.UygulamaAdi, ad, new Size(metin, int.MaxValue), Sarmali).Height;
            TextRenderer.DrawText(g, Logo.UygulamaAdi, ad, new Rectangle(x, y, metin, adBoyu), Color.White, Sarmali);
            y += adBoyu + Px(AdAlti);

            var sloganBoyu = TextRenderer.MeasureText(g, Slogan, slogan, new Size(metin, int.MaxValue), Sarmali).Height;
            TextRenderer.DrawText(g, Slogan, slogan, new Rectangle(x, y, metin, sloganBoyu), Color.FromArgb(225, 235, 248), Sarmali);
            y += sloganBoyu + Px(SloganAlti);

            // Özellikler: yarı saydam beyaz daire içinde onay işareti + metin
            var isaret = Px(Isaret);
            using var isaretZemini = new SolidBrush(Color.FromArgb(50, Color.White));
            using var tik = new Pen(Color.White, Math.Max(1.5f, Px(2))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            foreach (var o in Ozellikler)
            {
                var ox = x + isaret + Px(10);
                var ow = metin - isaret - Px(10);
                var oh = Math.Max(isaret, TextRenderer.MeasureText(g, o, ozellik, new Size(ow, int.MaxValue), Sarmali).Height);
                var daireY = y + (Math.Min(oh, isaret * 3 / 2) - isaret) / 2;
                g.FillEllipse(isaretZemini, x, daireY, isaret, isaret);
                g.DrawLines(tik, new[]
                {
                    new PointF(x + isaret * 0.28f, daireY + isaret * 0.52f),
                    new PointF(x + isaret * 0.44f, daireY + isaret * 0.68f),
                    new PointF(x + isaret * 0.74f, daireY + isaret * 0.34f),
                });
                TextRenderer.DrawText(g, o, ozellik, new Rectangle(ox, y, ow, oh), Color.White, Sarmali);
                y += oh + Px(OzellikAraligi);
            }

            // Alt bilgi (ders adı)
            using var kucuk = new Font(AppearanceObject.DefaultFont.FontFamily, 8.5f);
            TextRenderer.DrawText(g, Alt, kucuk, new Rectangle(x, Height - Px(Kenar) - Px(16), metin, Px(20)),
                Color.FromArgb(190, 210, 235), TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _logo?.Dispose();
            base.Dispose(disposing);
        }
    }
}
