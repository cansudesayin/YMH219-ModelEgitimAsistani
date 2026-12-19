using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Egitim;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Ana sayfa (uygulama açılınca ilk görülen ekran):
    ///  - karşılama başlığı ve tek cümlelik özet,
    ///  - 4 özet kartı (Toplam Proje, Veri Seti, Bekleyen Eğitim, Tamamlanan Eğitim) — tıklanınca ilgili ekran açılır,
    ///  - 3 grafik: eğitim durumları, öneri yöntemleri (yapay zekâ / kural tabanlı), en çok önerilen modeller,
    ///  - son işlemler listesi (çift tıklayınca ilgili ekran).
    /// Veriyi <see cref="AnaSayfaServisi"/> hazırlar; ekran yalnızca gösterir. Eğitim sürerken kartlar ve grafikler
    /// <see cref="EgitimYoneticisi"/> olaylarıyla canlı yenilenir (Gözlemci deseni).
    /// </summary>
    public class AnaSayfaView : XtraUserControl
    {
        static readonly CultureInfo Tr = new("tr-TR");

        readonly AnaSayfaServisi servis;
        readonly EgitimYoneticisi yonetici;

        readonly LabelControl _baslik = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };
        readonly OzetKarti _kartProje = new("Toplam Proje", "svgimages/business objects/bo_folder.svg");
        readonly OzetKarti _kartVeri = new("Veri Seti", "svgimages/dashboards/newdatasource.svg");
        readonly OzetKarti _kartBekleyen = new("Bekleyen Eğitim", "svgimages/icon builder/actions_clock.svg");
        readonly OzetKarti _kartBiten = new("Tamamlanan Eğitim", "svgimages/icon builder/actions_checkcircled.svg");
        readonly ChartControl _durumGrafigi = new();
        readonly ChartControl _yontemGrafigi = new();
        readonly ChartControl _modelGrafigi = new();
        readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
        readonly GridView _gorunum;

        /// <summary>Yönetici olayı gelince işaretlenir; zamanlayıcı en fazla saniyede bir yeniler (ana sayfa için yeterli).</summary>
        readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 1000 };
        volatile bool _degisti = true;
        bool _yenileniyor;
        DateTime _sonYenileme;

        /// <summary>Son işlemler tablosunun satırı (yalnızca gösterim için).</summary>
        sealed record Satir(string Zaman, SonIslemTuru Tur, string Aciklama);

        public AnaSayfaView(AnaSayfaServisi servis, EgitimYoneticisi yonetici)
        {
            this.servis = servis;
            this.yonetici = yonetici;
            Padding = new Padding(LogicalToDeviceUnits(24), LogicalToDeviceUnits(16), LogicalToDeviceUnits(24), LogicalToDeviceUnits(20));

            var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(64)));    // başlık
            duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(124)));   // kartlar
            duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 54));                           // grafikler
            duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 46));                           // son işlemler
            Controls.Add(duzen);

            _baslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;   // HTML'deki <br> ancak sözcük kaydırma açıkken alt satıra geçer
            _baslik.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            duzen.Controls.Add(_baslik, 0, 0);

            // ---- Kartlar: tıklanınca ilgili ekran
            KartBagla(_kartProje, typeof(ProjelerView));
            KartBagla(_kartVeri, typeof(VeriSetleriView));
            KartBagla(_kartBekleyen, typeof(EgitimIsleriView));
            KartBagla(_kartBiten, typeof(EgitimIsleriView));
            foreach (var k in new[] { _kartProje, _kartVeri, _kartBekleyen, _kartBiten }) k.Dock = DockStyle.Fill;
            var kartlar = KartIzgarasi(this, 4, [_kartProje, _kartVeri, _kartBekleyen, _kartBiten], bosluk: 16);
            kartlar.Dock = DockStyle.Fill;
            kartlar.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(16));
            duzen.Controls.Add(kartlar, 0, 1);

            // ---- Grafikler
            HalkaGrafigiHazirla(_durumGrafigi, "Henüz eğitim işi yok.");
            HalkaGrafigiHazirla(_yontemGrafigi, "Henüz öneri yok.");
            CubukGrafigiHazirla(_modelGrafigi);
            var grafikler = KartIzgarasi(this, 3,
            [
                Panel("Eğitim durumları", _durumGrafigi),
                Panel("Öneri yöntemleri", _yontemGrafigi),
                Panel("En çok önerilen modeller", _modelGrafigi),
            ], bosluk: 16);
            grafikler.Dock = DockStyle.Fill;
            grafikler.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(16));
            duzen.Controls.Add(grafikler, 0, 2);

            // ---- Son işlemler
            _gorunum = SonIslemlerTablosunuHazirla();
            var sonIslemler = Panel("Son işlemler", _tablo);
            sonIslemler.Dock = DockStyle.Fill;
            sonIslemler.Margin = Padding.Empty;
            duzen.Controls.Add(sonIslemler, 0, 3);

            // ---- Yenileme: görünür olunca, eğitim olaylarında ve göreli zamanlar ("5 dk önce") eskimesin diye dakikada bir
            yonetici.Ilerledi += YoneticiOlayi;
            yonetici.DurumDegisti += YoneticiOlayi;
            _zamanlayici.Tick += async (_, _) =>
            {
                if (DateTime.Now - _sonYenileme > TimeSpan.FromMinutes(1)) _degisti = true;
                await YenileAsync();
            };
            VisibleChanged += async (_, _) => { if (Visible) { _degisti = true; await YenileAsync(); } };
            HandleCreated += (_, _) => _zamanlayici.Start();
        }

        void YoneticiOlayi(object? sender, EventArgs e) => _degisti = true;   // arka plan iş parçacığı: yalnızca bayrak

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                yonetici.Ilerledi -= YoneticiOlayi;
                yonetici.DurumDegisti -= YoneticiOlayi;
                _zamanlayici.Dispose();
            }
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------ kurulum yardımcıları

        void KartBagla(OzetKarti kart, Type ekran) => kart.Click += (_, _) => EkranaGit(ekran);

        void EkranaGit(Type ekran) => (FindForm() as IEkranGezgini)?.EkranaGit(ekran);

        /// <summary>Başlıklı, ince kenarlıklı panel (grafik ve liste için).</summary>
        GroupControl Panel(string baslik, Control icerik)
        {
            var panel = new GroupControl { Text = baslik, Dock = DockStyle.Fill };
            panel.AppearanceCaption.Font = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size + 1f, FontStyle.Bold);
            icerik.Dock = DockStyle.Fill;
            panel.Controls.Add(icerik);
            return panel;
        }

        static void GrafikOrtak(ChartControl grafik, string bosMetin)
        {
            grafik.BorderOptions.Visibility = DefaultBoolean.False;
            grafik.EmptyChartText.Text = bosMetin;
            grafik.EmptyChartText.TextColor = TemaRenkleri.Gri;
            grafik.SmallChartText.Text = "Grafiği görmek için pencereyi büyütün.";
            grafik.CrosshairEnabled = DefaultBoolean.False;
            grafik.ToolTipEnabled = DefaultBoolean.True;
            grafik.SelectionMode = ElementSelectionMode.None;
        }

        static void HalkaGrafigiHazirla(ChartControl grafik, string bosMetin)
        {
            GrafikOrtak(grafik, bosMetin);
            grafik.Legend.Visibility = DefaultBoolean.True;
            grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            grafik.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            grafik.Legend.Direction = LegendDirection.LeftToRight;
            grafik.Legend.Border.Visibility = DefaultBoolean.False;
            grafik.Legend.BackColor = Color.Transparent;
        }

        static void CubukGrafigiHazirla(ChartControl grafik)
        {
            GrafikOrtak(grafik, "Henüz öneri yok.");
            grafik.Legend.Visibility = DefaultBoolean.False;
        }

        GridView SonIslemlerTablosunuHazirla()
        {
            var g = new GridView(_tablo);
            _tablo.MainView = g;
            g.OptionsBehavior.Editable = false;
            g.OptionsView.ShowGroupPanel = false;
            g.OptionsView.ShowIndicator = false;
            g.OptionsView.ShowColumnHeaders = false;
            g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            g.OptionsView.ColumnAutoWidth = true;
            g.OptionsSelection.EnableAppearanceFocusedCell = false;
            g.OptionsSelection.EnableAppearanceFocusedRow = false;              // ilk satır "seçili" gibi görünmesin
            g.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True; // fare üzerindeki satır vurgulanır (çift tıklanabilir)
            g.FocusRectStyle = DrawFocusRectStyle.None;
            g.OptionsCustomization.AllowSort = false;
            g.OptionsCustomization.AllowFilter = false;
            g.OptionsMenu.EnableColumnMenu = false;
            g.RowHeight = LogicalToDeviceUnits(30);

            var zaman = g.Columns.AddVisible(nameof(Satir.Zaman), "Zaman");
            zaman.Width = 70;
            zaman.AppearanceCell.ForeColor = TemaRenkleri.Gri;
            var tur = g.Columns.AddVisible(nameof(Satir.Tur), "İşlem");
            tur.OptionsColumn.FixedWidth = true;
            tur.Width = LogicalToDeviceUnits(100);
            g.RozetKolonuYap(tur, deger => deger is SonIslemTuru t ? TurRozeti(t) : null);
            var aciklama = g.Columns.AddVisible(nameof(Satir.Aciklama), "Açıklama");
            aciklama.Width = 600;

            g.CustomDrawEmptyForeground += (_, e) =>
            {
                var metin = "Henüz işlem yok. Başlamak için Projeler ekranından bir proje oluşturun.";
                TextRenderer.DrawText(e.Cache.Graphics, metin, AppearanceObject.DefaultFont, e.Bounds, TemaRenkleri.Gri,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            g.DoubleClick += (_, _) =>
            {
                if (g.GetFocusedRow() is Satir s) EkranaGit(TurEkrani(s.Tur));
            };
            return g;
        }

        static Rozet TurRozeti(SonIslemTuru tur) => tur switch
        {
            SonIslemTuru.Proje => new("Proje", TemaRenkleri.Vurgu),
            SonIslemTuru.VeriSeti => new("Veri seti", TemaRenkleri.Vurgu),
            SonIslemTuru.Analiz => new("Analiz", TemaRenkleri.Vurgu),
            SonIslemTuru.Oneri => new("Öneri", TemaRenkleri.Vurgu),
            SonIslemTuru.EgitimOlusturuldu => new("Eğitim", TemaRenkleri.Gri),
            SonIslemTuru.EgitimBasladi => new("Çalışıyor", TemaRenkleri.Turuncu),
            SonIslemTuru.EgitimBitti => new("Bitti", TemaRenkleri.Yesil),
            _ => new("Colab", TemaRenkleri.Vurgu),
        };

        static Type TurEkrani(SonIslemTuru tur) => tur switch
        {
            SonIslemTuru.Proje => typeof(ProjelerView),
            SonIslemTuru.VeriSeti or SonIslemTuru.Analiz => typeof(VeriSetleriView),
            SonIslemTuru.Oneri => typeof(OnerilerView),
            _ => typeof(EgitimIsleriView),
        };

        // ------------------------------------------------------------ veri

        async Task YenileAsync()
        {
            if (!_degisti || _yenileniyor || !Visible || IsDisposed) return;
            _degisti = false;
            _yenileniyor = true;
            try
            {
                var ozet = await servis.OzetGetirAsync();
                if (IsDisposed) return;
                Goster(ozet);
                _sonYenileme = DateTime.Now;
            }
            catch (Exception ex) when (ex is VeriErisimException or IsKuraliException)
            {
                _baslik.Text = $"<size=+10><b>Ana Sayfa</b></size><br><color={RenkHtml(TemaRenkleri.Turuncu)}>" +
                               $"Özet yüklenemedi: {Html(ex.Message)}</color>";
            }
            finally
            {
                _yenileniyor = false;
            }
        }

        void Goster(AnaSayfaOzeti o)
        {
            // ---- Başlık
            var ad = servis.AktifKullanici?.AdSoyad ?? "";
            var tarih = DateTime.Now.ToString("d MMMM yyyy, dddd", Tr);
            var cumle = o.HicVeriYok
                ? "Başlamak için: Projeler → Yeni ile bir proje oluşturun, veri seti ekleyip analiz edin, öneri alın ve eğitimi başlatın."
                : $"{o.ProjeSayisi} projede {o.VeriSetiSayisi} veri seti, {o.OneriSayisi} öneri" +
                  (o.OneriSayisi > 0 ? $" ({o.YapayZekaOnerisi} tanesi yapay zekâ ile)" : "") +
                  $" ve {o.ToplamEgitim} eğitim işi var.";
            _baslik.Text = $"<size=+10><b>Hoş geldiniz, {Html(ad)}</b></size><br><color={GriHtml}>{tarih} · {Html(cumle)}</color>";

            // ---- Kartlar
            _kartProje.Guncelle(o.ProjeSayisi.ToString(Tr), o.EnYeniProje is { } p ? $"en yenisi: {p}" : "Yeni proje oluşturun");
            var bekleyenAnaliz = o.VeriSetiSayisi - o.AnalizEdilenVeriSeti;
            _kartVeri.Guncelle(o.VeriSetiSayisi.ToString(Tr),
                o.VeriSetiSayisi == 0 ? "CSV / JSON / TXT ekleyin"
                : bekleyenAnaliz > 0 ? $"{o.AnalizEdilenVeriSeti} analiz edildi · {bekleyenAnaliz} bekliyor"
                : "hepsi analiz edildi");
            _kartBekleyen.Guncelle(o.BekleyenEgitim.ToString(Tr),
                o.CalisanEgitim > 0 ? $"{o.CalisanEgitim} eğitim şu an çalışıyor" : "çalışan eğitim yok",
                o.CalisanEgitim > 0 ? TemaRenkleri.Turuncu : null);
            _kartBiten.Guncelle(o.TamamlananEgitim.ToString(Tr),
                o.OrtalamaKayipDususu is double d ? $"loss ortalama %{d:0} düştü" : "henüz tamamlanan yok",
                o.OrtalamaKayipDususu is null ? null : TemaRenkleri.Yesil);

            // ---- Grafikler
            HalkaDoldur(_durumGrafigi, "iş",
            [
                ("Bekliyor", o.BekleyenEgitim, TemaRenkleri.Gri),
                ("Çalışıyor", o.CalisanEgitim, TemaRenkleri.Turuncu),
                ("Bitti", o.TamamlananEgitim, TemaRenkleri.Yesil),
            ]);
            HalkaDoldur(_yontemGrafigi, "öneri",
            [
                ("Yapay zekâ (Ollama)", o.YapayZekaOnerisi, TemaRenkleri.Vurgu),
                ("Kural tabanlı", o.OneriSayisi - o.YapayZekaOnerisi, TemaRenkleri.Gri),
            ]);
            CubukDoldur(_modelGrafigi, o.ModelDagilimi);

            // ---- Son işlemler (seçim korunur)
            var secili = _gorunum.FocusedRowHandle;
            _tablo.DataSource = o.SonIslemler.Select(s => new Satir(AnaSayfaServisi.GoreceZaman(s.Zaman), s.Tur, s.Aciklama)).ToList();
            if (secili >= 0 && secili < _gorunum.RowCount) _gorunum.FocusedRowHandle = secili;
        }

        /// <summary>Halka (doughnut) grafiği: sıfır olan dilim çizilmez; ortada toplam yazar. Hepsi sıfırsa boş metin görünür.</summary>
        static void HalkaDoldur(ChartControl grafik, string birim, (string Ad, int Sayi, Color Renk)[] dilimler)
        {
            grafik.BeginInit();
            try
            {
                grafik.Series.Clear();
                if (dilimler.Sum(d => d.Sayi) == 0) return;

                var seri = new Series("Dağılım", ViewType.Doughnut);
                foreach (var (ad, sayi, renk) in dilimler.Where(d => d.Sayi > 0))
                    seri.Points.Add(new SeriesPoint(ad, sayi) { Color = renk });
                seri.LegendTextPattern = "{A}: {V}";
                seri.ToolTipPointPattern = "{A}: {V} ({VP:P0})";
                seri.LabelsVisibility = DefaultBoolean.True;
                seri.Label.TextPattern = "{V}";
                if (seri.Label is DoughnutSeriesLabel etiket)
                {
                    etiket.Position = PieSeriesLabelPosition.Inside;
                    etiket.TextColor = Color.White;
                    etiket.Border.Visibility = DefaultBoolean.False;
                    etiket.BackColor = Color.Transparent;
                    etiket.Font = new Font(AppearanceObject.DefaultFont, FontStyle.Bold);
                }
                var gorunum = (DoughnutSeriesView)seri.View;
                gorunum.HoleRadiusPercent = 58;
                gorunum.TotalLabel.Visible = true;
                gorunum.TotalLabel.TextPattern = "{TV}\n" + birim;
                gorunum.TotalLabel.Font = new Font(AppearanceObject.DefaultFont.FontFamily, AppearanceObject.DefaultFont.Size * 1.6f, FontStyle.Bold);
                gorunum.TotalLabel.TextColor = TemaRenkleri.Yazi;
                // Dilimler arasında ince zemin rengi çizgi; tek dilimde gereksiz bir "dikiş" çizgisi olurdu.
                gorunum.Border.Visibility = seri.Points.Count > 1 ? DefaultBoolean.True : DefaultBoolean.False;
                gorunum.Border.Color = TemaRenkleri.KartZemini;
                gorunum.Border.Thickness = 2;
                grafik.Series.Add(seri);
            }
            finally
            {
                grafik.EndInit();
            }
        }

        /// <summary>Yatay çubuk grafiği (en çok önerilen modeller); en büyük üstte.</summary>
        static void CubukDoldur(ChartControl grafik, IReadOnlyList<GrafikDegeri> degerler)
        {
            grafik.BeginInit();
            try
            {
                grafik.Series.Clear();
                if (degerler.Count == 0) return;

                var seri = new Series("Öneri sayısı", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
                foreach (var d in degerler.Reverse())   // döndürülmüş grafikte ilk nokta en altta çizilir
                    seri.Points.Add(new SeriesPoint(d.Ad, d.Sayi));
                var gorunum = (SideBySideBarSeriesView)seri.View;
                gorunum.Color = TemaRenkleri.Vurgu;
                gorunum.FillStyle.FillMode = FillMode.Solid;
                gorunum.Border.Visibility = DefaultBoolean.False;
                gorunum.BarWidth = 0.6 * Math.Min(1, degerler.Count / 3.0);   // az çubukta aşırı kalın görünmesin
                seri.LabelsVisibility = DefaultBoolean.True;
                seri.Label.TextPattern = "{V}";
                if (seri.Label is SideBySideBarSeriesLabel etiket)
                {
                    etiket.Position = BarSeriesLabelPosition.TopInside;
                    etiket.TextColor = Color.White;
                    etiket.BackColor = Color.Transparent;
                    etiket.Border.Visibility = DefaultBoolean.False;
                    etiket.Font = new Font(AppearanceObject.DefaultFont, FontStyle.Bold);
                }
                seri.ToolTipPointPattern = "{A}: {V} öneri";
                grafik.Series.Add(seri);
            }
            finally
            {
                grafik.EndInit();
            }

            // Diyagram ancak seri eklendikten sonra (EndInit) oluşur; ayarları ondan sonra yapılır.
            if (grafik.Diagram is XYDiagram diyagram)
            {
                diyagram.Rotated = true;
                diyagram.AxisY.Visibility = DefaultBoolean.False;
                diyagram.AxisY.GridLines.Visible = false;
                diyagram.AxisX.Tickmarks.Visible = false;
                diyagram.AxisX.Tickmarks.MinorVisible = false;
                diyagram.AxisX.Color = TemaRenkleri.Kenarlik;
                diyagram.DefaultPane.BorderVisible = false;
                diyagram.AxisY.WholeRange.AlwaysShowZeroLevel = true;
                diyagram.AxisY.WholeRange.SideMarginsValue = degerler.Max(x => x.Sayi) * 0.15;   // sağda etiket için pay
            }
        }
    }
}
