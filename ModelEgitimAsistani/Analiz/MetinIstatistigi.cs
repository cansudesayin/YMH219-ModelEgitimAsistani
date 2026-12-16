using System.Globalization;
using System.Text.RegularExpressions;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// Metinle ilgili yardımcı hesaplar: dil tahmini ve yaklaşık token sayısı.
    /// Durum (alan) tutmadığı için <c>static</c> bir yardımcı sınıftır.
    /// </summary>
    public static partial class MetinIstatistigi
    {
        static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

        static readonly HashSet<string> TurkceSozcukler =
        [
            "ve", "bir", "bu", "için", "ile", "da", "de", "mi", "mı", "çok", "ne", "gibi", "daha", "olarak",
            "var", "ama", "ben", "sen", "o", "şu", "her", "en", "nasıl", "neden", "değil", "olan", "kadar", "sonra",
        ];

        static readonly HashSet<string> IngilizceSozcukler =
        [
            "the", "and", "is", "of", "to", "in", "it", "you", "that", "for", "with", "this", "are", "was",
            "be", "on", "not", "have", "what", "how", "can", "your", "from", "an",
        ];

        [GeneratedRegex(@"\p{L}+")]
        private static partial Regex SozcukDeseni();

        /// <summary>
        /// Metnin dilini tahmin eder: "Türkçe", "İngilizce", "Karışık (Türkçe ve İngilizce)" veya "Belirsiz".
        /// Yöntem: sık kullanılan bağlaç/zamirleri ve Türkçeye özgü harfleri (ç, ğ, ı, ö, ş, ü) sayar.
        /// Büyük dosyalarda yalnızca ilk <paramref name="enFazlaKarakter"/> karaktere bakılır (hız için).
        /// </summary>
        public static string DilTahminEt(string metin, int enFazlaKarakter = 200_000)
        {
            if (metin.Length > enFazlaKarakter) metin = metin[..enFazlaKarakter];

            int tr = 0, en = 0;
            foreach (Match m in SozcukDeseni().Matches(metin))
            {
                // Dikkat: Türkçe kültürde "I".ToLower() → "ı" olur; İngilizce "It", "I" sözcükleri Türkçe sanılmasın
                // diye Türkçe kontrol Türkçe kültürle, İngilizce ve harf kontrolü kültürden bağımsız küçültmeyle yapılır.
                var sozcukTr = m.Value.ToLower(Turkce);
                var sozcuk = m.Value.ToLowerInvariant();
                if (TurkceSozcukler.Contains(sozcukTr)) tr++;
                if (IngilizceSozcukler.Contains(sozcuk)) en++;
                if (sozcuk.IndexOfAny(['ç', 'ğ', 'ı', 'ö', 'ş', 'ü']) >= 0) tr++;
            }

            if (tr == 0 && en == 0) return "Belirsiz";
            if (tr >= en * 3) return "Türkçe";
            if (en >= tr * 3) return "İngilizce";
            return "Karışık (Türkçe ve İngilizce)";
        }

        /// <summary>
        /// Yaklaşık token sayısı. Gerçek sayı modelin tokenizer'ına bağlıdır; burada amaç
        /// "maksimum dizi uzunluğu" önerisi için kaba bir ölçüdür. Qwen tokenizer'ı Türkçede
        /// yaklaşık 3, İngilizcede yaklaşık 4 karakteri bir token yapar.
        /// </summary>
        public static int TokenTahminEt(string metin, string dil)
        {
            if (string.IsNullOrWhiteSpace(metin)) return 0;
            var karakterBasinaToken = dil == "İngilizce" ? 4.0 : 3.0;
            return Math.Max(1, (int)Math.Ceiling(metin.Length / karakterBasinaToken));
        }

        /// <summary>
        /// Alan adını karşılaştırma için sadeleştirir: küçük harf, Türkçe harfler İngilizce karşılığına,
        /// harf/rakam dışı karakterler atılır ("Soru_Metni" → "sorumetni", "Çıktı" → "cikti").
        /// </summary>
        public static string AlanAdiniSadelestir(string ad)
        {
            var kucuk = ad.ToLower(Turkce)
                .Replace('ç', 'c').Replace('ğ', 'g').Replace('ı', 'i')
                .Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u');
            return new string(kucuk.Where(char.IsLetterOrDigit).ToArray());
        }
    }
}
