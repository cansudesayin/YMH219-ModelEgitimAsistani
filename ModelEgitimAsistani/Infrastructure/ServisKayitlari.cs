using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Analiz;
using Microsoft.Extensions.Configuration;
using ModelEgitimAsistani.OneriMotoru;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views;

namespace ModelEgitimAsistani.Infrastructure
{
    /// <summary>
    /// DI kayıtlarını gruplar halinde toplayan uzantı metotları. Program.cs sade kalır.
    /// </summary>
    public static class ServisKayitlari
    {
        public static IServiceCollection AddVeriKatmani(this IServiceCollection services)
        {
            // WinForms'ta uzun ömürlü tek bir DbContext yerine, her işlem için kısa ömürlü
            // bağlam üreten bir "fabrika" kullanılır.
            services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(VeritabaniBaslatici.BaglantiCumlesi));
            services.AddTransient<VeritabaniBaslatici>();

            // Repository'ler durum (state) tutmadığı için tek örnek (singleton) yeterlidir.
            // Ekranlar ARAYÜZÜ ister (IRepository<Proje>), DI somut sınıfı (ProjeRepository) verir.
            services.AddSingleton<IRepository<Kullanici>, KullaniciRepository>();
            services.AddSingleton<IRepository<Proje>, ProjeRepository>();
            services.AddSingleton<IRepository<VeriSeti>, VeriSetiRepository>();
            services.AddSingleton<IRepository<QwenModel>, QwenModelRepository>();
            services.AddSingleton<IRepository<Oneri>, OneriRepository>();
            services.AddSingleton<IRepository<TrainingJob>, EgitimIsiRepository>();

            return services;
        }

        /// <summary>Giriş/oturum servisleri ve giriş formu.</summary>
        public static IServiceCollection AddKimlik(this IServiceCollection services)
        {
            services.AddSingleton<OturumBilgisi>();                                  // tüm ekranlar aynı oturumu görür
            services.AddSingleton<IKimlikDogrulamaServisi, KimlikDogrulamaServisi>();
            services.AddTransient<GirisForm>();
            services.AddSingleton<KullaniciServisi>();   // kullanıcı iş kuralları (kendini silemez, son yönetici...)
            return services;
        }

        /// <summary>Menüden açılan ekranlar. Her açılışta yeni örnek üretilir (transient).</summary>
        public static IServiceCollection AddEkranlar(this IServiceCollection services)
        {
            services.AddSingleton<ModelKatalogServisi>();
            services.AddSingleton<ProjeServisi>();
            services.AddTransient<KullanicilarView>();
            services.AddTransient<ProjelerView>();
            services.AddSingleton<AnalyzerFactory>();
            services.AddSingleton<VeriSetiServisi>();
            services.AddTransient<VeriSetleriView>();
            services.AddTransient<ModelKatalogView>();

            services.AddSingleton<OneriServisi>();
            services.AddTransient<OnerilerView>();

            services.AddSingleton<EgitimServisi>();
            services.AddSingleton<Egitim.EgitimYoneticisi>();   // tek örnek: arka planda süren eğitimler her ekrandan görünsün
            services.AddTransient<EgitimIsleriView>();

            // Colab dışa aktarımı: aynı taban sınıfa birden çok kayıt → servis IEnumerable<DisaAktarici> olarak HEPSİNİ alır.
            // Yeni biçim eklemek için buraya bir satır eklemek yeterli (servis değişmez).
            services.AddSingleton<DisaAktarim.DisaAktarici, DisaAktarim.BeniokuDisaAktarici>();
            services.AddSingleton<DisaAktarim.DisaAktarici, DisaAktarim.NotebookDisaAktarici>();
            services.AddSingleton<DisaAktarim.DisaAktarici, DisaAktarim.JsonDisaAktarici>();
            services.AddSingleton<DisaAktarim.DisaAktarici, DisaAktarim.YamlDisaAktarici>();
            services.AddSingleton<ColabDisaAktarmaServisi>();

            services.AddSingleton<AnaSayfaServisi>();
            services.AddTransient<AnaSayfaView>();

            // Raporlar: aynı soyut taban sınıfa birden çok kayıt (Colab dışa aktarımıyla aynı yöntem). Listedeki sıra = kayıt sırası.
            services.AddSingleton<Raporlar.Rapor, Raporlar.ProjeOzetiRaporu>();
            services.AddSingleton<Raporlar.Rapor, Raporlar.VeriSetiRaporu>();
            services.AddSingleton<Raporlar.Rapor, Raporlar.OneriRaporu>();
            services.AddSingleton<Raporlar.Rapor, Raporlar.EgitimIsleriRaporu>();
            services.AddSingleton<RaporServisi>();
            services.AddTransient<RaporlarView>();
            return services;
        }

        /// <summary>
        /// Öneri stratejileri ve Ollama. Ayarlar appsettings.json'un "Ollama" bölümünden okunur (koda gömülmez).
        /// Hepsi tek örnek: HttpClient'ın bir kez oluşturulması önerilir; ısıtıcının durumu her yerde aynı görünmeli.
        /// </summary>
        public static IServiceCollection AddYapayZeka(this IServiceCollection services, IConfiguration ayarlar)
        {
            services.Configure<OllamaAyarlari>(ayarlar.GetSection("Ollama"));
            services.AddSingleton<OllamaIstemcisi>();
            services.AddSingleton<OllamaIsitici>();
            services.AddSingleton<RuleBasedRecommender>();   // Strategy 1: kural tabanlı
            services.AddSingleton<LlmRecommender>();         // Strategy 2: yapay zekâ (Ollama)
            return services;
        }
    }
}
