namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Uygulama kullanıcısı (Kullanicilar tablosu).
    /// KAPSÜLLEME: özellikler "private set"; değişiklik yalnızca doğrulama yapan metotlarla olur.
    /// Şifre düz metin olarak tutulmaz; yalnızca hash'i saklanır.
    /// </summary>
    public class Kullanici : Varlik
    {
        // EF Core, veritabanından okurken nesneyi bu parametresiz yapıcıyla oluşturur.
        private Kullanici() { }

        public Kullanici(string kullaniciAdi, string adSoyad, string? eposta, KullaniciRolu rol, string sifre)
        {
            Guncelle(kullaniciAdi, adSoyad, eposta, rol, aktifMi: true);
            SifreDegistir(sifre);
        }

        public string KullaniciAdi { get; private set; } = string.Empty;
        public string AdSoyad { get; private set; } = string.Empty;
        public string? Eposta { get; private set; }
        public KullaniciRolu Rol { get; private set; }
        public bool AktifMi { get; private set; }
        public string SifreHash { get; private set; } = string.Empty;
        public DateTime? SonGirisTarihi { get; private set; }

        /// <summary>Bu kullanıcının projeleri (1-N ilişki).</summary>
        public ICollection<Proje> Projeler { get; private set; } = new List<Proje>();

        public void Guncelle(string kullaniciAdi, string adSoyad, string? eposta, KullaniciRolu rol, bool aktifMi)
        {
            KullaniciAdi = Dogrula.ZorunluMetin(kullaniciAdi, "Kullanıcı adı", enAz: 3, enFazla: 50);
            if (KullaniciAdi.Contains(' '))
                throw new DogrulamaException("Kullanıcı adı boşluk içeremez.", "Kullanıcı adı");
            AdSoyad = Dogrula.ZorunluMetin(adSoyad, "Ad soyad", enAz: 2, enFazla: 100);
            Eposta = Dogrula.Eposta(eposta);
            Rol = rol;
            AktifMi = aktifMi;
        }

        public void SifreDegistir(string yeniSifre)
        {
            if (string.IsNullOrWhiteSpace(yeniSifre) || yeniSifre.Length < 6)
                throw new DogrulamaException("Şifre en az 6 karakter olmalıdır.", "Şifre");
            SifreHash = SifreHasher.Hashle(yeniSifre);
        }

        public bool SifreDogruMu(string sifre) => SifreHasher.Dogrula(sifre, SifreHash);

        public void GirisYapildi() => SonGirisTarihi = DateTime.Now;

        public override string ToString() => $"{AdSoyad} ({KullaniciAdi})";
    }
}
