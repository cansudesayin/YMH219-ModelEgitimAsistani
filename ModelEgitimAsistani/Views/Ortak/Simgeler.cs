using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// DevExpress hazır SVG simgelerini tek yerden yükler.
    ///
    /// Neden ayrı bir sınıf? DevExpress, yoldaki boşlukların "%20" olarak yazılmasını bekler
    /// ("svgimages/business objects/bo_user.svg" yazılırsa sessizce null döner ve simge görünmez).
    /// Bu dönüşüm her yerde tekrarlanmasın diye burada bir kez yapılır; kodun geri kalanı okunaklı yolu kullanır.
    /// </summary>
    public static class Simgeler
    {
        public static SvgImage? Al(string yol) =>
            ImageResourceCache.Default.GetSvgImage(yol.Replace(" ", "%20"));
    }
}
