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
            var etiket = new LabelControl
            {
                Text = $"<size=+6><b>{baslik}</b></size><br><br>Bu ekran yapım aşamasında.",
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
            };
            etiket.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
            Controls.Add(etiket);
        }
    }
}
