using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Raporlar;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Raporlar ekranı: rapor seçilir, tarih aralığı ve proje ile filtrelenir; sonuç tabloda (alt toplamlarla) görünür,
    /// PDF'e / Excel'e aktarılır ya da yazdırılır.
    /// <para>
    /// Ekran hiçbir raporu ADIYLA bilmez: yalnızca soyut <see cref="Rapor"/> türüyle çalışır (POLİMORFİZM). Sütunlar raporun
    /// <see cref="Rapor.Kolonlar"/> tanımından kurulur; yeni rapor eklemek bu ekranı değiştirmez.
    /// Bu ekran kayıt değiştirmez: <see cref="ListeKontrolu"/> yeniden kullanılır (bileşim), Yeni/Düzenle/Sil gizlenir.
    /// </para>
    /// </summary>
    public class RaporlarView : XtraUserControl
    {
        readonly RaporServisi servis;
        readonly OturumBilgisi oturum;

        readonly ListeKontrolu Liste = new();
        readonly ComboBoxEdit _raporKutusu = new();
        readonly DateEdit _baslangic = new();
        readonly DateEdit _bitis = new();
        readonly ImageComboBoxEdit _projeKutusu = new();
        readonly SimpleButton _uygulaDugmesi = new();
        readonly SimpleButton _temizleDugmesi = new();
        readonly LabelControl _bilgiEtiketi = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical };
        readonly PanelControl _bilgiPaneli = new() { BorderStyle = BorderStyles.NoBorder };
        readonly SimpleButton _pdfDugmesi, _excelDugmesi, _yazdirDugmesi;
        readonly ZorunluAlanKontrolu _uyarilar;

        /// <summary>Raporların ham verisi: bir kez yüklenir, filtre değişince yeniden yüklenmez (Yenile ile tazelenir).</summary>
        RaporKaynagi? _kaynak;

        /// <summary>Ekranda gösterilen son rapor sonucu (dışa aktarma bunu kullanır).</summary>
        RaporSonucu? _sonuc;

        bool _baslatildi;

        public RaporlarView(RaporServisi servis, OturumBilgisi oturum)
        {
            this.servis = servis;
            this.oturum = oturum;
            _uyarilar = new ZorunluAlanKontrolu(this);

            Liste.Baslik = "Raporlar";
            Liste.CrudDugmeleriniGizle();
            Liste.YenileIstendi += async (_, _) => await KaynagiYukleAsync();
            _pdfDugmesi = Liste.EkDugmeEkle("PDF'e Aktar", "svgimages/export/exporttopdf.svg", async (_, _) => await DisaAktarAsync(Bicim.Pdf), 130);
            _excelDugmesi = Liste.EkDugmeEkle("Excel'e Aktar", "svgimages/export/exporttoxlsx.svg", async (_, _) => await DisaAktarAsync(Bicim.Excel), 140);
            _yazdirDugmesi = Liste.EkDugmeEkle("Yazdır", "svgimages/print/print.svg", (_, _) => Yazdir(), 110);

            Liste.Gorunum.OptionsView.ShowFooter = true;   // alt toplam satırı
            // Sütun filtre düğmesi yok (arama kutusu ve rapor filtresi var): başlıkta yer kaplamasın, başlık kesilmesin.
            Liste.Gorunum.OptionsCustomization.AllowFilter = false;
            // Aktarma düğmeleri yalnızca tabloda satır varken açık (arama metni satırları süzünce de güncellenir).
            Liste.Gorunum.RowCountChanged += (_, _) => AktarmaDugmeleriniGuncelle();
            Liste.Gorunum.CustomSummaryCalculate += BosOlmayanlarinOrtalamasi;
            Liste.Gorunum.OptionsFind.FindNullPrompt = "Rapor satırlarında ara...";
            Controls.Add(Liste);

            Liste.UstBolumEkle(FiltreCubuguKur());
            Liste.UstBolumEkle(BilgiPaneliKur(), dugmelerinAltina: true);
        }

        int Ol(int piksel) => LogicalToDeviceUnits(piksel);

        // ------------------------------------------------------------ Yerleşim

        /// <summary>
        /// Başlığın altındaki filtre çubuğu: Rapor · Başlangıç · Bitiş · Proje · Uygula · Temizle.
        /// Pencere daralınca alt satıra kayar (AutoSize + WrapContents); etiket ile kutusu bir grup olduğundan birbirinden ayrılmaz.
        /// </summary>
        Control FiltreCubuguKur()
        {
            var cubuk = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(Ol(16), Ol(2), Ol(16), Ol(4)),
                WrapContents = true,
                AutoScroll = false,
            };

            _raporKutusu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // yalnızca listeden seçilir
            _raporKutusu.Properties.Items.AddRange(servis.Raporlar.ToArray());          // ToString() = raporun adı
            _raporKutusu.Width = Ol(200);
            _raporKutusu.SelectedIndexChanged += (_, _) => Uygula();

            foreach (var tarih in new[] { _baslangic, _bitis })
            {
                tarih.Width = Ol(120);
                tarih.Properties.NullText = "Seçilmedi";
                tarih.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
                tarih.Properties.DisplayFormat.FormatType = FormatType.DateTime;
                tarih.Properties.EditFormat.FormatString = "dd.MM.yyyy";
                tarih.Properties.EditFormat.FormatType = FormatType.DateTime;
                tarih.Properties.Mask.EditMask = "dd.MM.yyyy";
                tarih.Properties.ShowClear = true;
                tarih.Properties.AllowNullInput = DefaultBoolean.True;
                tarih.EditValue = null;   // boş = sınır yok (DateEdit kendiliğinden bugünü göstermesin)
            }

            _projeKutusu.Width = Ol(200);
            _projeKutusu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _uygulaDugmesi.Text = "Uygula";
            _uygulaDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/dashboards/editfilter.svg");
            _temizleDugmesi.Text = "Temizle";
            _temizleDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/dashboards/clearfilter.svg");
            foreach (var d in new[] { _uygulaDugmesi, _temizleDugmesi })
            {
                d.Size = new Size(Ol(100), Ol(28));
                d.ImageOptions.SvgImageSize = new Size(Ol(16), Ol(16));
                d.Margin = new Padding(0, Ol(3), Ol(8), Ol(4));
            }
            _uygulaDugmesi.Click += (_, _) => Uygula();
            _temizleDugmesi.Click += (_, _) => FiltreyiTemizle();

            cubuk.Controls.AddRange(
            [
                Grup("Rapor:", _raporKutusu),
                Grup("Başlangıç:", _baslangic),
                Grup("Bitiş:", _bitis),
                Grup("Proje:", _projeKutusu),
                Grup(null, _uygulaDugmesi, _temizleDugmesi),
            ]);
            return cubuk;
        }

        /// <summary>Etiket + kontrol(ler)i tek parça yapar: filtre çubuğu alt satıra kayınca etiket kutusundan ayrılmaz.</summary>
        Control Grup(string? etiket, params Control[] kontroller)
        {
            var grup = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0, 0, Ol(12), 0),
                Padding = Padding.Empty,
            };
            if (etiket is not null)
                grup.Controls.Add(new LabelControl
                {
                    Text = etiket,
                    AutoSizeMode = LabelAutoSizeMode.Horizontal,
                    Margin = new Padding(0, Ol(10), Ol(6), 0),   // yazı, kutunun yazısıyla aynı hizada
                });
            foreach (var k in kontroller)
            {
                if (k is BaseEdit) k.Margin = new Padding(0, Ol(4), 0, Ol(4));
                grup.Controls.Add(k);
            }
            return grup;
        }

        /// <summary>Düğmelerin altındaki bilgi alanı: raporun açıklaması, uygulanan filtre ve özetler.</summary>
        Control BilgiPaneliKur()
        {
            _bilgiPaneli.Padding = new Padding(Ol(18), Ol(2), Ol(16), Ol(4));
            _bilgiEtiketi.Dock = DockStyle.Top;
            _bilgiEtiketi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _bilgiPaneli.Controls.Add(_bilgiEtiketi);
            // Etiket yüksekliği metne göre değişir (pencere daralınca satır kayar): panel de onu izler.
            _bilgiEtiketi.SizeChanged += (_, _) => _bilgiPaneli.Height = _bilgiEtiketi.Height + _bilgiPaneli.Padding.Vertical;
            return _bilgiPaneli;
        }

        // ------------------------------------------------------------ Veri

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_baslatildi) return;
            _baslatildi = true;
            await KaynagiYukleAsync();
        }

        /// <summary>Veriyi veritabanından (servisler üzerinden) yükler, proje listesini doldurur ve raporu yeniden üretir.</summary>
        async Task KaynagiYukleAsync()
        {
            Mesgul(true);
            try
            {
                _kaynak = await servis.KaynakGetirAsync();
            }
            catch (Exception ex) when (ex is VeriErisimException or IsKuraliException)
            {
                _kaynak = null;
                Hata("Rapor verisi yüklenemedi", ex.Message);
            }
            catch (Exception ex)
            {
                _kaynak = null;
                Hata("Rapor verisi yüklenemedi", $"Beklenmeyen bir hata oluştu: {ex.Message}");
            }
            finally
            {
                Mesgul(false);
            }

            ProjeListesiniDoldur();
            if (_raporKutusu.SelectedIndex < 0 && _raporKutusu.Properties.Items.Count > 0)
                _raporKutusu.SelectedIndex = 0;   // SelectedIndexChanged → Uygula
            else
                Uygula();
        }

        void ProjeListesiniDoldur()
        {
            var secili = _projeKutusu.EditValue as int?;
            var ogeler = _projeKutusu.Properties.Items;
            ogeler.BeginUpdate();
            try
            {
                ogeler.Clear();
                ogeler.Add(new ImageComboBoxItem("Tüm projeler", null));
                // Dikkat: ImageComboBoxItem(string, int) sayıyı SİMGE indeksi sanar; değer (object) olarak verilir.
                foreach (var p in (_kaynak?.Projeler ?? []).OrderBy(p => p.Ad))
                    ogeler.Add(new ImageComboBoxItem(p.Ad, (object)p.Id));
            }
            finally { ogeler.EndUpdate(); }
            // Seçili proje silinmişse "Tüm projeler"e döner.
            _projeKutusu.EditValue = secili is int id && _kaynak?.Projeler.Any(p => p.Id == id) == true ? id : null;
            if (_projeKutusu.SelectedIndex < 0) _projeKutusu.SelectedIndex = 0;
        }

        /// <summary>Filtreyi doğrular, seçili raporu çalıştırır ve tabloyu kurar.</summary>
        void Uygula()
        {
            if (_raporKutusu.SelectedItem is not Rapor rapor) return;
            _uyarilar.Temizle();

            RaporFiltresi filtre;
            try
            {
                var projeId = _projeKutusu.EditValue as int?;
                filtre = new RaporFiltresi(
                    _baslangic.EditValue as DateTime?, _bitis.EditValue as DateTime?, projeId,
                    projeId is null ? null : _projeKutusu.Text);
            }
            catch (DogrulamaException ex)
            {
                // Geçersiz filtre (bitiş < başlangıç): rapor değişmez, alan işaretlenir ve kullanıcı uyarılır.
                _uyarilar.HataGoster(_bitis, ex.Message);
                Uyari(ex.Message);
                return;
            }

            _sonuc = _kaynak is null ? null : rapor.Olustur(_kaynak, filtre);
            TabloyuKur(rapor, _sonuc);
            BilgiyiGuncelle(rapor, _sonuc);
            Mesgul(false);
        }

        void FiltreyiTemizle()
        {
            _baslangic.EditValue = null;
            _bitis.EditValue = null;
            _projeKutusu.SelectedIndex = 0;
            Liste.Gorunum.ApplyFindFilter("");
            Uygula();
        }

        // ------------------------------------------------------------ Tablo

        /// <summary>Sütunları raporun tanımından kurar: başlık, pay, biçim, rozet ve alt toplam.</summary>
        void TabloyuKur(Rapor rapor, RaporSonucu? sonuc)
        {
            var g = Liste.Gorunum;
            g.BeginUpdate();
            try
            {
                Liste.Tablo.DataSource = null;
                g.Columns.Clear();
                foreach (var k in rapor.Kolonlar)
                {
                    var kolon = Liste.KolonEkle(k.Alan, k.Baslik, k.Pay, k.Bicim, k.Sayisal);
                    kolon.MinWidth = Math.Max(kolon.MinWidth, EnDarGenislik(k));
                    if (k.Sayisal) kolon.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
                    OzetEkle(kolon, k);
                    if (RozetDonusturucu(k.Rozet) is { } donustur) g.RozetKolonuYap(kolon, donustur);
                }
            }
            finally { g.EndUpdate(); }

            Liste.BosListeMesaji = sonuc is null
                ? "Rapor verisi yüklenemedi. Tekrar denemek için \"Yenile\" düğmesine tıklayın."
                : rapor.BosMesaj;
            Liste.VeriKaynagiAta(sonuc?.Satirlar ?? []);
        }

        /// <summary>
        /// Sütunun en dar hali: başlığın TAMAMI ve (biçimli sütunlarda) örnek bir değer sığmalı. Böylece başlık asla "Epo…",
        /// tarih "19.12.…", alt toplam "24,2…" diye kesilmez. Serbest metin (proje adı vb.) daralınca "…" ile kısalır.
        /// (Raporların sütunları, en küçük ana pencerede bu genişliklerin toplamı sığacak şekilde seçildi.)
        /// </summary>
        int EnDarGenislik(RaporKolonu k)
        {
            var g = Liste.Gorunum.PaintAppearance;
            var baslik = TextRenderer.MeasureText(k.Baslik, g.HeaderPanel.GetFont()).Width + Ol(24);   // iç boşluk + sıralama oku
            if (k.Bicim is null) return baslik;

            object ornek = !k.Sayisal ? new DateTime(2026, 12, 28, 23, 59, 0)
                : k.Bicim.Contains('P') ? 0.99
                : k.Bicim.Contains('E') ? 0.0002
                : k.Ozet == RaporOzetTuru.Topla ? 9999.9 : 999.9;
            var deger = TextRenderer.MeasureText(string.Format($"{{0:{k.Bicim}}}", ornek), g.Row.GetFont()).Width
                        + Ol(k.Ozet == RaporOzetTuru.Yok ? 16 : 28);   // alt toplam kutusunun kenarları daha geniş
            return Math.Max(baslik, deger);
        }

        /// <summary>Alt toplam satırı: Say → "5 kayıt", Topla → toplam, Ortalama → ortalama (sütunun biçimiyle).</summary>
        static void OzetEkle(GridColumn kolon, RaporKolonu k)
        {
            var bicim = k.Bicim is null ? "{0}" : $"{{0:{k.Bicim}}}";
            GridColumnSummaryItem? ozet = k.Ozet switch
            {
                RaporOzetTuru.Say => new(SummaryItemType.Count, k.Alan, "{0} kayıt"),
                RaporOzetTuru.Topla => new(SummaryItemType.Sum, k.Alan, bicim),
                // Hazır "Average" boş (null) hücreleri 0 sayıyor (ör. bitmemiş işin loss düşüşü): ortalama elle hesaplanır.
                RaporOzetTuru.Ortalama => new(SummaryItemType.Custom, k.Alan, bicim),
                _ => null,
            };
            if (ozet is not null) kolon.Summary.Add(ozet);
        }

        /// <summary>
        /// Özel alt toplam: yalnızca DOLU hücrelerin ortalaması (raporun üstündeki özetle aynı sonucu verir).
        /// DevExpress her satır için "Calculate" adımını, en sonda "Finalize" adımını çağırır.
        /// </summary>
        void BosOlmayanlarinOrtalamasi(object sender, CustomSummaryEventArgs e)
        {
            switch (e.SummaryProcess)
            {
                case CustomSummaryProcess.Start:
                    _ortToplam = 0; _ortSayi = 0;
                    break;
                case CustomSummaryProcess.Calculate when e.FieldValue is double d:
                    _ortToplam += d; _ortSayi++;
                    break;
                case CustomSummaryProcess.Finalize:
                    e.TotalValue = _ortSayi == 0 ? null : _ortToplam / _ortSayi;
                    break;
            }
        }
        double _ortToplam;
        int _ortSayi;

        /// <summary>Raporun rozet türünü renkli etikete çevirir. Renkler yalnızca <see cref="TemaRenkleri"/>'nden gelir.</summary>
        static Func<object?, Rozet?>? RozetDonusturucu(RaporRozeti tur) => tur switch
        {
            RaporRozeti.EgitimDurumu => v => v is EgitimDurumu d ? TemaRenkleri.EgitimDurumuRozeti(d) : null,
            RaporRozeti.Strateji => v => v is OneriStratejisi s ? TemaRenkleri.StratejiRozeti(s) : null,
            // Başlık zaten "Analiz": rozet kısa yazılır, rengi yine TemaRenkleri'nden (yeşil / gri).
            RaporRozeti.Analiz => v => v is bool b ? TemaRenkleri.AnalizRozeti(b) with { Metin = b ? "Tamam" : "Bekliyor" } : null,
            _ => null,
        };

        /// <summary>Excel hücresinde görünecek metin: rozetler ve enum/bool değerleri Türkçe yazılır (diğerleri null: değer olduğu gibi).</summary>
        string? ExcelMetni(string alan, object? deger)
        {
            var kolon = _sonuc?.Rapor.Kolonlar.FirstOrDefault(k => k.Alan == alan);
            if (kolon is not null && RozetDonusturucu(kolon.Rozet) is { } donustur && donustur(deger) is { } rozet)
                return rozet.Metin;
            return deger switch
            {
                Enum e => e.GorunenAd(),
                bool b => b ? "Evet" : "Hayır",
                _ => null,
            };
        }

        /// <summary>Raporun açıklaması, filtre ve özetler (özet değerleri vurgu renginde).</summary>
        void BilgiyiGuncelle(Rapor rapor, RaporSonucu? sonuc)
        {
            var vurgu = RenkHtml(TemaRenkleri.Vurgu);
            var metin = $"{Html(rapor.Aciklama)} <color={GriHtml}>Tarih filtresi {Html(rapor.TarihAlani)} üzerinden uygulanır.</color>";
            if (sonuc is not null)
            {
                metin += $"<br><color={GriHtml}>{Html(sonuc.Filtre.Aciklama)}</color>   " + string.Join("   ",
                    sonuc.Ozetler.Select(o => $"{Html(o.Baslik)}: <b><color={vurgu}>{Html(o.Deger)}</color></b>"));
            }
            _bilgiEtiketi.Text = metin;
        }

        // ------------------------------------------------------------ Dışa aktarma

        enum Bicim { Pdf, Excel }

        string Olusturan => oturum.AktifKullanici?.AdSoyad ?? "-";

        string? AramaMetni => Liste.Gorunum.FindFilterText;

        /// <summary>Raporu dosyaya yazar. Dosya Windows'un standart kaydetme penceresinde seçilir.</summary>
        async Task DisaAktarAsync(Bicim bicim)
        {
            if (!AktarilabilirMi()) return;
            var s = _sonuc!;

            using var dialog = new SaveFileDialog
            {
                Title = bicim == Bicim.Pdf ? "Raporu PDF olarak kaydet" : "Raporu Excel dosyası olarak kaydet",
                Filter = bicim == Bicim.Pdf ? "PDF dosyası (*.pdf)|*.pdf" : "Excel çalışma kitabı (*.xlsx)|*.xlsx",
                FileName = $"{s.Rapor.DosyaAdi}-{s.Zaman:yyyyMMdd-HHmm}",
                OverwritePrompt = true,
                AddExtension = true,
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            var yol = dialog.FileName;

            Mesgul(true);
            try
            {
                // Tablo arayüz iş parçacığına bağlıdır; dışa aktarma burada (arayüz iş parçacığında) çalışır, imleç bekleme gösterir.
                await Task.Yield();   // düğmelerin kilitlenmesi ekrana yansısın
                UseWaitCursor = true;
                if (bicim == Bicim.Pdf) RaporYazdirici.PdfKaydet(Liste.Tablo, s, Olusturan, AramaMetni, yol);
                else RaporYazdirici.ExcelKaydet(Liste.Tablo, s, Olusturan, AramaMetni, yol, ExcelMetni);
            }
            catch (IOException ex)
            {
                Hata("Rapor kaydedilemedi", $"Dosya yazılamadı. Dosya başka bir programda (ör. Excel / PDF okuyucu) açık olabilir.\n\n{ex.Message}");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Hata("Rapor kaydedilemedi", "Bu klasöre yazma izniniz yok. Başka bir klasör seçin.");
                return;
            }
            catch (Exception ex)
            {
                Hata("Rapor kaydedilemedi", $"Beklenmeyen bir hata oluştu: {ex.Message}");
                return;
            }
            finally
            {
                UseWaitCursor = false;
                Mesgul(false);
            }

            var ac = XtraMessageBox.Show(FindForm(), $"Rapor kaydedildi:\n{yol}\n\nDosya şimdi açılsın mı?", "Rapor kaydedildi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (ac == DialogResult.Yes) DosyayiAc(yol);
        }

        void Yazdir()
        {
            if (!AktarilabilirMi()) return;
            try
            {
                RaporYazdirici.Yazdir(Liste.Tablo, _sonuc!, Olusturan, AramaMetni);
            }
            catch (Exception ex)
            {
                Hata("Yazdırılamadı", $"Rapor yazıcıya gönderilemedi: {ex.Message}");
            }
        }

        /// <summary>Boş ya da yüklenemeyen rapor dışa aktarılmaz (anlamsız boş belge yerine uyarı).</summary>
        bool AktarilabilirMi()
        {
            if (_sonuc is null)
            {
                Uyari("Rapor verisi yüklenemedi. Önce \"Yenile\" ile tekrar deneyin.");
                return false;
            }
            if (Liste.Gorunum.RowCount == 0)
            {
                Uyari("Aktarılacak satır yok. Filtreyi ya da arama metnini değiştirip tekrar deneyin.");
                return false;
            }
            return true;
        }

        void DosyayiAc(string yol)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(yol) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Hata("Dosya açılamadı", $"Bu dosyayı açacak bir program bulunamadı olabilir.\n\n{ex.Message}");
            }
        }

        // ------------------------------------------------------------ Yardımcılar

        void Mesgul(bool mesgul)
        {
            Liste.Mesgul(mesgul);
            _uygulaDugmesi.Enabled = _temizleDugmesi.Enabled = _raporKutusu.Enabled = !mesgul;
            _mesgul = mesgul;
            AktarmaDugmeleriniGuncelle();
        }

        bool _mesgul;

        void AktarmaDugmeleriniGuncelle()
        {
            var aktarilabilir = !_mesgul && _sonuc is not null && Liste.Gorunum.RowCount > 0;
            _pdfDugmesi.Enabled = _excelDugmesi.Enabled = _yazdirDugmesi.Enabled = aktarilabilir;
        }

        void Uyari(string mesaj) =>
            XtraMessageBox.Show(FindForm(), mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        void Hata(string baslik, string mesaj) =>
            XtraMessageBox.Show(FindForm(), mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
