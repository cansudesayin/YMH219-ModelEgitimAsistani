using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;

namespace ModelEgitimAsistani.Services.Kimlik
{
    /// <summary>
    /// Kullanıcı adı veya şifre yanlış olduğunda ya da hesap pasif olduğunda fırlatılır.
    /// Exception sınıfından kalıtımla türetilmiş özel istisnadır.
    /// </summary>
    public class KimlikDogrulamaException(string mesaj) : Exception(mesaj);

    /// <summary>
    /// Giriş işlemini tanımlayan arayüz. Giriş formu bu ARAYÜZE bağımlıdır;
    /// ileride farklı bir doğrulama yöntemi (ör. Windows hesabı) yazılsa form değişmez.
    /// </summary>
    public interface IKimlikDogrulamaServisi
    {
        /// <summary>Bilgiler doğruysa kullanıcıyı döndürür; değilse özel bir istisna fırlatır.</summary>
        Task<Kullanici> GirisYapAsync(string? kullaniciAdi, string? sifre);
    }

    /// <summary>
    /// Kullanıcıyı repository'den bulur, şifreyi hash üzerinden doğrular, son giriş zamanını kaydeder.
    /// </summary>
    public class KimlikDogrulamaServisi(IRepository<Kullanici> kullanicilar) : IKimlikDogrulamaServisi
    {
        /// <summary>
        /// "Kullanıcı yok" ile "şifre yanlış" için AYNI mesaj verilir; böylece kötü niyetli biri
        /// hangi kullanıcı adlarının kayıtlı olduğunu öğrenemez.
        /// </summary>
        public const string GenelHataMesaji = "Kullanıcı adı veya şifre hatalı.";

        // Kullanıcı bulunamasa bile bir hash doğrulaması yapılır; yanıt süresi farkından kullanıcı varlığı anlaşılmasın.
        static readonly string SahteHash = SifreHasher.Hashle("sahte-sifre");

        public async Task<Kullanici> GirisYapAsync(string? kullaniciAdi, string? sifre)
        {
            var ad = Dogrula.ZorunluMetin(kullaniciAdi, "Kullanıcı adı", enFazla: 50);
            if (string.IsNullOrEmpty(sifre))
                throw new DogrulamaException("Şifre boş bırakılamaz.", "Şifre");

            var kullanici = await kullanicilar.BulAsync(k => k.KullaniciAdi == ad);

            if (kullanici is null)
            {
                SifreHasher.Dogrula(sifre, SahteHash);
                throw new KimlikDogrulamaException(GenelHataMesaji);
            }

            if (!kullanici.SifreDogruMu(sifre))
                throw new KimlikDogrulamaException(GenelHataMesaji);

            // Pasif hesap kontrolü şifre doğrulandıktan SONRA yapılır (şifreyi bilmeyen biri hesabın durumunu öğrenemez).
            if (!kullanici.AktifMi)
                throw new KimlikDogrulamaException("Hesabınız pasif durumda. Lütfen yöneticinizle iletişime geçin.");

            await kullanicilar.GuncelleAsync(kullanici.Id, k => k.GirisYapildi());
            return kullanici;
        }
    }
}
