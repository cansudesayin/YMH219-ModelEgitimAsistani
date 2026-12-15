using ModelEgitimAsistani.Domain;
using System.Linq.Expressions;

namespace ModelEgitimAsistani.Repositories
{
    /// <summary>
    /// Tüm tablolar için ortak CRUD işlemlerini tanımlayan GENERIC ARAYÜZ.
    /// "where T : Varlik" kısıtı: yalnızca Varlik'tan türeyen sınıflar için kullanılabilir.
    ///
    /// Ekranlar bu arayüze bağımlıdır, somut sınıfa değil (Dependency Inversion).
    /// Böylece veri erişim yöntemi değişse bile ekran kodu değişmez.
    /// </summary>
    public interface IRepository<T> where T : Varlik
    {
        /// <summary>Kayıtları (ilişkili verileriyle) listeler. Koşul verilirse filtreler.</summary>
        Task<List<T>> ListeleAsync(Expression<Func<T, bool>>? kosul = null);

        /// <summary>Id'ye göre tek kayıt getirir; yoksa null.</summary>
        Task<T?> GetirAsync(int id);

        /// <summary>Koşula uyan ilk kaydı getirir; yoksa null.</summary>
        Task<T?> BulAsync(Expression<Func<T, bool>> kosul);

        /// <summary>Koşula uyan kayıt sayısı (rapor ve ana sayfa kartları için).</summary>
        Task<int> SayAsync(Expression<Func<T, bool>>? kosul = null);

        /// <summary>Yeni kayıt ekler; veritabanının verdiği Id ile birlikte geri döndürür.</summary>
        Task<T> EkleAsync(T varlik);

        /// <summary>
        /// Kaydı veritabanından okur, verilen değişikliği (ör. <c>p =&gt; p.Guncelle(...)</c>) uygular ve kaydeder.
        /// Değişiklik varlığın kendi doğrulayan metoduyla yapıldığı için kapsülleme korunur.
        /// </summary>
        Task GuncelleAsync(int id, Action<T> degisiklik);

        /// <summary>Kaydı siler. Bağlı kayıtlar nedeniyle silinemiyorsa anlamlı bir hata fırlatır.</summary>
        Task SilAsync(int id);
    }
}
