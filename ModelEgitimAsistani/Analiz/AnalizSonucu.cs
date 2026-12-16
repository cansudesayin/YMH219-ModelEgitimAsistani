using System.Text;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// Dosyadan okunan TEK bir eğitim örneği: alan adı → değer çiftleri.
    /// CSV'de bir satır (sütun adı → hücre), JSON'da bir nesne (özellik → değer),
    /// düz metinde bir paragraf (tek alan: "metin").
    /// </summary>
    public sealed record VeriOrnegi(IReadOnlyList<KeyValuePair<string, string>> Alanlar)
    {
        /// <summary>Örneğin modelin göreceği metni: tüm alan değerleri alt alta.</summary>
        public string Metin => string.Join("\n", Alanlar.Select(a => a.Value));

        /// <summary>Verilen adlı alanın değeri (büyük/küçük harf duyarsız); yoksa null.</summary>
        public string? Deger(string alanAdi) =>
            Alanlar.FirstOrDefault(a => string.Equals(a.Key, alanAdi, StringComparison.OrdinalIgnoreCase)).Value;
    }

    /// <summary>
    /// Bir analizcinin dosyayı ayrıştırdıktan sonra ortak hesaplama adımına verdiği ara sonuç.
    /// </summary>
    /// <param name="Ornekler">Okunan örnekler.</param>
    /// <param name="Alanlar">Dosyadaki alan (sütun) adları; düz metinde tek alan.</param>
    /// <param name="Uyarilar">Okuma sırasında atlanan/düzeltilen durumlar (analizi durdurmaz).</param>
    public sealed record OkumaSonucu(List<VeriOrnegi> Ornekler, List<string> Alanlar, List<string> Uyarilar);

    /// <summary>
    /// Bir veri setinin analiz sonucu (değiştirilemez <c>record</c>). Servis bunu
    /// <see cref="VeriSeti.AnalizSonucunuKaydet"/> ile veritabanına yazar; ekran ayrıntıyı bundan gösterir.
    /// </summary>
    public sealed record AnalizSonucu(
        VeriFormati Format,
        long DosyaBoyutuBayt,
        int OrnekSayisi,
        int OrtalamaToken,
        int MaksimumToken,
        string Dil,
        GorevTuru GorevTuru,
        string GorevGerekcesi,
        IReadOnlyList<string> Alanlar,
        IReadOnlyDictionary<string, int>? EtiketDagilimi,
        IReadOnlyList<string> Uyarilar)
    {
        /// <summary>Veritabanındaki AnalizOzeti sütununun sınırı (Yapilandirmalar.cs ile aynı).</summary>
        public const int OzetEnFazlaKarakter = 2000;

        /// <summary>
        /// Kullanıcıya gösterilen ve veritabanına kaydedilen Türkçe özet metni.
        /// Örnek: "45 örnek · alanlar: soru, cevap · ortalama ~38, en uzun ~95 token · Türkçe ...".
        /// </summary>
        public string OzetMetni()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{OrnekSayisi:N0} örnek okundu ({Format.GorunenAd()}, {BoyutMetni(DosyaBoyutuBayt)}).");
            sb.AppendLine($"Alanlar: {string.Join(", ", Alanlar)}.");
            sb.AppendLine($"Uzunluk: örnek başına ortalama ~{OrtalamaToken:N0} token, en uzun ~{MaksimumToken:N0} token.");
            sb.AppendLine($"Dil: {Dil}.");
            sb.AppendLine($"Görev tahmini: {GorevTuru.GorunenAd()}. {GorevGerekcesi}");

            if (EtiketDagilimi is { Count: > 0 })
                sb.AppendLine("Etiket dağılımı: " +
                              string.Join(", ", EtiketDagilimi.OrderByDescending(e => e.Value).Select(e => $"{e.Key} {e.Value}")) + ".");

            foreach (var uyari in Uyarilar)
                sb.AppendLine($"Uyarı: {uyari}");

            sb.Append("(Token sayıları tahminidir: Türkçe için ~3, İngilizce için ~4 karakter = 1 token.)");

            var metin = sb.ToString();
            return metin.Length <= OzetEnFazlaKarakter ? metin : metin[..(OzetEnFazlaKarakter - 1)] + "…";
        }

        public static string BoyutMetni(long bayt) => bayt switch
        {
            < 1024 => $"{bayt} bayt",
            < 1024 * 1024 => $"{bayt / 1024.0:0.#} KB",
            _ => $"{bayt / 1024.0 / 1024.0:0.#} MB",
        };
    }
}
