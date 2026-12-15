using System.Security.Cryptography;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Şifreleri güvenli biçimde hash'ler. Şifrenin kendisi ASLA veritabanına yazılmaz.
    ///
    /// Yöntem: PBKDF2 (SHA-256, 100.000 tekrar) + her şifre için rastgele 16 baytlık "tuz" (salt).
    /// Tuz sayesinde aynı şifreye sahip iki kullanıcının hash'i farklı olur.
    /// Saklanan biçim: "PBKDF2$tekrar$tuz(Base64)$hash(Base64)"
    /// </summary>
    public static class SifreHasher
    {
        const int TuzBoyutu = 16;
        const int HashBoyutu = 32;
        const int TekrarSayisi = 100_000;
        static readonly HashAlgorithmName Algoritma = HashAlgorithmName.SHA256;

        public static string Hashle(string sifre)
        {
            byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, TekrarSayisi, Algoritma, HashBoyutu);
            return $"PBKDF2${TekrarSayisi}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>Girilen şifreyi, kayıtlı hash'teki tuz ile yeniden hash'leyip karşılaştırır.</summary>
        public static bool Dogrula(string sifre, string kayitliHash)
        {
            var parcalar = kayitliHash.Split('$');
            if (parcalar.Length != 4 || parcalar[0] != "PBKDF2" || !int.TryParse(parcalar[1], out int tekrar))
                return false;

            byte[] tuz = Convert.FromBase64String(parcalar[2]);
            byte[] beklenen = Convert.FromBase64String(parcalar[3]);
            byte[] hesaplanan = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, tekrar, Algoritma, beklenen.Length);

            // Sabit sürede karşılaştırma: zamanlama saldırılarına karşı.
            return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
        }
    }
}
