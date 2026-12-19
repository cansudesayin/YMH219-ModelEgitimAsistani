using DevExpress.Drawing.Printing;
using DevExpress.Export;
using DevExpress.Export.Xl;
using DevExpress.Printing.ExportHelpers;
using DevExpress.XtraGrid;
using DevExpress.XtraPrinting;
using ModelEgitimAsistani.Raporlar;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Ekrandaki rapor tablosunu PDF'e, Excel'e (XLSX) ya da yazıcıya gönderir.
    /// Tablo olduğu gibi aktarılır: arama kutusundaki filtre, sütun sırası ve alt toplamlar korunur.
    /// Her çıktının başında rapor adı, filtre, oluşturan kişi, tarih ve özetler bulunur.
    /// Dosya hataları (dosya Excel'de açık, izin yok vb.) çağırana iletilir; ekran Türkçe mesaj gösterir.
    /// </summary>
    public static class RaporYazdirici
    {
        const string UygulamaAdi = "Yapay Zekâ Destekli Model Eğitim Asistanı";

        /// <summary>Başlıktaki ikinci satır: filtre, arama metni, oluşturan, tarih.</summary>
        static string AltBaslik(RaporSonucu s, string olusturan, string? aramaMetni) =>
            s.Filtre.Aciklama +
            (string.IsNullOrWhiteSpace(aramaMetni) ? "" : $" · Arama: \"{aramaMetni}\"") +
            $" · Oluşturan: {olusturan} · {s.Zaman:dd.MM.yyyy HH:mm}";

        static string OzetSatiri(RaporSonucu s) => string.Join("   ·   ", s.Ozetler.Select(o => $"{o.Baslik}: {o.Deger}"));

        // ------------------------------------------------------------ PDF ve yazıcı

        /// <summary>Yatay A4, başlık alanı ve "Sayfa x / y" altlığı olan yazdırılabilir belge hazırlar.</summary>
        static PrintableComponentLink BelgeHazirla(GridControl tablo, RaporSonucu s, string olusturan, string? aramaMetni)
        {
            var link = new PrintableComponentLink(new PrintingSystem())
            {
                Component = tablo,
                Landscape = true,
                PaperKind = DXPaperKind.A4,
                Margins = new System.Drawing.Printing.Margins(40, 40, 50, 50),
            };

            link.CreateReportHeaderArea += (_, e) =>
            {
                var g = e.Graph;
                var genislik = g.ClientPageSize.Width;
                g.BackColor = Color.Transparent;
                g.StringFormat = new BrickStringFormat(DevExpress.Drawing.DXStringAlignment.Near, DevExpress.Drawing.DXStringAlignment.Center);

                g.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
                g.DrawString($"{s.Rapor.Ad} Raporu", TemaRenkleri.Vurgu, new RectangleF(0, 0, genislik, 34), BorderSide.None);
                g.Font = new Font("Segoe UI", 9f);
                g.DrawString(AltBaslik(s, olusturan, aramaMetni), TemaRenkleri.Gri, new RectangleF(0, 36, genislik, 20), BorderSide.None);
                g.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                g.DrawString(OzetSatiri(s), Color.Black, new RectangleF(0, 58, genislik, 22), BorderSide.None);
                g.DrawRect(new RectangleF(0, 86, genislik, 1.5f), BorderSide.None, TemaRenkleri.Vurgu, Color.Transparent);
                g.DrawEmptyBrick(new RectangleF(0, 88, genislik, 10));
            };

            var altlikYazisi = new Font("Segoe UI", 8f);
            link.PageHeaderFooter = new PageHeaderFooter(null,
                new PageFooterArea(new[] { UygulamaAdi, "", "Sayfa [Page #] / [Pages #]" }, altlikYazisi, BrickAlignment.Far));
            link.CreateDocument();
            return link;
        }

        /// <summary>PDF dosyası olarak kaydeder.</summary>
        public static void PdfKaydet(GridControl tablo, RaporSonucu s, string olusturan, string? aramaMetni, string yol)
        {
            using var link = BelgeHazirla(tablo, s, olusturan, aramaMetni);
            link.PrintingSystem.Document.Name = $"{s.Rapor.Ad} Raporu";
            link.ExportToPdf(yol, new PdfExportOptions
            {
                DocumentOptions = { Title = $"{s.Rapor.Ad} Raporu", Author = olusturan, Application = UygulamaAdi },
            });
        }

        /// <summary>Windows'un yazdırma penceresini açar (yazıcı ve sayfa seçimi kullanıcıda). Yazdırıldıysa true.</summary>
        public static bool Yazdir(GridControl tablo, RaporSonucu s, string olusturan, string? aramaMetni)
        {
            using var link = BelgeHazirla(tablo, s, olusturan, aramaMetni);
            using var arac = new PrintTool(link.PrintingSystem);
            return arac.PrintDialog() == true;
        }

        // ------------------------------------------------------------ Excel

        /// <summary>
        /// XLSX olarak kaydeder (veri odaklı dışa aktarma: sayılar Excel'de SAYI olarak kalır, hesaplanabilir).
        /// En üste rapor adı, filtre ve özet satırları eklenir; sabit renk/rozet yerine Türkçe metin yazılır
        /// (<paramref name="gorunenMetin"/>: sütun adı + değer → hücrede görünecek metin, ör. Durum → "Bitti").
        /// </summary>
        public static void ExcelKaydet(GridControl tablo, RaporSonucu s, string olusturan, string? aramaMetni, string yol,
            Func<string, object?, string?> gorunenMetin)
        {
            var secenekler = new XlsxExportOptionsEx
            {
                ExportType = ExportType.DataAware,
                SheetName = s.Rapor.Ad,
                ShowGroupSummaries = DevExpress.Utils.DefaultBoolean.True,
                ShowTotalSummaries = DevExpress.Utils.DefaultBoolean.True,
                DocumentOptions = { Author = olusturan, Title = $"{s.Rapor.Ad} Raporu", Application = UygulamaAdi },
            };

            var sutunSayisi = Math.Max(1, s.Rapor.Kolonlar.Count);
            secenekler.CustomizeSheetHeader += e =>
            {
                // Başlık satırları sayfanın en üstünden (0. satır) başlar; birleştirme için satır numarası burada sayılır.
                BaslikSatiri(e.ExportContext, 0, $"{s.Rapor.Ad} Raporu", 14, true, TemaRenkleri.Vurgu, sutunSayisi);
                BaslikSatiri(e.ExportContext, 1, AltBaslik(s, olusturan, aramaMetni), 9, false, TemaRenkleri.Gri, sutunSayisi);
                BaslikSatiri(e.ExportContext, 2, OzetSatiri(s), 10, true, Color.Black, sutunSayisi);
                e.ExportContext.AddRow();
            };
            secenekler.CustomizeCell += e =>
            {
                if (e.AreaType != SheetAreaType.DataArea) return;
                if (gorunenMetin(e.ColumnFieldName, e.Value) is { } metin)
                {
                    e.Value = metin;
                    e.Handled = true;
                }
            };
            tablo.ExportToXlsx(yol, secenekler);
        }

        /// <summary>Excel'in en üstüne, tüm sütunları kaplayan (birleştirilmiş) bir başlık satırı ekler.</summary>
        static void BaslikSatiri(IExportContext baglam, int satir, string metin, double boyut, bool kalin, Color renk, int sutunSayisi)
        {
            var hucre = new CellObject
            {
                Value = metin,
                Formatting = new XlFormattingObject
                {
                    Font = new XlCellFont { Size = boyut, Bold = kalin, Color = renk },
                    Alignment = new XlCellAlignment { HorizontalAlignment = XlHorizontalAlignment.Left, VerticalAlignment = XlVerticalAlignment.Center },
                },
            };
            baglam.AddRow([hucre]);
            baglam.MergeCells(new XlCellRange(new XlCellPosition(0, satir), new XlCellPosition(sutunSayisi - 1, satir)));
        }
    }
}
