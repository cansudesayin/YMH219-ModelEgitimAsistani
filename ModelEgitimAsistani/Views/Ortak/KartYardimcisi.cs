using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Sonuç pencerelerinde (analiz sonucu, öneri kartı) ortak kullanılan küçük yardımcılar:
    /// özet kartı, kart ızgarası, sabit yükseklikli yerleşim öğesi ve DevExpress HTML metni için renk/kaçış.
    /// Aynı görünüm iki pencerede tek yerden üretilir (kod tekrarı yok).
    /// </summary>
    public static class KartYardimcisi
    {
        /// <summary>Gri (ikincil) yazı rengi, DevExpress HTML biçiminde.</summary>
        public static string GriHtml => RenkHtml(DXSkinColors.ForeColors.DisabledText);

        /// <summary>Rengi DevExpress HTML etiketinin istediği "r,g,b" biçimine çevirir.</summary>
        public static string RenkHtml(Color c) => $"{c.R},{c.G},{c.B}";

        /// <summary>DevExpress HTML biçiminde özel anlamı olan karakterleri kaçırır (kullanıcı metni "&lt;" içerebilir).</summary>
        public static string Html(string? metin) =>
            (metin ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        /// <summary>Renkli zemin üzerinde beyaz yazılı etiket (rozet), HTML metni içinde kullanmak için.</summary>
        public static string RozetHtml(Rozet rozet) =>
            $"<backcolor={RenkHtml(rozet.Renk)}><color=255,255,255><b>  {Html(rozet.Metin)}  </b></color></backcolor>";

        /// <summary>Özet kartı: büyük değer (vurgu rengi) ve altında küçük gri açıklama.</summary>
        public static LabelControl KartOlustur(string deger, string aciklama, int buyutme = 6)
        {
            var kart = new LabelControl
            {
                Dock = DockStyle.Fill,
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Text = KartMetni(deger, aciklama, buyutme),
            };
            kart.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            kart.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            kart.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            return kart;
        }

        /// <summary>
        /// Açıklamalı kart: açıklamanın yanında vurgu renginde küçük bir ⓘ işareti olur; fare kartın üzerine gelince
        /// <paramref name="ipucu"/> (kalın başlık + sade Türkçe açıklama) görünür. Terimi bilmeyen kullanıcı için.
        /// </summary>
        /// <param name="ipucu">Başlık → açıklama çiftleri (bir kartta birden çok ayar olabilir, ör. rank ve alpha).</param>
        public static LabelControl KartOlustur(string deger, string aciklama, IReadOnlyList<(string Baslik, string Metin)> ipucu, int buyutme = 6)
        {
            var kart = KartOlustur(deger, aciklama, buyutme);
            kart.Text += $" <color={RenkHtml(TemaRenkleri.Vurgu)}>ⓘ</color>";
            var tip = new SuperToolTip();
            foreach (var (baslik, metin) in ipucu)
            {
                if (tip.Items.Count > 0) tip.Items.AddSeparator();
                tip.Items.AddTitle(baslik);
                tip.Items.Add(metin);
            }
            tip.MaxWidth = kart.LogicalToDeviceUnits(320);
            kart.SuperTip = tip;
            kart.Cursor = Cursors.Help;   // "yardım" imleci: üzerine gelince açıklama olduğu anlaşılır
            return kart;
        }

        /// <summary>Kartın değerini canlı değiştirir (ör. eğitim ekranında epoch ve loss).</summary>
        public static void KartGuncelle(LabelControl kart, string deger, string aciklama, int buyutme = 6) =>
            kart.Text = KartMetni(deger, aciklama, buyutme);

        static string KartMetni(string deger, string aciklama, int buyutme) =>
            $"<size=+{buyutme}><b><color={RenkHtml(TemaRenkleri.Vurgu)}>{Html(deger)}</color></b></size><br>" +
            $"<color={GriHtml}>{Html(aciklama)}</color>";

        /// <summary>
        /// Kartları eşit genişlikte, aralarında <paramref name="bosluk"/> (mantıksal piksel) bırakarak ızgaraya dizer.
        /// Boşluk yalnızca kartların arasında olduğundan sütun genişlikleri pencere boyutuna göre hesaplanır;
        /// yüzde ile verilseydi son sütundaki kart diğerlerinden geniş görünürdü.
        /// </summary>
        public static TableLayoutPanel KartIzgarasi(Control olcekKaynagi, int sutunSayisi, IReadOnlyList<Control> kartlar, int bosluk = 10)
        {
            var satirSayisi = (kartlar.Count + sutunSayisi - 1) / sutunSayisi;
            var izgara = new TableLayoutPanel { ColumnCount = sutunSayisi, RowCount = satirSayisi, Margin = Padding.Empty };
            for (var s = 0; s < satirSayisi; s++)
                izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / satirSayisi));
            for (var c = 0; c < sutunSayisi; c++)
                izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / sutunSayisi));

            var aralik = olcekKaynagi.LogicalToDeviceUnits(bosluk);
            for (var i = 0; i < kartlar.Count; i++)
            {
                var sagda = i % sutunSayisi < sutunSayisi - 1;
                // Birden çok satır varsa HER kartın altında boşluk bırakılır ki satır yükseklikleri eşit kalsın.
                kartlar[i].Margin = new Padding(0, 0, sagda ? aralik : 0, satirSayisi > 1 ? aralik : 0);
                izgara.Controls.Add(kartlar[i], i % sutunSayisi, i / sutunSayisi);
            }

            izgara.SizeChanged += (_, _) =>
            {
                var kart = (izgara.ClientSize.Width - (sutunSayisi - 1) * aralik) / sutunSayisi;
                for (var c = 0; c < sutunSayisi; c++)
                    izgara.ColumnStyles[c] = new ColumnStyle(SizeType.Absolute, c < sutunSayisi - 1 ? kart + aralik : kart);
            };
            return izgara;
        }

        /// <summary>Yerleşim öğesinin yüksekliğini sabitler (genişlik pencereyle birlikte değişir).</summary>
        /// <summary>Öğenin başlığını gizler (DevExpress boş başlıkta bazı kontrollerin yanına "Item" yazabiliyor).</summary>
        public static LayoutControlItem Basliksiz(this LayoutControlItem oge)
        {
            oge.TextVisible = false;
            return oge;
        }

        public static LayoutControlItem SabitYukseklik(this LayoutControlItem oge, int yukseklik)
        {
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(40, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);
            return oge;
        }
    }
}
