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
            SemayiGuncelle(db);

            if (!db.Modeller.Any())
                db.Modeller.AddRange(QwenKatalogu.Olustur());

            if (!db.Kullanicilar.Any())
                db.Kullanicilar.Add(new Kullanici(VarsayilanYoneticiAdi, "Sistem Yöneticisi", null,
                                                  KullaniciRolu.Yonetici, VarsayilanYoneticiSifresi));

            db.SaveChanges();
        }

        /// <summary>
        /// EnsureCreated var olan veritabanına sonradan eklenen sütunları EKLEMEZ. Önceki sürümle oluşturulmuş
        /// bir .db dosyası silinmeden kullanılabilsin diye eksik sütunlar burada elle eklenir (küçük bir "göç").
        /// </summary>
        static void SemayiGuncelle(AppDbContext db)
        {
            // 6. adım: önerilerde hedef GPU belleği ve ayarların elle düzenlenme zamanı
            SutunYoksaEkle(db, "Oneriler", "HedefVramGb", "INTEGER NOT NULL DEFAULT 15");
            SutunYoksaEkle(db, "Oneriler", "AyarlarDuzenlenmeTarihi", "TEXT NULL");
            // 6b: yapay zekâ önerisinde kullanılan model ve yanıt süresi
            SutunYoksaEkle(db, "Oneriler", "YapayZekaModeli", "TEXT NULL");
            SutunYoksaEkle(db, "Oneriler", "YanitSuresiMs", "INTEGER NULL");
            // 7b: eğitim işinin loss geçmişi (grafik)
            SutunYoksaEkle(db, "EgitimIsleri", "KayipGecmisi", "TEXT NULL");
            SutunYoksaEkle(db, "EgitimIsleri", "DisaAktarmaTarihi", "TEXT NULL");
        }

        static void SutunYoksaEkle(AppDbContext db, string tablo, string sutun, string tanim)
        {
            var baglanti = db.Database.GetDbConnection();
            if (baglanti.State != System.Data.ConnectionState.Open)
                baglanti.Open();

            using (var komut = baglanti.CreateCommand())
            {
                // pragma_table_info: SQLite'ın tablo sütunlarını listeleyen yerleşik tablo fonksiyonu
                komut.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{tablo}') WHERE name = '{sutun}'";
                if (Convert.ToInt32(komut.ExecuteScalar()) > 0)
                    return;
            }
            using var ekle = baglanti.CreateCommand();
            ekle.CommandText = $"ALTER TABLE \"{tablo}\" ADD COLUMN \"{sutun}\" {tanim}";
            ekle.ExecuteNonQuery();
        }
    }
}
