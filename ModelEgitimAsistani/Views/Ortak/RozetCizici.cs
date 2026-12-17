using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using System.Drawing.Drawing2D;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Bir tablo sütunundaki değerleri renkli, yuvarlak köşeli etiket (rozet) olarak çizer.
    /// Hücre değeri (enum, bool vb.) bir <see cref="Rozet"/>'e çeviren fonksiyon dışarıdan verilir (Strategy gibi).
    /// Metin ve arama/sıralama yine gerçek değer üzerinden çalışır; yalnızca çizim değişir.
    /// </summary>
    public static class RozetCizici
    {
        /// <summary>Rozet, hücrenin DEĞERİNDEN üretilir (ör. bool → "Aktif"/"Pasif").</summary>
        public static void RozetKolonuYap(this GridView gorunum, GridColumn kolon, Func<object?, Rozet?> donustur) =>
            RozetKolonuYap(gorunum, kolon, (Func<RowCellCustomDrawEventArgs, Rozet?>)(e => donustur(e.CellValue)));

        /// <summary>
        /// Rozet, satırın NESNESİNDEN üretilir (ör. öneri → strateji etiketi ve rengi). Metin ve renk birden çok
        /// özelliğe bağlıysa kullanılır. GENERIC metot: <typeparamref name="T"/> satır türüdür (ör. Oneri).
        /// </summary>
        public static void RozetKolonuYap<T>(this GridView gorunum, GridColumn kolon, Func<T, Rozet?> satirdan) where T : class =>
            RozetKolonuYap(gorunum, kolon, (Func<RowCellCustomDrawEventArgs, Rozet?>)(e =>
                gorunum.GetRow(e.RowHandle) is T satir ? satirdan(satir) : null));

        static void RozetKolonuYap(GridView gorunum, GridColumn kolon, Func<RowCellCustomDrawEventArgs, Rozet?> donustur)
        {
            kolon.OptionsColumn.AllowEdit = false;
            // Rozet yazısı "…" ile kesilmesin: tablo daralsa da rozet sütunu kendi payından dar olmaz.
            kolon.MinWidth = Math.Max(kolon.MinWidth, kolon.Width);

            gorunum.CustomDrawCell += (sender, e) =>
            {
                if (e.Column != kolon) return;
                var rozet = donustur(e);
                if (rozet is null) return;

                // 1) Hücrenin arka planını (seçili satır rengi dahil) normal şekilde boya.
                e.Appearance.FillRectangle(e.Cache, e.Bounds);

                // 2) Metnin ölçüsüne göre yuvarlak köşeli etiketi hücrenin ortasına çiz.
                using var font = new Font(e.Appearance.Font, FontStyle.Bold);
                var olcu = e.Cache.CalcTextSize(rozet.Metin, font).ToSize();
                var kutu = new Rectangle(
                    e.Bounds.Left + 8,
                    e.Bounds.Top + (e.Bounds.Height - (olcu.Height + 6)) / 2,
                    Math.Min(olcu.Width + 20, e.Bounds.Width - 12),
                    olcu.Height + 6);

                var eskiMod = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var yol = YuvarlakDikdortgen(kutu, kutu.Height / 2))
                using (var firca = new SolidBrush(rozet.Renk))
                    e.Graphics.FillPath(firca, yol);
                e.Graphics.SmoothingMode = eskiMod;

                using var bicim = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap,
                };
                e.Graphics.DrawString(rozet.Metin, font, Brushes.White, kutu, bicim);

                e.Handled = true;   // varsayılan çizimi atla
            };
        }

        static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
        {
            int cap = Math.Max(2, yaricap * 2);
            var yol = new GraphicsPath();
            yol.AddArc(r.Left, r.Top, cap, cap, 180, 90);
            yol.AddArc(r.Right - cap, r.Top, cap, cap, 270, 90);
            yol.AddArc(r.Right - cap, r.Bottom - cap, cap, cap, 0, 90);
            yol.AddArc(r.Left, r.Bottom - cap, cap, cap, 90, 90);
            yol.CloseFigure();
            return yol;
        }
    }
}
