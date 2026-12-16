using DevExpress.LookAndFeel;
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
    /// Tek vurgu rengi kuralı: vurgu rengi sabit bir değer değil, WXI temasının kendi birincil rengidir
    /// (<see cref="DXSkinColors.FillColors.Primary"/>). Tema değişirse kartlar ve grafikler de uyum sağlar.
    /// Durum renkleri (gri / turuncu / yeşil) vurgu rengi değil, anlam taşıyan sabit renklerdir.
    /// </summary>
    public static class TemaRenkleri
    {
        /// <summary>Temanın vurgu rengi.</summary>
        public static Color Vurgu => DXSkinColors.FillColors.Primary;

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

        /// <summary>Öneriyi hangi stratejinin ürettiği: yapay zekâ vurgu renginde, kural tabanlı gri.</summary>
        public static Rozet StratejiRozeti(OneriStratejisi strateji) => strateji switch
        {
            OneriStratejisi.YapayZeka => new Rozet("Ollama (Yapay Zekâ)", Vurgu),
            _ => new Rozet("Kural Tabanlı", Gri),
        };
    }
}
