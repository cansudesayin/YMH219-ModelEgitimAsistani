using Microsoft.EntityFrameworkCore;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Data
{
    /// <summary>
    /// Entity Framework Core veritabanı bağlamı. Her DbSet bir tabloyu temsil eder.
    /// Tablo ayrıntıları (sütun uzunlukları, ilişkiler, silme kuralları) "Yapilandirmalar" klasöründeki
    /// IEntityTypeConfiguration sınıflarında tanımlıdır.
    /// </summary>
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
        public DbSet<Proje> Projeler => Set<Proje>();
        public DbSet<VeriSeti> VeriSetleri => Set<VeriSeti>();
        public DbSet<QwenModel> Modeller => Set<QwenModel>();
        public DbSet<Oneri> Oneriler => Set<Oneri>();
        public DbSet<TrainingJob> EgitimIsleri => Set<TrainingJob>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Bu derlemedeki tüm IEntityTypeConfiguration<T> sınıflarını bulup uygular.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // Enum'lar veritabanında sayı yerine okunabilir metin olarak saklansın (ör. "Bekliyor").
            configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
        }
    }
}
