using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Services.Kimlik
{
    /// <summary>
    /// Şu anda oturum açmış kullanıcıyı tutar. DI'da TEK ÖRNEK (singleton) olarak kayıtlıdır;
    /// böylece tüm ekranlar aynı oturum bilgisini görür.
    ///
    /// KAPSÜLLEME: AktifKullanici dışarıdan atanamaz (private set); yalnızca OturumAc / OturumKapat ile değişir.
    /// </summary>
    public sealed class OturumBilgisi
    {
        public Kullanici? AktifKullanici { get; private set; }

        public bool OturumAcikMi => AktifKullanici is not null;

        public bool YoneticiMi => AktifKullanici?.Rol == KullaniciRolu.Yonetici;

        public void OturumAc(Kullanici kullanici)
        {
            AktifKullanici = kullanici ?? throw new ArgumentNullException(nameof(kullanici));
        }

        public void OturumKapat() => AktifKullanici = null;
    }
}
