namespace ModelEgitimAsistani.Repositories
{
    /// <summary>
    /// Veritabanı işlemi başarısız olduğunda repository katmanının fırlattığı, kullanıcıya
    /// gösterilebilecek Türkçe mesajlı istisna. Asıl teknik hata <see cref="Exception.InnerException"/> içinde saklanır.
    /// </summary>
    public class VeriErisimException : Exception
    {
        public VeriErisimException(string mesaj, Exception? icHata = null) : base(mesaj, icHata) { }
    }
}
