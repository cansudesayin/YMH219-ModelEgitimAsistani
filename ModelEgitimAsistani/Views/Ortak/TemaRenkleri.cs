using DevExpress.LookAndFeel;
using DevExpress.Skins;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Bir tablo hücresinde veya kartta gösterilen renkli etiket (rozet).
    /// record: değiştirilemez, küçük bir veri nesnesi.
    /// </summary>
    public sealed record Rozet(string Metin, Color Renk);

    /// <summary>
    /// Uygulamadaki TÜM renkler buradan gelir; böylece görünüm her ekranda tutarlı kalır.
    ///
    /// Tek vurgu rengi kuralı: vurgu rengi sabit bir değer değil, WXI temasının kendi birincil ("Primary") rengidir.
    /// Durum renkleri (gri / turuncu / yeşil) vurgu rengi değil, anlam taşıyan sabit renklerdir.
    /// </summary>
    public static class TemaRenkleri
    {
        /// <summary>WXI teması yüklenemezse kullanılacak birincil renk (WXI'nın kendi mavisi).</summary>
        static readonly Color YedekVurgu = Color.FromArgb(0, 103, 192);

        /// <summary>
        /// Temanın vurgu rengi, GERÇEK RGB değeriyle. Dikkat: <c>DXSkinColors.FillColors.Primary</c> sembolik bir renktir
        /// ("@Primary", RGB = 0,0,0); onu yalnızca DevExpress kontrolleri çözer. HTML metni ve GDI çizimi (rozet, grafik)
        /// için gerçek değer gerekir; bu yüzden renk temanın renk tablosundan okunur.
        /// </summary>
        public static Color Vurgu
        {
            get
            {
                var renk = CommonSkins.GetSkin(UserLookAndFeel.Default).Colors.GetColor("Primary");
                return renk.IsEmpty || renk.ToArgb() == Color.Black.ToArgb() ? YedekVurgu : renk;
            }
        }

        /// <summary>Kart zemini: temanın pencere rengi (WXI'da beyaz).</summary>
        public static Color KartZemini => TemaRengi("Window", Color.White);

        /// <summary>Temanın ana yazı rengi.</summary>
        public static Color Yazi => TemaRengi("WindowText", Color.FromArgb(0x1F, 0x29, 0x37));

        /// <summary>İnce kenarlık (kartlar, paneller).</summary>
        public static readonly Color Kenarlik = Color.FromArgb(0xE1, 0xE4, 0xE8);

        static Color TemaRengi(string ad, Color yedek)
        {
            var renk = CommonSkins.GetSkin(UserLookAndFeel.Default).Colors.GetColor(ad);
            return renk.IsEmpty || renk.A == 0 ? yedek : renk;
        }

        // Beyaz yazı okunabilsin diye bilerek koyu tonlar seçildi.
        public static readonly Color Gri = Color.FromArgb(0x6B, 0x72, 0x80);
        public static readonly Color Turuncu = Color.FromArgb(0xD9, 0x77, 0x06);
        public static readonly Color Yesil = Color.FromArgb(0x16, 0x84, 0x4F);

        /// <summary>Eğitim durumuna göre rozet: Bekliyor gri, Çalışıyor turuncu, Bitti yeşil.</summary>
        public static Rozet EgitimDurumuRozeti(EgitimDurumu durum) => durum switch
        {
            EgitimDurumu.Bekliyor => new Rozet(durum.GorunenAd(), Gri),
            EgitimDurumu.Calisiyor => new Rozet(durum.GorunenAd(), Turuncu),
            EgitimDurumu.Bitti => new Rozet(durum.GorunenAd(), Yesil),
            _ => new Rozet(durum.GorunenAd(), Gri),
        };

        /// <summary>Aktif / Pasif rozeti (kullanıcı ve model listeleri için).</summary>
        public static Rozet AktiflikRozeti(bool aktif) =>
            aktif ? new Rozet("Aktif", Yesil) : new Rozet("Pasif", Gri);

        /// <summary>Veri setinin analiz durumu: analiz edildiyse yeşil, beklemedeyse gri.</summary>
        public static Rozet AnalizRozeti(bool analizEdildi) =>
            analizEdildi ? new Rozet("Analiz edildi", Yesil) : new Rozet("Analiz bekliyor", Gri);

        /// <summary>
        /// Öneriyi hangi stratejinin ürettiği: yapay zekâ vurgu renginde, kural tabanlı gri.
        /// Metin önerinin kendi etiketidir, ör. "Yapay Zekâ (Ollama · qwen2.5:3b)".
        /// </summary>
        public static Rozet StratejiRozeti(Oneri oneri) =>
            new(oneri.StratejiEtiketi, oneri.Strateji == OneriStratejisi.YapayZeka ? Vurgu : Gri);

        /// <summary>Yalnızca strateji bilinen yerler için (ör. rapor tablosu): kısa metin, dar sütuna sığsın.</summary>
        public static Rozet StratejiRozeti(OneriStratejisi strateji) =>
            strateji == OneriStratejisi.YapayZeka ? new("Yapay zekâ", Vurgu) : new("Kural tabanlı", Gri);
    }
}
