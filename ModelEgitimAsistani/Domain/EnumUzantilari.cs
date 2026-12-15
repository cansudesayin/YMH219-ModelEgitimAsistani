using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Enum değerlerinin [Display(Name = ...)] ile verilmiş Türkçe adını okur.
    /// Uzantı metodu (extension method): <c>EgitimDurumu.Calisiyor.GorunenAd()</c> → "Çalışıyor".
    /// </summary>
    public static class EnumUzantilari
    {
        public static string GorunenAd(this Enum deger)
        {
            var alan = deger.GetType().GetField(deger.ToString());
            return alan?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
        }
    }
}
