using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;
using System.Linq.Expressions;

namespace ModelEgitimAsistani.Repositories
{
    /// <summary>
    /// <see cref="IRepository{T}"/> arayüzünün ortak uygulaması. SOYUT sınıftır:
    /// her tablo için bundan türeyen küçük bir sınıf yazılır (ör. <see cref="ProjeRepository"/>).
    ///
    /// Alt sınıfların değiştirebileceği noktalar (POLİMORFİZM):
    ///  - <see cref="VarlikAdi"/>          (abstract) : mesajlarda kullanılan ad, ör. "Proje"
    ///  - <see cref="IliskileriEkle"/>     (virtual)  : listede birlikte yüklenecek ilişkili tablolar
    ///  - <see cref="Sirala"/>             (virtual)  : varsayılan sıralama
    ///  - <see cref="SilmeEngeliMesaji"/>  (virtual)  : bağlı kayıt varken silme hatası mesajı
    ///  - <see cref="TekrarKayitMesaji"/>  (virtual)  : benzersiz alan tekrarlanınca hata mesajı
    ///
    /// Her işlem kendi kısa ömürlü DbContext'ini açar ve kapatır (IDbContextFactory).
    /// </summary>
    public abstract class Repository<T>(IDbContextFactory<AppDbContext> contextFactory) : IRepository<T>
        where T : Varlik
    {
        // SQLite hata kodları (https://www.sqlite.org/rescode.html)
        const int SqliteKisitHatasi = 19;          // SQLITE_CONSTRAINT
        const int YabanciAnahtarHatasi = 787;      // SQLITE_CONSTRAINT_FOREIGNKEY
        const int RestrictHatasi = 1811;           // SQLITE_CONSTRAINT_TRIGGER: ON DELETE RESTRICT ihlali bu kodla gelir
        const int BenzersizlikHatasi = 2067;       // SQLITE_CONSTRAINT_UNIQUE

        /// <summary>Tablonun kullanıcıya gösterilen tekil adı, ör. "Kullanıcı".</summary>
        protected abstract string VarlikAdi { get; }

        protected virtual IQueryable<T> IliskileriEkle(IQueryable<T> sorgu) => sorgu;

        protected virtual IQueryable<T> Sirala(IQueryable<T> sorgu) => sorgu.OrderByDescending(x => x.Id);

        protected virtual string SilmeEngeliMesaji =>
            $"Bu {VarlikAdi.ToLower()} kaydına bağlı başka kayıtlar olduğu için silinemez.";

        protected virtual string TekrarKayitMesaji =>
            $"Aynı bilgilere sahip bir {VarlikAdi.ToLower()} kaydı zaten var.";

        // ------------------------------------------------------------------ Okuma

        public Task<List<T>> ListeleAsync(Expression<Func<T, bool>>? kosul = null) =>
            CalistirAsync("listelenirken", async db =>
            {
                IQueryable<T> sorgu = IliskileriEkle(db.Set<T>().AsNoTracking());
                if (kosul is not null)
                    sorgu = sorgu.Where(kosul);
                return await Sirala(sorgu).ToListAsync();
            });

        public Task<T?> GetirAsync(int id) => BulAsync(x => x.Id == id);

        public Task<T?> BulAsync(Expression<Func<T, bool>> kosul) =>
            CalistirAsync("okunurken", db =>
                IliskileriEkle(db.Set<T>().AsNoTracking()).FirstOrDefaultAsync(kosul));

        public Task<int> SayAsync(Expression<Func<T, bool>>? kosul = null) =>
            CalistirAsync("sayılırken", db =>
                kosul is null ? db.Set<T>().CountAsync() : db.Set<T>().CountAsync(kosul));

        // ------------------------------------------------------------------ Yazma

        public Task<T> EkleAsync(T varlik) =>
            CalistirAsync("eklenirken", async db =>
            {
                db.Set<T>().Add(varlik);
                await db.SaveChangesAsync();
                return varlik;
            });

        public Task GuncelleAsync(int id, Action<T> degisiklik) =>
            CalistirAsync("güncellenirken", async db =>
            {
                var varlik = await db.Set<T>().FindAsync(id) ?? throw KayitBulunamadi();
                degisiklik(varlik);   // Doğrulama hatası olursa DogrulamaException buradan çıkar.
                await db.SaveChangesAsync();
                return true;
            });

        public Task SilAsync(int id) =>
            CalistirAsync("silinirken", async db =>
            {
                var varlik = await db.Set<T>().FindAsync(id) ?? throw KayitBulunamadi();
                db.Set<T>().Remove(varlik);
                await db.SaveChangesAsync();
                return true;
            });

        // ------------------------------------------------------------------ Hata yönetimi

        VeriErisimException KayitBulunamadi() =>
            new($"{VarlikAdi} kaydı bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        /// <summary>
        /// Tüm veritabanı işlemleri bu metottan geçer: bağlamı açar, işlemi çalıştırır ve
        /// teknik hataları kullanıcıya gösterilebilecek Türkçe <see cref="VeriErisimException"/>'a çevirir.
        /// <see cref="DogrulamaException"/> ve <see cref="DurumGecisiException"/> olduğu gibi geçer.
        /// </summary>
        protected async Task<TSonuc> CalistirAsync<TSonuc>(string islem, Func<AppDbContext, Task<TSonuc>> islemGovdesi)
        {
            try
            {
                await using var db = await contextFactory.CreateDbContextAsync();
                return await islemGovdesi(db);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new VeriErisimException(
                    $"{VarlikAdi} kaydı siz düzenlerken değiştirilmiş veya silinmiş. Lütfen listeyi yenileyip tekrar deneyin.", ex);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteKisitHatasi } sql)
            {
                throw sql.SqliteExtendedErrorCode switch
                {
                    YabanciAnahtarHatasi or RestrictHatasi => new VeriErisimException(SilmeEngeliMesaji, ex),
                    BenzersizlikHatasi => new VeriErisimException(TekrarKayitMesaji, ex),
                    _ => new VeriErisimException($"{VarlikAdi} kaydı veritabanı kurallarına uymuyor; kaydedilemedi.", ex),
                };
            }
            catch (Exception ex) when (ex is DbUpdateException or SqliteException)
            {
                throw new VeriErisimException(
                    $"{VarlikAdi} kaydı {islem} bir veritabanı hatası oluştu.\nAyrıntı: {ex.GetBaseException().Message}", ex);
            }
        }
    }
}
