using DevExpress.Drawing.Printing;
using DevExpress.Export;
using DevExpress.Export.Xl;
using DevExpress.Printing.ExportHelpers;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraPrinting;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Belgenin başındaki bilgiler: büyük başlık, gri alt başlık (filtre, oluşturan, tarih), kalın özet satırı ve önerilen dosya adı.
    /// (record: değiştirilemez küçük veri nesnesi.)
    /// </summary>
    public sealed record BelgeBilgisi(string Baslik, string AltBaslik, string Ozet, string DosyaAdi);

    /// <summary>
    /// Ekrandaki bir tabloyu PDF'e, Excel'e (XLSX) ya da yazıcıya gönderir. Raporlar ekranı ve TÜM liste ekranları bunu kullanır.
    /// Tablo olduğu gibi aktarılır: arama kutusundaki filtre, sütun sırası ve alt toplamlar korunur.
    /// Her çıktının başında başlık, alt başlık ve özet bulunur; PDF'te "Sayfa x / y".
    /// </summary>
    public static class TabloAktarici
    {
        public enum Bicim { Pdf, Excel }

        const string UygulamaAdi = "Yapay Zekâ Destekli Model Eğitim Asistanı";

        // ------------------------------------------------------------ Kaydet penceresi + hata yönetimi

        /// <summary>
        /// Kaydetme penceresini açar, dosyayı yazar ve sonucu kullanıcıya bildirir ("Dosya şimdi açılsın mı?").
        /// Dosya hataları (başka programda açık, izin yok) Türkçe mesaja çevrilir. Kaydedildiyse true.
        /// <paramref name="gorunenMetin"/>: Excel hücresinde görünecek metin (sütun adı + değer → metin; null: değer olduğu gibi).
        /// Verilmezse enum değerleri Türkçe adlarıyla, bool değerleri Evet/Hayır olarak yazılır.
        /// </summary>
        public static bool KaydetVeBildir(IWin32Window? sahip, GridControl tablo, BelgeBilgisi bilgi, Bicim bicim, string olusturan,
            Func<string, object?, string?>? gorunenMetin)
        {
            using var dialog = new SaveFileDialog
            {
                Title = bicim == Bicim.Pdf ? $"{bilgi.Baslik} — PDF olarak kaydet" : $"{bilgi.Baslik} — Excel dosyası olarak kaydet",
                Filter = bicim == Bicim.Pdf ? "PDF dosyası (*.pdf)|*.pdf" : "Excel çalışma kitabı (*.xlsx)|*.xlsx",
                FileName = $"{bilgi.DosyaAdi}-{DateTime.Now:yyyyMMdd-HHmm}",
                OverwritePrompt = true,
                AddExtension = true,
            };
            if (dialog.ShowDialog(sahip) != DialogResult.OK) return false;
            var yol = dialog.FileName;

            var imlec = Cursor.Current;
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                if (bicim == Bicim.Pdf) PdfKaydet(tablo, bilgi, olusturan, yol);
                else ExcelKaydet(tablo, bilgi, olusturan, yol, gorunenMetin ?? VarsayilanMetin);
            }
            catch (IOException ex)
            {
                Hata(sahip, $"Dosya yazılamadı. Dosya başka bir programda (ör. Excel / PDF okuyucu) açık olabilir.\n\n{ex.Message}");
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                Hata(sahip, "Bu klasöre yazma izniniz yok. Başka bir klasör seçin.");
                return false;
            }
            catch (Exception ex)
            {
                Hata(sahip, $"Beklenmeyen bir hata oluştu: {ex.Message}");
                return false;
            }
            finally
            {
                Cursor.Current = imlec;
            }

            var ac = XtraMessageBox.Show(sahip, $"Dosya kaydedildi:\n{yol}\n\nŞimdi açılsın mı?", "Kaydedildi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (ac == DialogResult.Yes) DosyayiAc(sahip, yol);
            return true;
        }

        /// <summary>Windows'un yazdırma penceresini açar (yazıcı ve sayfa seçimi kullanıcıda). Hata Türkçe mesajla bildirilir.</summary>
        public static void YazdirVeBildir(IWin32Window? sahip, GridControl tablo, BelgeBilgisi bilgi)
        {
            try
            {
                using var link = BelgeHazirla(tablo, bilgi);
                using var arac = new PrintTool(link.PrintingSystem);
                arac.PrintDialog();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(sahip, $"Belge yazıcıya gönderilemedi: {ex.Message}", "Yazdırılamadı",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static void Hata(IWin32Window? sahip, string mesaj) =>
            XtraMessageBox.Show(sahip, mesaj, "Dosya kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Error);

        static void DosyayiAc(IWin32Window? sahip, string yol)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(yol) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(sahip, $"Bu dosyayı açacak bir program bulunamadı olabilir.\n\n{ex.Message}", "Dosya açılamadı",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Excel'de enum değerleri Türkçe adıyla, bool değerleri Evet/Hayır olarak görünsün (ekrandaki gibi).</summary>
        static string? VarsayilanMetin(string alan, object? deger) => deger switch
        {
            Enum e => e.GorunenAd(),
            bool b => b ? "Evet" : "Hayır",
            _ => null,
        };

        // ------------------------------------------------------------ PDF ve yazıcı

        /// <summary>Yatay A4, başlık alanı ve "Sayfa x / y" altlığı olan yazdırılabilir belge hazırlar.</summary>
        static PrintableComponentLink BelgeHazirla(GridControl tablo, BelgeBilgisi bilgi)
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
                g.DrawString(bilgi.Baslik, TemaRenkleri.Vurgu, new RectangleF(0, 0, genislik, 34), BorderSide.None);
                g.Font = new Font("Segoe UI", 9f);
                g.DrawString(bilgi.AltBaslik, TemaRenkleri.Gri, new RectangleF(0, 36, genislik, 20), BorderSide.None);
                g.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                g.DrawString(bilgi.Ozet, Color.Black, new RectangleF(0, 58, genislik, 22), BorderSide.None);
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
        public static void PdfKaydet(GridControl tablo, BelgeBilgisi bilgi, string olusturan, string yol)
        {
            using var link = BelgeHazirla(tablo, bilgi);
            link.PrintingSystem.Document.Name = bilgi.Baslik;
            link.ExportToPdf(yol, new PdfExportOptions
            {
                DocumentOptions = { Title = bilgi.Baslik, Author = olusturan, Application = UygulamaAdi },
            });
        }

        // ------------------------------------------------------------ Excel

        /// <summary>
        /// XLSX olarak kaydeder (veri odaklı dışa aktarma: sayılar Excel'de SAYI olarak kalır, hesaplanabilir).
        /// En üste başlık, alt başlık ve özet satırları eklenir; sabit renk/rozet yerine Türkçe metin yazılır.
        /// </summary>
        public static void ExcelKaydet(GridControl tablo, BelgeBilgisi bilgi, string olusturan, string yol,
            Func<string, object?, string?> gorunenMetin)
        {
            var secenekler = new XlsxExportOptionsEx
            {
                ExportType = ExportType.DataAware,
                SheetName = bilgi.Baslik.Length > 31 ? bilgi.Baslik[..31] : bilgi.Baslik,   // Excel sayfa adı en fazla 31 karakter
                ShowGroupSummaries = DevExpress.Utils.DefaultBoolean.True,
                ShowTotalSummaries = DevExpress.Utils.DefaultBoolean.True,
                DocumentOptions = { Author = olusturan, Title = bilgi.Baslik, Application = UygulamaAdi },
            };

            var sutunSayisi = Math.Max(1, ((DevExpress.XtraGrid.Views.Grid.GridView)tablo.MainView).VisibleColumns.Count);
            secenekler.CustomizeSheetHeader += e =>
            {
                // Başlık satırları sayfanın en üstünden (0. satır) başlar; birleştirme için satır numarası burada sayılır.
                BaslikSatiri(e.ExportContext, 0, bilgi.Baslik, 14, true, TemaRenkleri.Vurgu, sutunSayisi);
                BaslikSatiri(e.ExportContext, 1, bilgi.AltBaslik, 9, false, TemaRenkleri.Gri, sutunSayisi);
                BaslikSatiri(e.ExportContext, 2, bilgi.Ozet, 10, true, Color.Black, sutunSayisi);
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
