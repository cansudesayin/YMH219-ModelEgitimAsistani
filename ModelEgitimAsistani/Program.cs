using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Globalization;

namespace ModelEgitimAsistani
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Tarih, sayı ve para biçimleri Türkçe olsun.
            var turkce = new CultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = turkce;
            CultureInfo.DefaultThreadCurrentUICulture = turkce;

            ApplicationConfiguration.Initialize();

            var host = CreateHostBuilder().Build();
            Application.Run(new AccordionShellForm(host.Services));
        }

        /// <summary>
        /// Bağımlılık enjeksiyonu (DI) konteyneri burada kurulur.
        /// Ekranlar ve servisler sonraki adımlarda buraya kaydedilecek.
        /// </summary>
        static IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                });
        }
    }
}
