using DevExpress.XtraLayout;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Pencereyi, içindeki LayoutControl'ün İSTEDİĞİ boyuta göre boyutlandırır.
    ///
    /// Neden gerekli? Windows ekran ölçeklendirmesi (%125, %150...) açıkken DevExpress yerleşim öğelerini
    /// büyütür, ama koddan verilen sabit pencere boyutu büyümez. İçerik pencereye sığmayınca kaydırma çubuğu
    /// çıkar ve alttaki düğmeler görünmez olur. Burada yükseklik yerleşimin kendi "en az boyut" değerinden
    /// (DPI'a göre zaten ölçeklenmiş) alındığı için her ölçekte içerik tam sığar.
    /// </summary>
    public static class FormBoyutlandirma
    {
        /// <param name="mantiksalGenislik">%100 ölçekteki istenen genişlik; geçerli DPI'a göre büyütülür.</param>
        /// <param name="ekGenislik">Yerleşimin yanındaki başka bir bölmenin genişliği (cihaz pikseli; ör. giriş ekranının sol paneli).</param>
        /// <param name="enAzYukseklik">O bölmenin içeriğinin sığması için gereken yükseklik (cihaz pikseli).</param>
        /// <returns>Boyut değiştiyse true.</returns>
        public static bool Uygula(Form form, LayoutControl yerlesim, int mantiksalGenislik, int ekGenislik = 0, int enAzYukseklik = 0)
        {
            var gerekli = yerlesim.Root.MinSize;
            var hedef = new Size(
                Math.Max(form.LogicalToDeviceUnits(mantiksalGenislik), gerekli.Width) + ekGenislik,
                Math.Max(gerekli.Height, enAzYukseklik));

            if (form.ClientSize == hedef)
                return false;

            form.ClientSize = hedef;
            return true;
        }
    }
}
