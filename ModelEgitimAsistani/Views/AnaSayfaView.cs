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

        /// <summary>Tüm içerik bu kaydırılabilir sayfanın içindedir: pencere küçükse ezilmek yerine dikey kaydırılır.</summary>
        readonly XtraScrollableControl _sayfa = new() { Dock = DockStyle.Fill };
        readonly LabelControl _baslik = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical };
        readonly OzetKarti _kartProje = new("Toplam Proje", "svgimages/business objects/bo_folder.svg");
        readonly OzetKarti _kartVeri = new("Veri Seti", "svgimages/dashboards/newdatasource.svg");
        readonly OzetKarti _kartBekleyen = new("Bekleyen Eğitim", "svgimages/icon builder/actions_clock.svg");
        readonly OzetKarti _kartBiten = new("Tamamlanan Eğitim", "svgimages/icon builder/actions_checkcircled.svg");
        readonly OzetKarti[] _kartlar;
        readonly ChartControl _durumGrafigi = new();
        readonly ChartControl _yontemGrafigi = new();
        readonly ChartControl _modelGrafigi = new();
        readonly GroupControl _durumPaneli, _yontemPaneli, _modelPaneli, _islemPaneli;
        readonly GridControl _tablo = new();
        readonly GridView _gorunum;

        // ---- Yerleşim ölçüleri (mantıksal piksel; LogicalToDeviceUnits ile %125 ekrana büyütülür)
        const int Kenar = 24, Ust = 16, Alt = 20, Bosluk = 16;
        const int KartYuksekligi = 108;
        const int GrafikEnKucukGenislik = 300, GrafikEnKucukYukseklik = 260;
        const int ListeEnKucukYukseklik = 230;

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
            Controls.Add(_sayfa);

            _baslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;   // HTML'deki <br> ancak sözcük kaydırma açıkken alt satıra geçer
            _sayfa.Controls.Add(_baslik);

            // ---- Kartlar: tıklanınca ilgili ekran
            _kartlar = [_kartProje, _kartVeri, _kartBekleyen, _kartBiten];
            KartBagla(_kartProje, typeof(ProjelerView));
            KartBagla(_kartVeri, typeof(VeriSetleriView));
            KartBagla(_kartBekleyen, typeof(EgitimIsleriView));
            KartBagla(_kartBiten, typeof(EgitimIsleriView));
            _sayfa.Controls.AddRange(_kartlar);

            // ---- Grafikler
            HalkaGrafigiHazirla(_durumGrafigi, "Henüz eğitim işi yok.");
            HalkaGrafigiHazirla(_yontemGrafigi, "Henüz öneri yok.");
            CubukGrafigiHazirla(_modelGrafigi);
            _durumPaneli = Panel("Eğitim durumları", _durumGrafigi);
            _yontemPaneli = Panel("Öneri yöntemleri", _yontemGrafigi);
            _modelPaneli = Panel("En çok önerilen modeller", _modelGrafigi);

            // ---- Son işlemler
            _gorunum = SonIslemlerTablosunuHazirla();
            _islemPaneli = Panel("Son işlemler", _tablo);
            _sayfa.Controls.AddRange([_durumPaneli, _yontemPaneli, _modelPaneli, _islemPaneli]);

            _sayfa.ClientSizeChanged += (_, _) => Yerlesim();

            // ---- Yenileme: görünür olunca, eğitim olaylarında ve göreli zamanlar ("5 dk önce") eskimesin diye dakikada bir
            yonetici.Ilerledi += YoneticiOlayi;
            yonetici.DurumDegisti += YoneticiOlayi;
            _zamanlayici.Tick += async (_, _) =>
            {
                if (DateTime.Now - _sonYenileme > TimeSpan.FromMinutes(1)) _degisti = true;
                await YenileAsync();
            };
            VisibleChanged += async (_, _) => { if (Visible) { _degisti = true; await YenileAsync(); } };
            HandleCreated += (_, _) => { Yerlesim(); _zamanlayici.Start(); };
        }

        // ------------------------------------------------------------ duyarlı yerleşim

        int _yerlesimDerinligi;

        /// <summary>
        /// Duyarlı (responsive) yerleşim: her boyut değişiminde kontrollerin yeri hesaplanır.
        ///  - Kartlar: 4 yan yana sığıyorsa 4, yoksa 2x2, çok darsa alt alta. Kart başlığı hiçbir zaman kesilmez
        ///    (<see cref="OzetKarti.EnKucukGenislik"/>'ten dar kart yapılmaz).
        ///  - Grafikler: 3 yan yana; sığmazsa iki halka yan yana + model grafiği altta; o da sığmazsa alt alta.
        ///    Grafikler en küçük boyutun altına inmez.
        ///  - Son işlemler kalan yüksekliği doldurur. Hepsi sığmazsa sayfa dikey kaydırılır (AutoScrollMinSize).
        /// </summary>
        void Yerlesim()
        {
            if (!IsHandleCreated || _yerlesimDerinligi > 2) return;
            _yerlesimDerinligi++;
            try
            {
                int Px(int v) => LogicalToDeviceUnits(v);
                var bosluk = Px(Bosluk);
                var sayfaGenisligi = _sayfa.ClientSize.Width;
                var sayfaYuksekligi = _sayfa.ClientSize.Height;
                var x0 = Px(Kenar);
                var w = Math.Max(Px(200), sayfaGenisligi - 2 * x0);
                var kaydirma = _sayfa.AutoScrollPosition.Y;   // sayfa kaydırılmışsa negatif
                var y = Px(Ust);

                // Başlık: genişlik verilir, yüksekliği metne göre kendisi hesaplar (dar pencerede 2-3 satır olabilir).
                _baslik.Width = w;
                _baslik.Location = new Point(x0, y + kaydirma);
                y += _baslik.Height + bosluk;

                // Kartlar
                var kartSutun = SutunSayisi(w, _kartlar.Max(k => k.EnKucukGenislik), bosluk, 4, 2, 1);
                var kartGenisligi = (w - (kartSutun - 1) * bosluk) / kartSutun;
                var kartYuksekligi = Px(KartYuksekligi);
                for (var i = 0; i < _kartlar.Length; i++)
                    _kartlar[i].Bounds = new Rectangle(x0 + i % kartSutun * (kartGenisligi + bosluk),
                        y + i / kartSutun * (kartYuksekligi + bosluk) + kaydirma, kartGenisligi, kartYuksekligi);
                y += (_kartlar.Length + kartSutun - 1) / kartSutun * (kartYuksekligi + bosluk);

                // Grafikler
                var grafikSutun = SutunSayisi(w, Px(GrafikEnKucukGenislik), bosluk, 3, 2, 1);
                int grafikYuksekligi;
                if (grafikSutun == 3)
                {
                    // Tek satır: kalan yüksekliğin yarısından biraz fazlası (liste için en az yer bırakarak), en az alt sınır.
                    var kalan = sayfaYuksekligi - y - bosluk - Px(ListeEnKucukYukseklik) - Px(Alt);
                    grafikYuksekligi = Math.Max(Px(GrafikEnKucukYukseklik), Math.Min(kalan, (sayfaYuksekligi - y) * 55 / 100));
                    var gw = (w - 2 * bosluk) / 3;
                    _durumPaneli.Bounds = new Rectangle(x0, y + kaydirma, gw, grafikYuksekligi);
                    _yontemPaneli.Bounds = new Rectangle(x0 + gw + bosluk, y + kaydirma, gw, grafikYuksekligi);
                    _modelPaneli.Bounds = new Rectangle(x0 + 2 * (gw + bosluk), y + kaydirma, w - 2 * (gw + bosluk), grafikYuksekligi);
                    y += grafikYuksekligi + bosluk;
                }
                else
                {
                    grafikYuksekligi = Px(GrafikEnKucukYukseklik + 20);
                    var gw = grafikSutun == 2 ? (w - bosluk) / 2 : w;
                    _durumPaneli.Bounds = new Rectangle(x0, y + kaydirma, gw, grafikYuksekligi);
                    if (grafikSutun == 2)
                        _yontemPaneli.Bounds = new Rectangle(x0 + gw + bosluk, y + kaydirma, w - gw - bosluk, grafikYuksekligi);
                    else
                    {
                        y += grafikYuksekligi + bosluk;
                        _yontemPaneli.Bounds = new Rectangle(x0, y + kaydirma, w, grafikYuksekligi);
                    }
                    y += grafikYuksekligi + bosluk;
                    _modelPaneli.Bounds = new Rectangle(x0, y + kaydirma, w, grafikYuksekligi);
                    y += grafikYuksekligi + bosluk;
                }

                // Son işlemler: kalan yeri doldurur ama en az alt sınır kadar
                var listeYuksekligi = Math.Max(Px(ListeEnKucukYukseklik), sayfaYuksekligi - y - Px(Alt));
                _islemPaneli.Bounds = new Rectangle(x0, y + kaydirma, w, listeYuksekligi);
                y += listeYuksekligi + Px(Alt);

                // İçerik sayfadan uzunsa dikey kaydırma çubuğu çıkar (genişlik 0: yatay kaydırma hiç olmaz).
                _sayfa.AutoScrollMinSize = new Size(0, y);

                // Kaydırma çubuğu çıktı/kalktıysa kullanılabilir genişlik değişti: bir kez daha hesapla.
                if (_sayfa.ClientSize.Width != sayfaGenisligi || _sayfa.ClientSize.Height != sayfaYuksekligi)
                    Yerlesim();
            }
            finally
            {
                _yerlesimDerinligi--;
            }
        }

        /// <summary>Seçeneklerden (ör. 4, 2, 1) genişliğe sığan EN BÜYÜK sütun sayısı; hiçbiri sığmazsa sonuncusu.</summary>
        static int SutunSayisi(int genislik, int enKucuk, int bosluk, params int[] secenekler) =>
            secenekler.FirstOrDefault(n => n * enKucuk + (n - 1) * bosluk <= genislik, secenekler[^1]);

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
            var panel = new GroupControl { Text = baslik };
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

        void HalkaGrafigiHazirla(ChartControl grafik, string bosMetin)
        {
            GrafikOrtak(grafik, bosMetin);
            grafik.Legend.Visibility = DefaultBoolean.True;
            grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            grafik.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            grafik.Legend.Direction = LegendDirection.LeftToRight;
            grafik.Legend.Border.Visibility = DefaultBoolean.False;
            grafik.Legend.BackColor = Color.Transparent;
            grafik.Legend.MaxVerticalPercentage = 30;   // açıklama (legend) grafiği ezmesin; sığmazsa kendisi kısalır
            grafik.SizeChanged += (_, _) => MerkezYazisiniOlcekle(grafik);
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
            // Zaman sütunu en uzun biçime ("14.12.2026 15:00") göre sabit genişlikte: hiçbir boyutta kesilmez.
            zaman.OptionsColumn.FixedWidth = true;
            zaman.Width = TextRenderer.MeasureText("00.00.0000 00:00", AppearanceObject.DefaultFont).Width + LogicalToDeviceUnits(20);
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

            Yerlesim();   // başlık metni değişti: yüksekliği (1-3 satır) değişmiş olabilir

            // ---- Son işlemler (seçim korunur)
            var secili = _gorunum.FocusedRowHandle;
            _tablo.DataSource = o.SonIslemler.Select(s => new Satir(AnaSayfaServisi.GoreceZaman(s.Zaman), s.Tur, s.Aciklama)).ToList();
            if (secili >= 0 && secili < _gorunum.RowCount) _gorunum.FocusedRowHandle = secili;
        }

        /// <summary>Halka (doughnut) grafiği: sıfır olan dilim çizilmez; ortada toplam yazar. Hepsi sıfırsa boş metin görünür.</summary>
        void HalkaDoldur(ChartControl grafik, string birim, (string Ad, int Sayi, Color Renk)[] dilimler)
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
            MerkezYazisiniOlcekle(grafik);
        }

        /// <summary>
        /// Halkanın ortasındaki toplam yazısı halkanın boyutuyla orantılı olsun (küçük grafikte taşmasın, büyükte kaybolmasın).
        /// Halkanın çapı grafiğin kısa kenarından (alttaki açıklama payı düşülerek) tahmin edilir; yazı deliğe iki satır sığacak boyda.
        /// </summary>
        void MerkezYazisiniOlcekle(ChartControl grafik)
        {
            if (grafik.Series.Count == 0 || grafik.Series[0].View is not DoughnutSeriesView gorunum) return;
            var cap = Math.Min(grafik.Width, grafik.Height - LogicalToDeviceUnits(40)) * 0.85;
            var delik = cap * gorunum.HoleRadiusPercent / 100.0;
            var piksel = (float)Math.Clamp(delik / 4.4, LogicalToDeviceUnits(9), LogicalToDeviceUnits(26));
            gorunum.TotalLabel.Font = new Font(AppearanceObject.DefaultFont.FontFamily, piksel, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        /// <summary>"Qwen2.5-Coder-1.5B-Instruct" → "Qwen2.5-Coder-1.5B": eksende yer kazanmak için (ipucunda tam ad var).</summary>
        static string KisaModelAdi(string ad) => ad.EndsWith("-Instruct", StringComparison.Ordinal) ? ad[..^"-Instruct".Length] : ad;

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
                    seri.Points.Add(new SeriesPoint(KisaModelAdi(d.Ad), d.Sayi) { ToolTipHint = $"{d.Ad}: {d.Sayi} öneri" });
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
                seri.ToolTipPointPattern = "{HINT}";   // ipucunda modelin TAM adı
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
                diyagram.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;   // dar grafikte de model adları görünsün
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
