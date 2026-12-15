using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Henüz geliştirilmemiş menü öğeleri için geçici ekran.
    /// İlgili adım tamamlandıkça bu ekranın yerini gerçek görünümler alır.
    /// </summary>
    public class YapimAsamasindaView : XtraUserControl
    {
        public YapimAsamasindaView(string baslik)
        {
            Padding = new Padding(24, 20, 24, 0);

            var aciklama = new LabelControl
            {
                Text = "Bu ekran yapım aşamasında.",
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 32,
            };
            aciklama.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

            var baslikEtiketi = new LabelControl
            {
                Text = baslik,
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 44,
            };
            baslikEtiketi.Appearance.Font = new Font(baslikEtiketi.Appearance.Font.FontFamily, 16f, FontStyle.Bold);

            // Dock sırası: önce eklenen en altta kalır.
            Controls.Add(aciklama);
            Controls.Add(baslikEtiketi);
        }
    }
}
