using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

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

            // ---- Ayrıntılı özet (alanlar, gerekçe, etiket dağılımı, uyarılar)
            var ozet = new MemoEdit { Text = veriSeti.AnalizOzeti?.Replace("\n", Environment.NewLine) ?? "" };
            ozet.Properties.ReadOnly = true;
            ozet.Properties.ScrollBars = ScrollBars.Vertical;
            ozet.Properties.WordWrap = true;
            var ozetOgesi = _yerlesim.AddItem("Ayrıntılar", ozet);
            ozetOgesi.TextLocation = Locations.Top;
            ozetOgesi.SabitYukseklik(190);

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
    }
}
