using System.Text.RegularExpressions;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Varlıkların yapıcı ve güncelleme metotlarında kullanılan ortak doğrulama yardımcıları.
    /// Kural ihlalinde Türkçe mesajlı <see cref="DogrulamaException"/> fırlatır.
    /// </summary>
    public static partial class Dogrula
    {
        /// <summary>Boş olamayan, uzunluğu sınırlı metin. Baş/son boşlukları temizlenmiş halini döndürür.</summary>
        public static string ZorunluMetin(string? deger, string alanAdi, int enAz = 1, int enFazla = 200)
        {
            var temiz = deger?.Trim() ?? string.Empty;
            if (temiz.Length == 0)
                throw new DogrulamaException($"{alanAdi} boş bırakılamaz.", alanAdi);
            if (temiz.Length < enAz)
                throw new DogrulamaException($"{alanAdi} en az {enAz} karakter olmalıdır.", alanAdi);
            if (temiz.Length > enFazla)
                throw new DogrulamaException($"{alanAdi} en fazla {enFazla} karakter olabilir.", alanAdi);
            return temiz;
        }

        /// <summary>Boş bırakılabilen metin. Boşsa null döner.</summary>
        public static string? SecimliMetin(string? deger, string alanAdi, int enFazla = 500)
        {
            var temiz = deger?.Trim();
            if (string.IsNullOrEmpty(temiz))
                return null;
            if (temiz.Length > enFazla)
                throw new DogrulamaException($"{alanAdi} en fazla {enFazla} karakter olabilir.", alanAdi);
            return temiz;
        }

        /// <summary>Sayının [enAz, enFazla] aralığında olduğunu kontrol eder.</summary>
        public static T Aralik<T>(T deger, T enAz, T enFazla, string alanAdi) where T : IComparable<T>
        {
            if (deger.CompareTo(enAz) < 0 || deger.CompareTo(enFazla) > 0)
                throw new DogrulamaException($"{alanAdi} {enAz} ile {enFazla} arasında olmalıdır.", alanAdi);
            return deger;
        }

        /// <summary>Kimlik (yabancı anahtar) değerinin seçilmiş olduğunu kontrol eder.</summary>
        public static int Secilmis(int id, string alanAdi)
        {
            if (id <= 0)
                throw new DogrulamaException($"Lütfen bir {alanAdi} seçin.", alanAdi);
            return id;
        }

        public static string? Eposta(string? deger)
        {
            var temiz = SecimliMetin(deger, "E-posta", 150);
            if (temiz is not null && !EpostaDeseni().IsMatch(temiz))
                throw new DogrulamaException("E-posta adresi geçerli biçimde değil (ör. ad@ornek.com).", "E-posta");
            return temiz;
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
        private static partial Regex EpostaDeseni();
    }
}
