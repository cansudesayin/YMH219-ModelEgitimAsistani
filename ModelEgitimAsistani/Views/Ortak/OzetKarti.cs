using System.Drawing.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Ana sayfadaki özet kartı: hafif gölgeli yuvarlak kart, renkli dolu daire içinde beyaz simge, başlık, büyük değer ve
    /// tek satırlık alt bilgi (sığmazsa "…"; tamamı ipucunda).
    /// Tamamen KENDİSİ ÇİZİLİR (OnPaint'i ezer / override): hazır kontrollerle bu görünüm elde edilemiyordu.
    /// Tıklanabilir (fare üzerindeyken gölge koyulaşır, kenarlık vurgu rengine döner); tıklanınca <see cref="Control.Click"/> olayı tetiklenir.
    /// Boyutlar mantıksal pikseldir ve <see cref="Control.LogicalToDeviceUnits(int)"/> ile ekran ölçeğine (%125) uyarlanır.
    /// </summary>
    public sealed class OzetKarti : Control
    {
        readonly string _baslik;
        readonly SvgImage? _simge;
        readonly Color _simgeRengi;
        readonly ToolTip _ipucu = new();
        string _deger = "–";
        string _alt = "";
        Color? _altRenk;
        bool _uzerinde;

        /// <summary>Simgenin beyaza boyanmış hali; boyut değişince (DPI) yeniden üretilir.</summary>
        Image? _simgeResmi;

        /// <param name="simgeRengi">Simge dairesinin rengi (kartları birbirinden ayırt eder: proje mavi, veri seti mor...).</param>
        public OzetKarti(string baslik, string simgeYolu, Color simgeRengi)
        {
            _baslik = baslik;
            _simge = Simgeler.Al(simgeYolu);
            _simgeRengi = simgeRengi;
            // SAYDAM DEĞİL: saydam kontrol her çizimde ana kontrolün tema zeminini yeniden çizdirir; kaydırırken her adımda
            // her kart için bu tekrarlanıyor ve sayfa takılıyordu (adım başına ~14 zemin çizimi). BackColor ana kontrolden
            // miras alınır (ambient), zemin onunla düz doldurulur; gölge bu zeminin üzerine çizilir.
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            AccessibleName = baslik;
        }

        // Mantıksal piksel ölçüleri (çizim ve en küçük genişlik hesabı AYNI değerleri kullanır)
        const int SimgeSol = 20, SimgeCapi = 48, YaziBosluk = 16, SagBosluk = 14, AltBilgiEnAz = 110;

        /// <summary>
        /// Başlığın ve değerin HİÇ kesilmeden sığdığı en küçük genişlik (cihaz pikseli). Yerleşim, kart sayısını
        /// (4 yan yana / 2x2) buna göre seçer. Alt bilgi tek satırdır; uzunsa "…" ile kısalır, en az <see cref="AltBilgiEnAz"/> yer kalır.
        /// </summary>
        public int EnKucukGenislik
        {
            get
            {
                using var baslik = BaslikYazisi();
                using var deger = DegerYazisi();
                var metin = Math.Max(TextRenderer.MeasureText(_baslik, baslik).Width,
                            Math.Max(TextRenderer.MeasureText(_deger, deger).Width, LogicalToDeviceUnits(AltBilgiEnAz)));
                return LogicalToDeviceUnits(Stil.GolgePayi.Horizontal + SimgeSol + SimgeCapi + YaziBosluk + SagBosluk) + metin;
            }
        }

        static Font BaslikYazisi() => new(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size + 1f);
        static Font DegerYazisi() => new(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size * 2.2f, FontStyle.Bold);

        /// <summary>Kartın değerini ve alt bilgisini değiştirir (veri yenilenince). Alt bilginin tamamı ipucunda görünür.</summary>
        public void Guncelle(string deger, string alt, Color? altRenk = null)
        {
            _deger = deger;
            _alt = alt;
            _altRenk = altRenk;
            AccessibleDescription = $"{deger} · {alt}";
            _ipucu.SetToolTip(this, $"{_baslik}: {deger}\n{alt}");
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int Px(int v) => LogicalToDeviceUnits(v);
            var kart = Stil.KartCiz(g, ClientRectangle, Px, _uzerinde);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Simge: kartın renginde DOLU daire, içinde beyaz simge
            var cap = Px(SimgeCapi);
            var daire = new Rectangle(kart.X + Px(SimgeSol), kart.Y + (kart.Height - cap) / 2, cap, cap);
            using (var firca = new SolidBrush(_simgeRengi)) g.FillEllipse(firca, daire);
            var simgeBoyu = Px(26);
            if (SimgeResmi(simgeBoyu) is { } resim)
                g.DrawImage(resim, daire.X + (cap - simgeBoyu) / 2, daire.Y + (cap - simgeBoyu) / 2, simgeBoyu, simgeBoyu);

            // Yazılar: başlık (gri), değer (büyük, koyu), alt bilgi (TEK satır, gri ya da verilen renk)
            using var baslikYazisi = BaslikYazisi();
            using var degerYazisi = DegerYazisi();
            using var altYazi = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size);

            var x = daire.Right + Px(YaziBosluk);
            var genislik = Math.Max(10, kart.Right - x - Px(SagBosluk));
            var bh = TextRenderer.MeasureText(g, "Ag", baslikYazisi).Height;
            var dh = TextRenderer.MeasureText(g, "0", degerYazisi).Height;
            var ah = TextRenderer.MeasureText(g, "Ag", altYazi).Height;
            var y = kart.Y + (kart.Height - (bh + dh + ah)) / 2;
            const TextFormatFlags Bicim = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

            TextRenderer.DrawText(g, _baslik, baslikYazisi, new Rectangle(x, y, genislik, bh), TemaRenkleri.Gri, Bicim);
            TextRenderer.DrawText(g, _deger, degerYazisi, new Rectangle(x, y + bh, genislik, dh), TemaRenkleri.Yazi, Bicim);
            TextRenderer.DrawText(g, _alt, altYazi, new Rectangle(x, y + bh + dh, genislik, ah), _altRenk ?? TemaRenkleri.Gri, Bicim);
        }

        Image? SimgeResmi(int boyut)
        {
            if (_simge is null) return null;
            if (_simgeResmi is { } eski && eski.Width == boyut) return eski;
            _simgeResmi?.Dispose();
            using var renkli = _simge.Render(null, boyut / Math.Max(1.0, _simge.Width));
            _simgeResmi = Stil.BeyazaBoya(renkli);
            return _simgeResmi;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _simgeResmi?.Dispose();
                _ipucu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
