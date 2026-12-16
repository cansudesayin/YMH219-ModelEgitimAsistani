using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Bir veri setinin analiz sonucunu gösteren salt okunur pencere: üstte dört özet kartı
    /// (örnek sayısı, ortalama ve en uzun token, dil), altında görev tahmini ve ayrıntılı Türkçe özet.
    /// Veriyi kaydedilmiş <see cref="VeriSeti"/>'nden alır; böylece hem analizden hemen sonra hem de
    /// daha sonra "Analiz Sonucu" düğmesiyle aynı pencere açılır.
    /// </summary>
    public class AnalizSonucuFormu : XtraForm
    {
        const int MantiksalGenislik = 640;
        readonly LayoutControl _yerlesim = new();

        public AnalizSonucuFormu(VeriSeti veriSeti)
        {
            Text = $"Analiz Sonucu — {veriSeti.Ad}";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(LogicalToDeviceUnits(MantiksalGenislik), LogicalToDeviceUnits(500));   // OnLoad'da içeriğe göre düzeltilir

            _yerlesim.Dock = DockStyle.Fill;
            _yerlesim.AutoScroll = false;
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(20, 20, 16, 12);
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
            SabitYukseklik(_yerlesim.AddItem(string.Empty, baslik), 52);

            // ---- Dört özet kartı yan yana, eşit genişlikte (her sütun %25)
            var kartlar = new TableLayoutPanel { ColumnCount = 4, RowCount = 1, Margin = Padding.Empty };
            kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (var (deger, aciklama) in new[]
            {
                ($"{veriSeti.OrnekSayisi:N0}", "örnek"),
                ($"~{veriSeti.OrtalamaTokenSayisi:N0}", "ortalama token"),
                ($"~{veriSeti.MaksimumTokenSayisi:N0}", "en uzun örnek (token)"),
                (veriSeti.Dil ?? "-", "dil"),
            })
            {
                kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                var kart = KartOlustur(deger, aciklama);
                kart.Margin = new Padding(0, 0, kartlar.Controls.Count < 3 ? LogicalToDeviceUnits(10) : 0, 0);
                kartlar.Controls.Add(kart);
            }
            // Kartlar arası boşluk ilk üç kartın sağında olduğundan, kart genişlikleri eşit kalsın diye
            // sütun genişlikleri pencere boyutuna göre hesaplanır: ilk üç sütun = kart + boşluk, son sütun = kart.
            kartlar.SizeChanged += (_, _) =>
            {
                var bosluk = LogicalToDeviceUnits(10);
                var kart = (kartlar.ClientSize.Width - 3 * bosluk) / 4;
                for (var i = 0; i < 4; i++)
                    kartlar.ColumnStyles[i] = new ColumnStyle(SizeType.Absolute, i < 3 ? kart + bosluk : kart);
            };
            var kartOgesi = _yerlesim.AddItem(string.Empty, kartlar);
            kartOgesi.TextVisible = false;
            SabitYukseklik(kartOgesi, 80);

            // ---- Görev tahmini (vurgu renginde, en önemli çıktı: öneri buna göre yapılacak)
            var gorev = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"Görev tahmini: <b><color={RenkHtml(TemaRenkleri.Vurgu)}>{veriSeti.GorevTuru.GorunenAd()}</color></b>",
            };
            gorev.Appearance.Font = new Font(gorev.Appearance.Font.FontFamily, 11f);
            SabitYukseklik(_yerlesim.AddItem(string.Empty, gorev), 34);

            // ---- Ayrıntılı özet (alanlar, gerekçe, etiket dağılımı, uyarılar)
            var ozet = new MemoEdit { Text = veriSeti.AnalizOzeti?.Replace("\n", Environment.NewLine) ?? "" };
            ozet.Properties.ReadOnly = true;
            ozet.Properties.ScrollBars = ScrollBars.Vertical;
            ozet.Properties.WordWrap = true;
            var ozetOgesi = _yerlesim.AddItem("Ayrıntılar", ozet);
            ozetOgesi.TextLocation = Locations.Top;
            SabitYukseklik(ozetOgesi, 190);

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

        /// <summary>Özet kartı: büyük değer (vurgu rengi) ve altında küçük açıklama.</summary>
        static LabelControl KartOlustur(string deger, string aciklama)
        {
            var kart = new LabelControl
            {
                Dock = DockStyle.Fill,
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Text = $"<size=+6><b><color={RenkHtml(TemaRenkleri.Vurgu)}>{Html(deger)}</color></b></size><br>" +
                       $"<color={GriHtml}>{Html(aciklama)}</color>",
            };
            kart.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            kart.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            kart.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            return kart;
        }

        static void SabitYukseklik(LayoutControlItem oge, int yukseklik)
        {
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(40, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);
        }

        static string GriHtml => RenkHtml(DXSkinColors.ForeColors.DisabledText);
        static string RenkHtml(Color c) => $"{c.R},{c.G},{c.B}";

        /// <summary>DevExpress HTML biçiminde özel anlamı olan karakterleri kaçırır (veri setinin adı "&lt;" içerebilir).</summary>
        static string Html(string metin) => metin.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }
}
