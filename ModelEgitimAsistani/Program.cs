using DevExpress.XtraEditors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelEgitimAsistani.Data;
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

            if (!VeritabaniniHazirla(host.Services))
                return;

            Application.Run(new AccordionShellForm(host.Services));
        }

        /// <summary>
        /// Bağımlılık enjeksiyonu (DI) konteyneri burada kurulur.
        /// </summary>
        static IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    // WinForms'ta uzun ömürlü tek bir DbContext yerine, her işlem için kısa ömürlü
                    // bağlam üreten bir "fabrika" kullanılır.
                    services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(VeritabaniBaslatici.BaglantiCumlesi));
                    services.AddTransient<VeritabaniBaslatici>();
                });
        }

        /// <summary>Veritabanını oluşturur/başlangıç verisini yükler. Hata olursa kullanıcıya Türkçe mesaj gösterir.</summary>
        static bool VeritabaniniHazirla(IServiceProvider services)
        {
            try
            {
                services.GetRequiredService<VeritabaniBaslatici>().Baslat();
                return true;
            }
            catch (Exception ex) when (ex is SqliteException or DbUpdateException or IOException or UnauthorizedAccessException)
            {
                XtraMessageBox.Show(
                    "Veritabanı hazırlanamadı. Uygulama kapatılacak.\n\n" +
                    $"Dosya: {VeritabaniBaslatici.VeritabaniYolu}\n" +
                    $"Ayrıntı: {ex.GetBaseException().Message}",
                    "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
