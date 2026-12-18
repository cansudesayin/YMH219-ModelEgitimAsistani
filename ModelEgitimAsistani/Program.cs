using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Infrastructure;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views;
using ModelEgitimAsistani.Views.Ortak;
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

            // Tek tema, tek vurgu rengi: WXI. DevExpress'in kendi yazıları (arama paneli, Evet/Hayır) Türkçe olsun.
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
            TurkceYerellestirme.Uygula();

            var host = CreateHostBuilder().Build();

            if (!VeritabaniniHazirla(host.Services))
                return;

            var oturum = host.Services.GetRequiredService<OturumBilgisi>();

            // Giriş → ana pencere döngüsü. "Çıkış Yap" oturumu kapatıp pencereyi kapatır; bu durumda
            // giriş ekranı yeniden açılır. Pencere başka şekilde (X ile) kapatılırsa uygulama biter.
            while (true)
            {
                using (var giris = host.Services.GetRequiredService<GirisForm>())
                {
                    if (giris.ShowDialog() != DialogResult.OK)
                        return;
                }

                // Yapay zekâ modelini ARKA PLANDA belleğe yükle: kullanıcı menülerde gezinirken model hazırlanır,
                // ilk öneride ~40 sn'lik yükleme beklenmez. Hata fırlatmaz; sonuç ana pencerede durum olarak görünür.
                _ = host.Services.GetRequiredService<OllamaIsitici>().IsitAsync();

                Application.Run(new AccordionShellForm(host.Services));

                if (oturum.OturumAcikMi)
                    return;   // oturum kapatılmadı: kullanıcı pencereyi kapattı
            }
        }

        /// <summary>
        /// Bağımlılık enjeksiyonu (DI) konteyneri burada kurulur.
        /// </summary>
        static IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                // appsettings.json programın yanından okunsun (Visual Studio'dan ya da başka klasörden başlatılsa da).
                .UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices((context, services) =>
                {
                    services.AddVeriKatmani();                        // DbContext, başlatıcı ve repository'ler
                    services.AddKimlik();                             // oturum, giriş servisi ve giriş formu
                    services.AddYapayZeka(context.Configuration);     // Ollama ayarları, ısıtıcı, öneri stratejileri
                    services.AddEkranlar();                           // menüden açılan ekranlar
                });
        }

        /// <summary>Veritabanını oluşturur/başlangıç verisini yükler. Hata olursa kullanıcıya Türkçe mesaj gösterir.</summary>
        static bool VeritabaniniHazirla(IServiceProvider services)
        {
            try
            {
                services.GetRequiredService<VeritabaniBaslatici>().Baslat();

                // Önceki oturumda eğitim sürerken uygulama kapandıysa o işler "Çalışıyor"da kalmıştır: "Bekliyor"a döndür.
                // (Henüz mesaj döngüsü yok; senkron beklemek burada güvenli.)
                services.GetRequiredService<EgitimServisi>().YarimKalanlariSifirlaAsync().GetAwaiter().GetResult();
                return true;
            }
            catch (VeriErisimException ex)
            {
                XtraMessageBox.Show($"Veritabanı hazırlanamadı. Uygulama kapatılacak.\n\nAyrıntı: {ex.Message}",
                    "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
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
