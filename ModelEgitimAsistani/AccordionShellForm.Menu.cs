using DevExpress.Utils;
using DevExpress.Utils.Drawing;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.Navigation;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani
{
    /// <summary>
    /// Sol menünün GÖRÜNÜMÜ (partial sınıfın bu dosyası): koyu lacivert zemin, beyaz simge ve yazı, seçili öğe yuvarlak köşeli
    /// vurgu renginde ve kalın, grup başlıkları küçük gri büyük harfli etiket, grup daraltma okları yok.
    /// Öğeler DevExpress'in yerine KENDİMİZ çizeriz (<see cref="AccordionControl.CustomDrawElement"/> olayı):
    /// tema (WXI) açık renkli menü çizer; koyu zemin ve yuvarlak seçim ancak böyle elde edilir.
    /// </summary>
    public partial class AccordionShellForm
    {
        /// <summary>Beyaza boyanmış menü simgeleri (öğe başına; boyut değişince yeniden üretilir).</summary>
        readonly Dictionary<AccordionControlElement, Bitmap> _beyazSimgeler = [];

        void MenuGorunumunuHazirla(AccordionControl menu)
        {
            menu.Appearance.AccordionControl.BackColor = TemaRenkleri.MenuZemini;
            menu.Appearance.AccordionControl.Options.UseBackColor = true;
            menu.ShowGroupExpandButtons = false;      // grup okları yok
            menu.ExpandGroupOnHeaderClick = false;    // grup başlığına tıklayınca gruplar kapanmasın (hep açık)
            menu.CustomDrawElement += MenuOgesiniCiz;
            menu.ElementClick += (_, _) => menu.Invalidate();
            menu.SelectedElementChanged += (_, _) => menu.Invalidate();
            menu.Disposed += (_, _) => { foreach (var b in _beyazSimgeler.Values) b.Dispose(); };
        }

        /// <summary>Menü öğesini ve grup başlığını çizer; diğer her şeyi (kaydırma, düğmeler) DevExpress çizer.</summary>
        void MenuOgesiniCiz(object? sender, CustomDrawElementEventArgs e)
        {
            var g = e.Cache.Graphics;
            var bilgi = e.ObjectInfo;
            var alan = bilgi.HeaderBounds;
            using (var zemin = new SolidBrush(TemaRenkleri.MenuZemini)) g.FillRectangle(zemin, alan);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            if (e.Element.Style == ElementStyle.Group)
            {
                using var kucuk = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size - 1f, FontStyle.Bold);
                var metinAlani = new Rectangle(alan.X + Ol(16), alan.Y, alan.Width - Ol(24), alan.Height);
                TextRenderer.DrawText(g, e.Element.Text, kucuk, metinAlani, TemaRenkleri.MenuGrupYazisi,
                    TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.Handled = true;
                return;
            }

            // Seçili: vurgu renginde yuvarlak köşeli zemin; fare üzerinde: biraz açık lacivert
            var secili = e.Element == navigationAccordion.SelectedElement;
            var uzerinde = bilgi.State is ObjectState.Hot or ObjectState.Pressed;
            if (secili || uzerinde)
            {
                var kutu = Rectangle.Inflate(alan, -Ol(8), -Ol(2));
                using var yol = Stil.YuvarlakYol(kutu, Ol(8));
                using var firca = new SolidBrush(secili ? TemaRenkleri.Vurgu : TemaRenkleri.MenuUzerinde);
                g.FillPath(firca, yol);
            }

            if (BeyazSimge(e.Element, bilgi.ImageBounds.Size) is { } simge)
                g.DrawImage(simge, bilgi.ImageBounds);

            if (bilgi.TextBounds.Width > 0)
            {
                using var yazi = new Font(AppearanceObject.DefaultFont, secili ? FontStyle.Bold : FontStyle.Regular);
                var metinAlani = new Rectangle(bilgi.TextBounds.X, alan.Y, alan.Right - bilgi.TextBounds.X - Ol(12), alan.Height);
                TextRenderer.DrawText(g, e.Element.Text, yazi, metinAlani, secili ? Color.White : TemaRenkleri.MenuYazisi,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            e.Handled = true;
        }

        /// <summary>Öğenin SVG simgesinin beyaza boyanmış hali (koyu zeminde okunur).</summary>
        Bitmap? BeyazSimge(AccordionControlElement oge, Size boyut)
        {
            if (boyut.Width <= 0 || oge.ImageOptions.SvgImage is not { } svg) return null;
            if (_beyazSimgeler.TryGetValue(oge, out var eski) && eski.Size == boyut) return eski;
            eski?.Dispose();
            using var renkli = svg.Render(null, boyut.Width / Math.Max(1.0, svg.Width));
            return _beyazSimgeler[oge] = Stil.BeyazaBoya(renkli);
        }

        /// <summary>
        /// Daraltılmış menüde fare altındaki öğenin adı (ipucu metni); menü açıkken ya da öğe yoksa null.
        /// Açık menüde ad zaten yazılı olduğundan ipucu gösterilmez.
        /// </summary>
        public string? MenuIpucu(Point menudekiNokta)
        {
            if (navigationAccordion.OptionsMinimizing.State != AccordionControlState.Minimized) return null;
            var isabet = navigationAccordion.CalcHitInfo(menudekiNokta);
            return isabet.ItemInfo?.Element is { Style: ElementStyle.Item } oge ? oge.Text : null;
        }

        /// <summary>Logo alanının yüksekliği üst çubuğun (başlık çubuğu) yüksekliğine eşitlenir.</summary>
        void MenuBasligiYuksekliginiEsle()
        {
            var yukseklik = ribbonControl1.ViewInfo?.Caption?.Bounds.Height ?? 0;
            if (yukseklik > 0 && _menuBasligi.Height != yukseklik) _menuBasligi.Height = yukseklik;
        }
    }
}
