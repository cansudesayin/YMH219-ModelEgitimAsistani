using System.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Bir veri setinin analiz sonucunu gösteren salt okunur pencere: üstte dört özet kartı
    /// (örnek sayısı, ortalama ve en uzun token, dil), altında görev tahmini, veri setinin İLK 5 ÖRNEĞİNİN önizleme tablosu
    /// ve ayrıntılı Türkçe özet. Önizleme pencere açıldıktan sonra arka planda okunur (büyük dosyada pencere beklemez).
    /// Veriyi kaydedilmiş <see cref="VeriSeti"/>'nden alır; böylece hem analizden hemen sonra hem de
    /// daha sonra "Analiz Sonucu" düğmesiyle aynı pencere açılır.
    /// </summary>
    public class AnalizSonucuFormu : XtraForm
    {
        const int MantiksalGenislik = 640;
        const int OnizlemeAdedi = 5;
        readonly LayoutControl _yerlesim = new();
        readonly GridControl _onizleme = new();
        readonly GridView _onizlemeGorunumu;
        readonly Func<Task<OkumaSonucu>>? _onizlemeGetir;

        /// <param name="onizlemeGetir">İlk örnekleri okuyan işlem (servis); null ise önizleme bölümü gösterilmez.</param>
        public AnalizSonucuFormu(VeriSeti veriSeti, Func<Task<OkumaSonucu>>? onizlemeGetir = null)
        {
            _onizlemeGetir = onizlemeGetir;
            _onizlemeGorunumu = OnizlemeTablosunuHazirla();
            Text = $"Analiz Sonucu — {veriSeti.Ad}";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(LogicalToDeviceUnits(MantiksalGenislik), LogicalToDeviceUnits(500));   // OnLoad'da içeriğe göre düzeltilir

            _yerlesim.Dock = DockStyle.Fill;
            _yerlesim.AutoScroll = false;
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = Stil.FormKenari;
            Controls.Add(_yerlesim);

            // ---- Başlık: veri seti, dosya ve analiz tarihi
            var baslik = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"<size=+4><b>{Html(veriSeti.Ad)}</b></size><br>" +
                       $"<color={GriHtml}>{Html(veriSeti.DosyaAdi)} · {veriSeti.Format.GorunenAd()}" +
                       (veriSeti.DosyaBoyutuBayt is long b ? $" · {AnalizSonucu.BoyutMetni(b)}" : "") +
                       (veriSeti.AnalizTarihi is DateTime t ? $" · analiz: {t:g}" : "") + "</color>",
            };
            baslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;   // <br> ancak satır kaydırma açıkken alt satıra geçer
            _yerlesim.AddItem(string.Empty, baslik).SabitYukseklik(52);

            // ---- Dört özet kartı yan yana, eşit genişlikte
            var kartlar = KartIzgarasi(this, 4,
            [
                KartOlustur($"{veriSeti.OrnekSayisi:N0}", "örnek"),
                KartOlustur($"~{veriSeti.OrtalamaTokenSayisi:N0}", "ortalama token"),
                KartOlustur($"~{veriSeti.MaksimumTokenSayisi:N0}", "en uzun örnek (token)"),
                KartOlustur(veriSeti.Dil ?? "-", "dil"),
            ]);
            var kartOgesi = _yerlesim.AddItem(string.Empty, kartlar);
            kartOgesi.TextVisible = false;
            kartOgesi.SabitYukseklik(80);

            // ---- Görev tahmini (vurgu renginde, en önemli çıktı: öneri buna göre yapılacak)
            var gorev = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"Görev tahmini: <b><color={RenkHtml(TemaRenkleri.Vurgu)}>{veriSeti.GorevTuru.GorunenAd()}</color></b>",
            };
            gorev.Appearance.Font = new Font(gorev.Appearance.Font.FontFamily, 11f);
            _yerlesim.AddItem(string.Empty, gorev).SabitYukseklik(34);

            // ---- İlk 5 örneğin önizlemesi (veri setinin "neye benzediği" bir bakışta görülsün)
            if (_onizlemeGetir is not null)
            {
                var onizlemeOgesi = _yerlesim.AddItem($"İlk {OnizlemeAdedi} örnek", _onizleme);
                onizlemeOgesi.TextLocation = Locations.Top;
                onizlemeOgesi.TextVisible = true;   // DevExpress tabloda başlığı kendiliğinden gizler
                onizlemeOgesi.SabitYukseklik(24 + 34 + OnizlemeAdedi * 30 + 4);   // öğe başlığı + sütun başlıkları + 5 satır (hepsi görünsün)
            }

            // ---- Ayrıntılı özet (alanlar, gerekçe, etiket dağılımı, uyarılar)
            var ozet = new MemoEdit { Text = veriSeti.AnalizOzeti?.Replace("\n", Environment.NewLine) ?? "" };
            ozet.Properties.ReadOnly = true;
            ozet.Properties.ScrollBars = ScrollBars.Vertical;
            ozet.Properties.WordWrap = true;
            var ozetOgesi = _yerlesim.AddItem("Ayrıntılar", ozet);
            ozetOgesi.TextLocation = Locations.Top;
            ozetOgesi.SabitYukseklik(_onizlemeGetir is null ? 190 : 150);

            // ---- Kapat
            var kapat = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.OK };
            var bosluk = new EmptySpaceItem();
            _yerlesim.Root.AddItem(bosluk);
            var kapatOgesi = new LayoutControlItem { Control = kapat, TextVisible = false };
            _yerlesim.Root.AddItem(kapatOgesi, bosluk, DevExpress.XtraLayout.Utils.InsertType.Right);
            kapatOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            kapatOgesi.MinSize = kapatOgesi.MaxSize = new Size(120, 36);
            AcceptButton = CancelButton = kapat;
            ActiveControl = kapat;   // odak metin kutusunda olursa tüm metin seçili görünür
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FormBoyutlandirma.Uygula(this, _yerlesim, MantiksalGenislik);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_onizlemeGetir is null) return;
            try
            {
                var okuma = await _onizlemeGetir();
                if (IsDisposed) return;
                OnizlemeyiDoldur(okuma);
            }
            catch (Exception ex) when (ex is AnalizException or IOException or UnauthorizedAccessException)
            {
                // Önizleme yardımcı bilgidir: okunamazsa pencere yine açık kalır, tablonun yerinde nedeni yazar.
                if (!IsDisposed) OnizlemeMesaji($"Önizleme gösterilemedi: {ex.Message}");
            }
        }

        // ------------------------------------------------------------ önizleme tablosu

        string _onizlemeMesaji = "Örnekler okunuyor…";

        GridView OnizlemeTablosunuHazirla()
        {
            var g = new GridView(_onizleme);
            _onizleme.MainView = g;
            g.OptionsBehavior.Editable = false;
            g.OptionsView.ShowGroupPanel = false;
            g.OptionsView.ShowIndicator = false;
            g.OptionsView.ColumnAutoWidth = true;
            g.OptionsCustomization.AllowSort = false;
            g.OptionsCustomization.AllowFilter = false;
            g.OptionsMenu.EnableColumnMenu = false;
            g.OptionsSelection.EnableAppearanceFocusedRow = false;
            g.OptionsSelection.EnableAppearanceFocusedCell = false;
            g.FocusRectStyle = DevExpress.XtraGrid.Views.Grid.DrawFocusRectStyle.None;
            g.RowHeight = LogicalToDeviceUnits(26);
            g.VertScrollVisibility = DevExpress.XtraGrid.Views.Base.ScrollVisibility.Never;   // en fazla 5 satır: hepsi görünür
            Stil.TabloGorunumu(g);
            g.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;   // form içinde tek başına: ince çerçeve
            // Uzun metin tek satırda "…" ile kısalır; tamamı fare üzerindeyken ipucu olarak görünür.
            g.OptionsHint.ShowCellHints = true;
            g.CustomDrawEmptyForeground += (_, e) =>
                TextRenderer.DrawText(e.Cache.Graphics, _onizlemeMesaji, AppearanceObject.DefaultFont, e.Bounds, TemaRenkleri.Gri,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return g;
        }

        /// <summary>
        /// Örnekleri tabloya koyar: her alan (CSV sütunu / JSON özelliği / metin) bir sütun, her örnek bir satır.
        /// Alan sayısı belli olmadığı için kaynak, çalışma anında kurulan bir <see cref="DataTable"/>'dır.
        /// </summary>
        void OnizlemeyiDoldur(OkumaSonucu okuma)
        {
            var tablo = new DataTable();
            tablo.Columns.Add("#", typeof(int));
            foreach (var alan in okuma.Alanlar) tablo.Columns.Add(alan, typeof(string));
            var sira = 0;
            foreach (var ornek in okuma.Ornekler)
            {
                var satir = tablo.NewRow();
                satir[0] = ++sira;
                foreach (var alan in okuma.Alanlar)
                    satir[alan] = TekSatir(ornek.Deger(alan));
                tablo.Rows.Add(satir);
            }
            _onizlemeGorunumu.Columns.Clear();
            _onizlemeGorunumu.OptionsView.ShowColumnHeaders = true;
            _onizleme.DataSource = tablo;
            _onizlemeGorunumu.PopulateColumns();
            var no = _onizlemeGorunumu.Columns["#"];
            no.OptionsColumn.FixedWidth = true;
            no.Width = LogicalToDeviceUnits(36);
            no.AppearanceCell.ForeColor = TemaRenkleri.Gri;
            no.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
            if (sira == 0) OnizlemeMesaji("Dosyada gösterilecek örnek yok.");
        }

        void OnizlemeMesaji(string mesaj)
        {
            _onizlemeMesaji = mesaj;
            _onizleme.DataSource = null;
            _onizlemeGorunumu.Columns.Clear();
            _onizlemeGorunumu.OptionsView.ShowColumnHeaders = false;   // boş başlık satırı görünmesin
            _onizlemeGorunumu.Invalidate();
        }

        /// <summary>Çok satırlı değeri tabloda tek satır gösterir (satır sonları "⏎" olur; boş değer "–").</summary>
        static string TekSatir(string? deger)
        {
            if (string.IsNullOrWhiteSpace(deger)) return "–";
            var tek = deger.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", " ⏎ ").Trim();
            return tek.Length > 500 ? tek[..500] + "…" : tek;
        }
    }
}
