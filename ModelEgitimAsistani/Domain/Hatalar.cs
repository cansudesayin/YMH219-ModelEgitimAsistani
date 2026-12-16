namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Kullanıcının girdiği bir değer kurala uymadığında fırlatılır (ör. boş ad, geçersiz e-posta).
    /// Exception sınıfından KALITIM ile türetilmiş özel bir istisnadır; formlar bunu yakalayıp
    /// mesajı kullanıcıya uyarı olarak gösterir.
    /// </summary>
    public class DogrulamaException : Exception
    {
        /// <summary>Hatanın ait olduğu alanın adı (ör. "Kullanıcı adı"). Formda ilgili kutuyu işaretlemek için kullanılır.</summary>
        public string? AlanAdi { get; }

        public DogrulamaException(string mesaj, string? alanAdi = null) : base(mesaj)
        {
            AlanAdi = alanAdi;
        }
    }

    /// <summary>
    /// Bir iş kuralı ihlal edilmek üzere olduğunda fırlatılır (ör. "Kendi hesabınızı silemezsiniz",
    /// "Son yöneticiyi silemezsiniz"). Veri geçerlidir ama kural gereği işleme izin verilmez.
    /// </summary>
    public class IsKuraliException(string mesaj) : Exception(mesaj);

    /// <summary>
    /// Veri seti dosyası analiz edilemediğinde fırlatılır (ör. bozuk JSON, kapanmamış CSV tırnağı,
    /// dosya bulunamadı). Mesaj kullanıcıya doğrudan gösterilecek Türkçe açıklamadır.
    /// </summary>
    public class AnalizException(string mesaj) : Exception(mesaj);

    /// <summary>
    /// Bir eğitim işinin izin verilmeyen bir duruma geçirilmeye çalışıldığında fırlatılır
    /// (ör. "Bitti" durumundaki bir işi yeniden başlatmak).
    /// </summary>
    public class DurumGecisiException : InvalidOperationException
    {
        public DurumGecisiException(string mesaj) : base(mesaj) { }
    }
}
