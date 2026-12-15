namespace ModelEgitimAsistani.Navigation
{
    /// <summary>
    /// Sol menüdeki (Accordion) tek bir öğeyi tanımlar.
    /// record: değer eşitliğine sahip, değiştirilemez (immutable) veri taşıyıcı sınıf.
    /// </summary>
    /// <param name="Grup">Öğenin bulunduğu menü grubu (ör. "Tanımlar").</param>
    /// <param name="Baslik">Menüde görünen ad.</param>
    /// <param name="IkonYolu">DevExpress hazır SVG ikon yolu.</param>
    /// <param name="GorunumTipi">
    /// Açılacak ekranın tipi (XtraUserControl). Henüz yazılmamış ekranlar için null;
    /// bu durumda "yapım aşamasında" ekranı gösterilir.
    /// </param>
    /// <param name="YalnizcaYonetici">true ise öğe, yönetici olmayan kullanıcılara menüde HİÇ gösterilmez.</param>
    public sealed record MenuOgesi(string Grup, string Baslik, string IkonYolu, Type? GorunumTipi = null, bool YalnizcaYonetici = false);
}
