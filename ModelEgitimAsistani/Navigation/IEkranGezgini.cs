namespace ModelEgitimAsistani.Navigation
{
    /// <summary>
    /// Bir ekranın, kabuğu (ana pencereyi) TANIMADAN başka bir ekrana geçebilmesi için arayüz.
    /// Ana pencere (<see cref="AccordionShellForm"/>) bunu uygular; ekran <c>FindForm() as IEkranGezgini</c> ile kullanır.
    /// Böylece ekran somut pencere sınıfına bağımlı olmaz (gevşek bağlılık); testte başka bir pencere de bu arayüzü uygulayabilir.
    /// </summary>
    public interface IEkranGezgini
    {
        /// <summary>Menüde <paramref name="gorunumTipi"/> ekranını seçer. Ekran menüde yoksa (ör. yetki) false döner.</summary>
        bool EkranaGit(Type gorunumTipi);
    }
}
