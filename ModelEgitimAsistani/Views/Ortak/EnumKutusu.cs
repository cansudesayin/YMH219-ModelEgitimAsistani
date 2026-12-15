using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Bir enum'un değerlerini Türkçe adlarıyla listeleyen açılır kutu üretir (Rol, Uzmanlık, Format...).
    /// Generic metot: tek kod her enum türü için çalışır. Kutunun EditValue'su doğrudan enum değeridir.
    /// </summary>
    public static class EnumKutusu
    {
        public static ImageComboBoxEdit Olustur<T>(T? baslangic = null) where T : struct, Enum
        {
            var kutu = new ImageComboBoxEdit();
            kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // yazılamaz, yalnızca seçilir
            foreach (var deger in Enum.GetValues<T>())
                kutu.Properties.Items.Add(new ImageComboBoxItem(deger.GorunenAd(), deger));
            kutu.EditValue = baslangic ?? Enum.GetValues<T>()[0];
            return kutu;
        }
    }
}
