using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Egitim;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Eğitim ekranı (bir eğitim işi için): canlı ilerleme çubuğu, epoch / adım / loss / süre kartları ve epoch'a göre
    /// düşen loss grafiği; Başlat / Durdur düğmeleri.
    ///
    /// Pencere eğitimi ÇALIŞTIRMAZ; yalnızca <see cref="EgitimYoneticisi"/>'nin olaylarını dinler (Gözlemci deseni).
    /// Bu yüzden pencere kapatılsa da eğitim arka planda sürer; yeniden açılınca kaldığı yerden çizilir.
    /// Her iş için en fazla bir pencere açılır (<see cref="Ac"/>).
    /// </summary>
    public class EgitimEkraniFormu : XtraForm
    {
        const int MantiksalGenislik = 820;

        /// <summary>Açık pencereler: iş Id → pencere (aynı işin ikinci penceresi açılmaz, var olan öne getirilir).</summary>
        static readonly Dictionary<int, EgitimEkraniFormu> AcikPencereler = [];

        readonly EgitimYoneticisi _yonetici;
        readonly IRepository<TrainingJob> _isler;
        TrainingJob _is;

        readonly LayoutControl _yerlesim = new();
        readonly LabelControl _baslik = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None };
        readonly LabelControl _kartEpoch = KartOlustur("–", "epoch", 4);
        readonly LabelControl _kartAdim = KartOlustur("–", "optimizasyon adımı", 4);
        readonly LabelControl _kartKayip = KartOlustur("–", "eğitim kaybı (loss)", 4);
        readonly LabelControl _kartSure = KartOlustur("–", "geçen süre", 4);
        readonly ProgressBarControl _ilerleme = new();
        readonly ChartControl _grafik = new();
        readonly Series _seri = new("Eğitim kaybı", ViewType.Line);
        /// <summary>İkinci çizgi: SİMÜLE doğrulama kaybı (<see cref="DogrulamaKaybi"/>); az veride ezberleme burada görünür.</summary>
        readonly Series _dogrulamaSeri = new("Doğrulama kaybı (simüle)", ViewType.Line);
        readonly LabelControl _bilgi = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None };
        readonly SimpleButton _baslat = new() { Text = "Başlat" };
        readonly SimpleButton _durdur = new() { Text = "Durdur" };
        readonly System.Windows.Forms.Timer _saat = new() { Interval = 1000 };   // geçen süre her saniye

        /// <summary>Son simülasyon adımı (adım sayısı yalnızca canlı akışta bilinir).</summary>
        SimulasyonAdimi? _sonAdim;

        /// <summary>
        /// İşin eğitim ekranını açar; zaten açıksa öne getirir. Pencere modsuzdur (ana pencere kullanılmaya devam eder).
        /// </summary>
        public static void Ac(TrainingJob is_, EgitimYoneticisi yonetici, IRepository<TrainingJob> isler, Form? sahip)
        {
            if (AcikPencereler.TryGetValue(is_.Id, out var acik) && !acik.IsDisposed)
            {
                if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal;
                acik.Activate();
                return;
            }
            var pencere = new EgitimEkraniFormu(is_, yonetici, isler) { Owner = sahip };
            AcikPencereler[is_.Id] = pencere;
            pencere.FormClosed += (_, _) => AcikPencereler.Remove(is_.Id);
            pencere.Show(sahip);
        }

        EgitimEkraniFormu(TrainingJob is_, EgitimYoneticisi yonetici, IRepository<TrainingJob> isler)
        {
            _is = is_;
            _yonetici = yonetici;
            _isler = isler;

            Text = $"Eğitim — {is_.Ad}";
            Icon = Logo.Simge;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(LogicalToDeviceUnits(MantiksalGenislik), LogicalToDeviceUnits(700));   // OnLoad'da içeriğe göre düzeltilir

            _yerlesim.Dock = DockStyle.Fill;
            _yerlesim.AutoScroll = false;
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = Stil.FormKenari;
            Controls.Add(_yerlesim);

            // ---- Başlık: iş adı + durum rozeti + plan özeti
            _baslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _yerlesim.AddItem(string.Empty, _baslik).Basliksiz().SabitYukseklik(70);

            // ---- Kartlar
            var izgara = KartIzgarasi(this, 4, [_kartEpoch, _kartAdim, _kartKayip, _kartSure]);
            _yerlesim.AddItem(string.Empty, izgara).Basliksiz().SabitYukseklik(84);

            // ---- İlerleme çubuğu
            _ilerleme.Properties.Minimum = 0;
            _ilerleme.Properties.Maximum = 100;    // listeyle aynı: TrainingJob.YuzdeYuvarla ile tam sayı yüzde
            _ilerleme.Properties.ShowTitle = true;
            _ilerleme.Properties.PercentView = true;
            var ilerlemeOgesi = _yerlesim.AddItem("İlerleme", _ilerleme);
            ilerlemeOgesi.TextLocation = Locations.Top;
            ilerlemeOgesi.TextVisible = true;   // DevExpress ilerleme çubuğu ve grafikte başlığı kendiliğinden gizler
            ilerlemeOgesi.SabitYukseklik(56);

            // ---- Loss grafiği
            GrafigiHazirla();
            var grafikOgesi = _yerlesim.AddItem("Epoch'a göre eğitim ve doğrulama kaybı (loss)", _grafik);
            grafikOgesi.TextLocation = Locations.Top;
            grafikOgesi.TextVisible = true;
            grafikOgesi.SabitYukseklik(320);

            // ---- Açıklama satırı (duruma göre renkli)
            _bilgi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _yerlesim.AddItem(string.Empty, _bilgi).Basliksiz().SabitYukseklik(64);   // sonuçta 3 satıra kadar (ezberleme notu)

            // ---- Düğmeler: Başlat · Durdur · ... · Kapat
            _baslat.ImageOptions.SvgImage = Simgeler.Al("svgimages/xaf/action_debug_start.svg");
            _durdur.ImageOptions.SvgImage = Simgeler.Al("svgimages/xaf/action_debug_stop.svg");
            _baslat.ImageOptions.SvgImageSize = _durdur.ImageOptions.SvgImageSize = new Size(16, 16);
            _baslat.Click += async (_, _) => await BaslatAsync();
            Stil.BirincilDugme(_baslat);   // asıl eylem vurgu renginde
            _durdur.Click += async (_, _) => await DurdurAsync();
            var kapat = new SimpleButton { Text = "Kapat" };
            kapat.Click += (_, _) => Close();
            CancelButton = kapat;

            var baslatOgesi = DugmeOgesi(_baslat);
            _yerlesim.Root.AddItem(baslatOgesi);
            var durdurOgesi = DugmeOgesi(_durdur);
            _yerlesim.Root.AddItem(durdurOgesi, baslatOgesi, DevExpress.XtraLayout.Utils.InsertType.Right);
            var bosluk = new EmptySpaceItem();
            _yerlesim.Root.AddItem(bosluk, durdurOgesi, DevExpress.XtraLayout.Utils.InsertType.Right);
            _yerlesim.Root.AddItem(DugmeOgesi(kapat), bosluk, DevExpress.XtraLayout.Utils.InsertType.Right);

            _saat.Tick += (_, _) => SureyiGoster();
            GecmisiCiz();
            Goster();
        }

        static LayoutControlItem DugmeOgesi(SimpleButton dugme)
        {
            var oge = new LayoutControlItem { Control = dugme, TextVisible = false };
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = oge.MaxSize = new Size(130, 36);
            return oge;
        }

        void GrafigiHazirla()
        {
            _seri.ArgumentScaleType = ScaleType.Numerical;
            var gorunum = (LineSeriesView)_seri.View;
            gorunum.Color = TemaRenkleri.Vurgu;
            gorunum.LineStyle.Thickness = 2;
            gorunum.MarkerVisibility = DefaultBoolean.False;
            _grafik.Series.Add(_seri);

            // Doğrulama kaybı: turuncu kesikli çizgi (eğitim kaybından ayırt edilsin); açıklama (legend) sağ üstte.
            _dogrulamaSeri.ArgumentScaleType = ScaleType.Numerical;
            var dogrulamaGorunumu = (LineSeriesView)_dogrulamaSeri.View;
            dogrulamaGorunumu.Color = TemaRenkleri.Turuncu;
            dogrulamaGorunumu.LineStyle.Thickness = 2;
            dogrulamaGorunumu.LineStyle.DashStyle = DashStyle.Dash;
            dogrulamaGorunumu.MarkerVisibility = DefaultBoolean.False;
            _dogrulamaSeri.ToolTipPointPattern = "Epoch {A:0.00} · doğrulama kaybı {V:0.000} (simüle)";
            _grafik.Series.Add(_dogrulamaSeri);
            _grafik.Legend.Visibility = DefaultBoolean.True;
            _grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
            _grafik.Legend.AlignmentVertical = LegendAlignmentVertical.Top;
            _grafik.Legend.Direction = LegendDirection.TopToBottom;
            _grafik.Legend.BackColor = Color.FromArgb(230, Color.White);
            _grafik.Legend.Border.Visibility = DefaultBoolean.False;
            _grafik.EmptyChartText.Text = "Eğitim başlayınca loss eğrisi burada çizilir.";

            // Fare grafiğin üzerindeyken DevExpress varsayılan olarak etiketsiz renkli bir dikey çizgi (crosshair) çizer.
            // Yerine: noktanın üzerine gelince açıklamalı ipucu ("Epoch 1,25 · loss 1,234").
            _grafik.CrosshairEnabled = DefaultBoolean.False;
            _grafik.ToolTipEnabled = DefaultBoolean.True;
            _seri.ToolTipPointPattern = "Epoch {A:0.00} · loss {V:0.000}";

            // Diyagram, seri eklendikten sonra oluşur.
            if (_grafik.Diagram is XYDiagram d)
            {
                var epoch = Math.Max(1, _is.Oneri?.Ayarlar.EpochSayisi ?? 1);
                d.AxisX.Title.Text = "Epoch";
                d.AxisX.Title.Visibility = DefaultBoolean.True;
                d.AxisX.WholeRange.SetMinMaxValues(0, epoch);   // eksen baştan tam: eğri soldan sağa ilerler
                d.AxisX.VisualRange.SetMinMaxValues(0, epoch);
                d.AxisX.NumericScaleOptions.AutoGrid = false;
                d.AxisX.NumericScaleOptions.GridSpacing = 1;
                d.AxisX.GridLines.Visible = true;
                d.AxisY.Title.Text = "Loss";
                d.AxisY.Title.Visibility = DefaultBoolean.True;
                d.AxisY.WholeRange.AlwaysShowZeroLevel = true;
                d.AxisY.Label.TextPattern = "{V:0.0}";
            }
        }

        // ------------------------------------------------------------ olaylar (yöneticiden, ARKA PLAN iş parçacığından)

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FormBoyutlandirma.Uygula(this, _yerlesim, MantiksalGenislik);
            _yonetici.Ilerledi += YoneticiIlerledi;
            _yonetici.DurumDegisti += YoneticiDurumuDegisti;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // Kapanan pencereye olay gelmesin (abonelik bırakılmazsa yönetici pencereyi bellekte tutar).
            _yonetici.Ilerledi -= YoneticiIlerledi;
            _yonetici.DurumDegisti -= YoneticiDurumuDegisti;
            _saat.Stop();
            _saat.Dispose();
            base.OnFormClosed(e);
        }

        void YoneticiIlerledi(object? sender, EgitimIlerlemesiEventArgs e)
        {
            if (e.IsId != _is.Id || !IsHandleCreated || IsDisposed) return;
            BeginInvoke(() => AdimiGoster(e.Adim));
        }

        void YoneticiDurumuDegisti(object? sender, EgitimDurumuEventArgs e)
        {
            if (e.IsId != _is.Id || !IsHandleCreated || IsDisposed) return;
            BeginInvoke(async () =>
            {
                await YenidenYukleAsync();
                if (e.Olay == EgitimOlayi.Hata && !IsDisposed)
                    XtraMessageBox.Show(this, e.Mesaj, "Eğitim hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            });
        }

        /// <summary>Canlı akış: grafiğe nokta ekler, kartları ve çubuğu günceller (veritabanına gitmeden).</summary>
        void AdimiGoster(SimulasyonAdimi adim)
        {
            if (IsDisposed) return;
            _sonAdim = adim;
            _seri.Points.Add(new SeriesPoint(adim.Epoch, adim.Kayip));
            DogrulamaNoktasiEkle(SeciliPlan(), adim.Epoch, adim.Kayip);
            var epochSayisi = _is.Oneri?.Ayarlar.EpochSayisi ?? 0;
            KartGuncelle(_kartEpoch, $"{Math.Max(1, (int)Math.Ceiling(adim.Epoch))} / {epochSayisi}", "epoch", 4);
            KartGuncelle(_kartAdim, $"{adim.Adim} / {adim.ToplamAdim}", "optimizasyon adımı", 4);
            KartGuncelle(_kartKayip, $"{adim.Kayip:0.000}", "eğitim kaybı (loss)", 4);
            _ilerleme.Position = TrainingJob.YuzdeYuvarla(adim.Yuzde);
        }

        /// <summary>Durum değişince işin güncel halini veritabanından okuyup ekranı baştan kurar.</summary>
        async Task YenidenYukleAsync()
        {
            try
            {
                if (await _isler.GetirAsync(_is.Id) is { } guncel)
                    _is = guncel;
            }
            catch (VeriErisimException ex)
            {
                if (!IsDisposed)
                    XtraMessageBox.Show(this, ex.Message, "Eğitim işi okunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (IsDisposed) return;
            _sonAdim = null;
            GecmisiCiz();
            Goster();
        }

        // ------------------------------------------------------------ çizim

        /// <summary>Kayıtlı loss geçmişini çizer (pencere sonradan açıldıysa ya da eğitim bittiyse).</summary>
        void GecmisiCiz()
        {
            var plan = SeciliPlan();
            _seri.Points.BeginUpdate();
            _dogrulamaSeri.Points.BeginUpdate();
            try
            {
                _seri.Points.Clear();
                _dogrulamaSeri.Points.Clear();
                foreach (var n in _is.KayipNoktalari)
                {
                    _seri.Points.Add(new SeriesPoint(n.Epoch, n.Kayip));
                    DogrulamaNoktasiEkle(plan, n.Epoch, n.Kayip);
                }
            }
            finally
            {
                _dogrulamaSeri.Points.EndUpdate();
                _seri.Points.EndUpdate();
            }
        }

        /// <summary>
        /// Doğrulama kaybı noktası: eğitim noktasından hesaplanır (kaydedilmez). Gerçek eğitimde doğrulama her adımda değil,
        /// aralıklarla ölçülür; burada da her 3 noktadan biri ve epoch sonları alınır.
        /// </summary>
        void DogrulamaNoktasiEkle(EgitimPlani? plan, double epoch, double egitimKaybi)
        {
            if (plan is null) return;
            var sira = _seri.Points.Count;   // eğitim noktası zaten eklendi
            var epochSonu = Math.Abs(epoch - Math.Round(epoch)) < 1e-6;
            if (sira % 3 != 0 && !epochSonu) return;
            _dogrulamaSeri.Points.Add(new SeriesPoint(epoch, DogrulamaKaybi.Hesapla(plan, epoch, egitimKaybi)));
        }

        /// <summary>Başlık, kartlar, çubuk, açıklama ve düğmeleri işin durumuna göre gösterir.</summary>
        void Goster()
        {
            var oneri = _is.Oneri;
            var a = oneri?.Ayarlar;
            var plan = SeciliPlan();
            _baslik.Text =
                $"<size=+6><b>{Html(_is.Ad)}</b></size>    {RozetHtml(TemaRenkleri.EgitimDurumuRozeti(_is.Durum))}<br>" +
                $"<color={GriHtml}>{Html(oneri?.VeriSeti?.Ad)} · {Html(oneri?.QwenModel?.Ad)} · {oneri?.Yontem} " +
                (a is null ? "" : $"r={a.Rank}, α={a.Alpha} · öğrenme oranı {a.OgrenmeOrani:0.######} · batch {a.BatchBoyutu}×{a.GradyanBirikimi}") +
                (plan is null ? "" : $" · {plan.OrnekSayisi} örnek → epoch başına {plan.EpochBasinaAdim} adım") +
                $"<br>Yöntem: {_is.ModAdi}" + (_is.Mod == EgitimModu.Simulasyon ? " (gerçek GPU kullanılmaz; eğri gerçeğe benzer biçimde üretilir)" : "") +
                "</color>";

            var noktalar = _is.KayipNoktalari;
            var epochSayisi = a?.EpochSayisi ?? 0;
            KartGuncelle(_kartEpoch, _is.Durum == EgitimDurumu.Bekliyor ? $"0 / {epochSayisi}" : $"{Math.Max(1, _is.MevcutEpoch)} / {epochSayisi}", "epoch", 4);
            KartGuncelle(_kartAdim, plan is null ? "–"
                : $"{(int)Math.Round(plan.ToplamAdim * _is.IlerlemeYuzdesi / 100)} / {plan.ToplamAdim}", "optimizasyon adımı", 4);
            KartGuncelle(_kartKayip, _is.SonKayip is double k ? $"{k:0.000}" : "–", "eğitim kaybı (loss)", 4);
            _ilerleme.Position = _is.IlerlemeYuzdesiTam;
            SureyiGoster();

            _baslat.Enabled = _is.Durum == EgitimDurumu.Bekliyor && _is.Mod == EgitimModu.Simulasyon;
            _durdur.Enabled = _is.Durum == EgitimDurumu.Calisiyor;
            if (_is.Durum == EgitimDurumu.Calisiyor) _saat.Start(); else _saat.Stop();

            _bilgi.Text = _is.Durum switch
            {
                EgitimDurumu.Bekliyor when _is.Mod != EgitimModu.Simulasyon =>
                    Renkli(TemaRenkleri.Gri, "Bu iş Google Colab'da eğitilmek üzere oluşturuldu; uygulamada simüle edilmez. " +
                                             "Eğitim İşleri ekranındaki \"Colab'a Aktar\" düğmesiyle notebook ve ayar dosyalarını oluşturun." +
                                             (_is.DisaAktarmaTarihi is DateTime t ? $" Son dışa aktarım: {t:g}." : "")),
                EgitimDurumu.Bekliyor when _yonetici.DurdurulduMu(_is.Id) =>
                    Renkli(TemaRenkleri.Turuncu, "<b>Eğitim durduruldu.</b> İlerleme sıfırlandı, yeniden başlatınca eğitim baştan başlar. " +
                                                 "Başlatmak için \"Başlat\"a tıklayın."),
                EgitimDurumu.Bekliyor =>
                    Renkli(TemaRenkleri.Gri, "Eğitimi başlatmak için \"Başlat\"a tıklayın. Simülasyon yaklaşık " +
                                             $"{(plan is null ? 30 : EgitimSimulatoru.ToplamSure(plan).TotalSeconds):0} sn sürer."),
                EgitimDurumu.Calisiyor =>
                    Renkli(TemaRenkleri.Turuncu, "Eğitim sürüyor. Bu pencereyi kapatabilirsiniz; eğitim arka planda devam eder."),
                _ => SonucMetni(noktalar, plan),
            };
        }

        string SonucMetni(IReadOnlyList<KayipNoktasi> noktalar, EgitimPlani? plan)
        {
            if (noktalar.Count == 0)
                return Renkli(TemaRenkleri.Yesil, "Eğitim tamamlandı.");
            var ilk = noktalar[0].Kayip;
            var son = noktalar[^1].Kayip;
            var metin = $"<b>Eğitim tamamlandı.</b> Loss {ilk:0.00} → {son:0.00} (%{100 * (ilk - son) / ilk:0} düşüş)" +
                        (_is.Sure is TimeSpan s ? $" · süre {SureMetni(s)} (simülasyon)" : "") + ".";
            // Doğrulama kaybı en düşük noktasından belirgin yükseldiyse: ezberleme grafikte görünüyor, açıkça söyle.
            var dogrulama = _dogrulamaSeri.Points.Cast<SeriesPoint>().Select(p => (Epoch: p.NumericalArgument, Kayip: p.Values[0])).ToList();
            if (dogrulama.Count > 2 && dogrulama.MinBy(d => d.Kayip) is var enIyi && dogrulama[^1].Kayip > enIyi.Kayip * 1.05)
                metin += $"<br><color={RenkHtml(TemaRenkleri.Turuncu)}>Doğrulama kaybı {enIyi.Epoch:0.#}. epoch civarında en düşüğe indi " +
                         $"({enIyi.Kayip:0.00}), sonra {dogrulama[^1].Kayip:0.00}'e yükseldi: model örnekleri ezberlemeye başladı (overfitting). " +
                         "Daha az epoch ya da daha fazla veri deneyin.</color>";
            // Öğretici not: çok az veride eğitim kaybının çok düşmesi ezberleme (overfitting) belirtisi olabilir.
            else if (plan is { OrnekSayisi: < 200 } && son < 0.8)
                metin += $"<br><color={GriHtml}>Not: {plan.OrnekSayisi} örnek az; eğitim kaybının bu kadar düşmesi ezberleme (overfitting) " +
                         "belirtisi olabilir. Gerçek eğitimde ayrı bir doğrulama verisiyle kontrol edin.</color>";
            return Renkli(TemaRenkleri.Yesil, metin);
        }

        void SureyiGoster() =>
            KartGuncelle(_kartSure, _is.Sure is TimeSpan s ? SureMetni(s) : "–", "geçen süre", 4);

        static string SureMetni(TimeSpan s) => s.TotalHours >= 1 ? s.ToString(@"h\:mm\:ss") : s.ToString(@"m\:ss");

        static string Renkli(Color renk, string metin) => $"<color={RenkHtml(renk)}>{metin}</color>";

        EgitimPlani? SeciliPlan()
        {
            try { return EgitimPlani.Olustur(_is); }
            catch (IsKuraliException) { return null; }
        }

        // ------------------------------------------------------------ düğmeler

        async Task BaslatAsync()
        {
            _baslat.Enabled = false;   // çift tıklamaya karşı
            try
            {
                _seri.Points.Clear();
                _dogrulamaSeri.Points.Clear();
                await _yonetici.BaslatAsync(_is.Id);   // hemen döner; ilerleme olaylarla gelir
            }
            catch (Exception ex) when (ex is IsKuraliException or DurumGecisiException or VeriErisimException)
            {
                XtraMessageBox.Show(this, ex.Message, "Eğitim başlatılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await YenidenYukleAsync();
            }
        }

        async Task DurdurAsync()
        {
            var cevap = XtraMessageBox.Show(this,
                "Eğitim durdurulsun mu?\n\nİlerleme sıfırlanacak, yeniden başlatınca eğitim baştan başlar.\n" +
                "(LoRA eğitimi kaldığı yerden sürdürülmez; iş \"Bekliyor\" durumuna döner.)",
                "Eğitimi durdur", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;

            _durdur.Enabled = false;
            try
            {
                await _yonetici.DurdurAsync(_is.Id);
            }
            catch (Exception ex) when (ex is IsKuraliException or DurumGecisiException or VeriErisimException)
            {
                XtraMessageBox.Show(this, ex.Message, "Eğitim durdurulamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await YenidenYukleAsync();
            }
        }
    }
}
