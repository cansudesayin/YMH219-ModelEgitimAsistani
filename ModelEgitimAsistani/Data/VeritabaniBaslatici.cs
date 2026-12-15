using Microsoft.EntityFrameworkCore;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Data
{
    /// <summary>
    /// Uygulama açılırken veritabanını hazırlar:
    ///  1) .db dosyası ve tablolar yoksa oluşturur,
    ///  2) Modeller tablosu boşsa Qwen kataloğunu yükler,
    ///  3) Hiç kullanıcı yoksa varsayılan yönetici hesabını ekler.
    /// </summary>
    public class VeritabaniBaslatici(IDbContextFactory<AppDbContext> contextFactory)
    {
        public const string VarsayilanYoneticiAdi = "admin";
        public const string VarsayilanYoneticiSifresi = "admin123";

        /// <summary>Veritabanı dosyasının yolu: programın yanındaki "Veri" klasörü.</summary>
        public static string VeritabaniYolu { get; } =
            Path.Combine(AppContext.BaseDirectory, "Veri", "ModelEgitimAsistani.db");

        public static string BaglantiCumlesi => $"Data Source={VeritabaniYolu}";

        public void Baslat()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(VeritabaniYolu)!);

            using var db = contextFactory.CreateDbContext();
            db.Database.EnsureCreated();

            if (!db.Modeller.Any())
                db.Modeller.AddRange(QwenKatalogu.Olustur());

            if (!db.Kullanicilar.Any())
                db.Kullanicilar.Add(new Kullanici(VarsayilanYoneticiAdi, "Sistem Yöneticisi", null,
                                                  KullaniciRolu.Yonetici, VarsayilanYoneticiSifresi));

            db.SaveChanges();
        }
    }
}
