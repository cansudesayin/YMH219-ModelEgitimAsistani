namespace ModelEgitimAsistani.Navigation
{
    /// <summary>
    /// Uygulamanın menü yapısı tek bir yerde tanımlanır.
    /// Yeni bir ekran eklemek için buraya bir satır eklemek ve ekranı DI'a kaydetmek yeterlidir.
    /// </summary>
    public static class MenuTanimlari
    {
        const string Ikon = "svgimages/business objects/";

        public static IReadOnlyList<MenuOgesi> Tumu { get; } =
        [
            new("Genel",            "Ana Sayfa",      Ikon + "bo_dashboard.svg", typeof(Views.AnaSayfaView)),

            new("Tanımlar",         "Kullanıcılar",   Ikon + "bo_user.svg",    typeof(Views.KullanicilarView), YalnizcaYonetici: true),
            new("Tanımlar",         "Model Kataloğu", Ikon + "bo_product.svg", typeof(Views.ModelKatalogView)),

            new("Projeler",         "Projeler",       Ikon + "bo_folder.svg", typeof(Views.ProjelerView)),
            new("Projeler",         "Veri Setleri",   "svgimages/dashboards/newdatasource.svg", typeof(Views.VeriSetleriView)),

            new("Öneri ve Eğitim",  "Öneriler",       Ikon + "bo_opportunity.svg", typeof(Views.OnerilerView)),
            new("Öneri ve Eğitim",  "Eğitim İşleri",  Ikon + "bo_task.svg", typeof(Views.EgitimIsleriView)),

            new("Raporlar",         "Raporlar",       Ikon + "bo_report.svg", typeof(Views.RaporlarView)),
        ];
    }
}
