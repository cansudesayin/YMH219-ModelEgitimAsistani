namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Tüm veritabanı varlıklarının ortak SOYUT taban sınıfı.
    /// "abstract" olduğu için tek başına nesnesi oluşturulamaz; yalnızca kalıtımla kullanılır.
    /// Ortak alanlar (Id, oluşturma tarihi) burada bir kez yazılır, alt sınıflar miras alır.
    /// </summary>
    public abstract class Varlik
    {
        /// <summary>Birincil anahtar. Değerini veritabanı verir; dışarıdan değiştirilemez (private set).</summary>
        public int Id { get; private set; }

        /// <summary>Kaydın oluşturulma zamanı.</summary>
        public DateTime OlusturmaTarihi { get; private set; } = DateTime.Now;
    }
}
