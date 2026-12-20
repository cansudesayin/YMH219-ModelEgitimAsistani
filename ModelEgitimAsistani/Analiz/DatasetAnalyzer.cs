using System.Text;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// Tüm veri seti analizcilerinin SOYUT taban sınıfı.
    ///
    /// KALITIM + POLİMORFİZM: <see cref="CsvAnalyzer"/>, <see cref="JsonAnalyzer"/> ve <see cref="TextAnalyzer"/>
    /// bu sınıftan türer. Çağıran kod hangi alt sınıfla çalıştığını bilmez; yalnızca <see cref="Analiz"/>'i çağırır
    /// ve doğru ayrıştırma kodu çalışma zamanında seçilir.
    ///
    /// TEMPLATE METHOD: <see cref="Analiz"/> akışı sabittir ve burada BİR KEZ yazılır:
    ///   1) dosyayı oku (try/catch, kodlama tespiti)  →  2) örnekleri ayrıştır (<see cref="OrnekleriOku"/>, SOYUT: her biçim kendisi yazar)
    ///   →  3) token/dil hesapla  →  4) görev türünü tahmin et (<see cref="GorevTuruTahminEt"/>, SANAL: alt sınıf ezebilir)  →  5) sonucu üret.
    /// </summary>
    public abstract class DatasetAnalyzer
    {
        static DatasetAnalyzer()
        {
            // Windows-1254 (Türkçe) gibi eski kod sayfalarını .NET'te kullanılabilir yapar.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        /// <summary>Bu analizcinin işlediği biçim.</summary>
        public abstract VeriFormati Format { get; }

        /// <summary>
        /// Dosya içeriğini örneklere ayırır. Biçim hatası varsa satır numarasıyla Türkçe
        /// <see cref="AnalizException"/> fırlatır.
        /// </summary>
        /// <param name="icerik">Dosyanın tüm metni.</param>
        /// <param name="dosyaYolu">Bazı biçimlerde uzantı önemlidir (ör. .jsonl).</param>
        protected abstract OkumaSonucu OrnekleriOku(string icerik, string dosyaYolu);

        /// <summary>
        /// TEMPLATE METHOD: analiz akışı. <c>sealed</c> değildir ama alt sınıfların bunu değil,
        /// <see cref="OrnekleriOku"/> ve <see cref="GorevTuruTahminEt"/> adımlarını özelleştirmesi beklenir.
        /// </summary>
        public AnalizSonucu Analiz(string dosyaYolu)
        {
            var (icerik, boyut, kodlamaUyarisi) = DosyayiOku(dosyaYolu);
            if (string.IsNullOrWhiteSpace(icerik))
                throw new AnalizException("Dosya boş ya da yalnızca boşluk içeriyor.");

            var okuma = OrnekleriOku(icerik, dosyaYolu);
            if (kodlamaUyarisi is not null) okuma.Uyarilar.Insert(0, kodlamaUyarisi);
            if (okuma.Ornekler.Count == 0)
                throw new AnalizException("Dosyada analiz edilecek örnek bulunamadı. Dosyanın içeriğini ve biçimini kontrol edin.");

            // Dil tahmini, örneklerin bir kısmının birleşik metninden yapılır.
            var dil = MetinIstatistigi.DilTahminEt(string.Join("\n", okuma.Ornekler.Take(500).Select(o => o.Metin)));
            var tokenlar = okuma.Ornekler.Select(o => MetinIstatistigi.TokenTahminEt(o.Metin, dil)).ToList();

            var (gorev, gerekce) = GorevTuruTahminEt(okuma);
            var dagilim = gorev == GorevTuru.Siniflandirma ? EtiketDagiliminiBul(okuma) : null;
            if (dagilim is { Count: > 1 } && dagilim.Values.Max() > dagilim.Values.Min() * 3)
                okuma.Uyarilar.Add("Etiketler dengesiz: en kalabalık sınıf, en az olanın 3 katından fazla. Model çoğunluk sınıfına kayabilir.");
            if (okuma.Ornekler.Count < 50)
                okuma.Uyarilar.Add($"Örnek sayısı az ({okuma.Ornekler.Count}). İnce ayar için genellikle en az birkaç yüz örnek önerilir.");

            return new AnalizSonucu(
                Format, boyut, okuma.Ornekler.Count,
                OrtalamaToken: (int)Math.Round(tokenlar.Average()),
                MaksimumToken: tokenlar.Max(),
                dil, gorev, gerekce, okuma.Alanlar, dagilim, okuma.Uyarilar);
        }

        /// <summary>
        /// Dosyanın İLK birkaç örneğini döndürür (analiz penceresindeki önizleme tablosu için). Analiz yapmaz, hiçbir şey kaydetmez:
        /// <see cref="Analiz"/> ile AYNI okuma adımlarını (<see cref="DosyayiOku"/> + alt sınıfın <see cref="OrnekleriOku"/>'su)
        /// yeniden kullanır; böylece tabloda görünen alanlar, analizin gördüğüyle birebir aynıdır (polimorfizm: biçimi alt sınıf bilir).
        /// </summary>
        public OkumaSonucu Onizle(string dosyaYolu, int adet = 5)
        {
            var (icerik, _, kodlamaUyarisi) = DosyayiOku(dosyaYolu);
            if (string.IsNullOrWhiteSpace(icerik))
                throw new AnalizException("Dosya boş ya da yalnızca boşluk içeriyor.");
            var okuma = OrnekleriOku(icerik, dosyaYolu);
            var uyarilar = kodlamaUyarisi is null ? new List<string>() : [kodlamaUyarisi];
            return new OkumaSonucu(okuma.Ornekler.Take(adet).ToList(), okuma.Alanlar, uyarilar);
        }

        // ------------------------------------------------------------ 1) Dosya okuma

        /// <summary>
        /// Dosyayı okur. Önce UTF-8 dener; geçersiz UTF-8 ise Türkçe Windows kodlamasına (1254) düşer
        /// ve bunu uyarı olarak bildirir. Dosya hataları Türkçe <see cref="AnalizException"/>'a çevrilir.
        /// </summary>
        static (string icerik, long boyut, string? uyari) DosyayiOku(string yol)
        {
            try
            {
                var baytlar = File.ReadAllBytes(yol);
                try
                {
                    var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                    var metin = utf8.GetString(baytlar);
                    return (metin.TrimStart('﻿'), baytlar.LongLength, null);   // BOM varsa at
                }
                catch (DecoderFallbackException)
                {
                    var metin = Encoding.GetEncoding(1254).GetString(baytlar);
                    return (metin, baytlar.LongLength,
                        "Dosya UTF-8 değil; Türkçe Windows kodlamasıyla (1254) okundu. Karakterler bozuk görünürse dosyayı UTF-8 olarak kaydedin.");
                }
            }
            catch (FileNotFoundException)
            {
                throw new AnalizException("Dosya bulunamadı. Taşınmış veya silinmiş olabilir; veri setini düzenleyip dosyayı yeniden seçin.");
            }
            catch (DirectoryNotFoundException)
            {
                throw new AnalizException("Dosyanın bulunduğu klasör bulunamadı. Veri setini düzenleyip dosyayı yeniden seçin.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new AnalizException("Dosyayı okuma izniniz yok.");
            }
            catch (IOException ex)
            {
                throw new AnalizException($"Dosya okunamadı (başka bir program kullanıyor olabilir): {ex.Message}");
            }
        }

        // ------------------------------------------------------------ 4) Görev türü tahmini

        /// <summary>
        /// Alan adı eşleştirmesi için sözlükler (sadeleştirilmiş: küçük harf, Türkçe harf yok).
        /// <c>internal</c>: Colab dışa aktarımı da girdi/çıktı alanını bulmak için aynı sözlükleri kullanır.
        /// </summary>
        internal static readonly string[] SoruAlanlari = ["soru", "question", "q", "prompt", "input", "girdi", "istem", "query"];
        internal static readonly string[] CevapAlanlari = ["cevap", "yanit", "answer", "a", "response", "output", "cikti", "completion"];
        internal static readonly string[] TalimatAlanlari = ["instruction", "talimat", "gorev", "system"];
        internal static readonly string[] SohbetAlanlari = ["messages", "conversations", "conversation", "mesajlar", "diyalog", "sohbet", "dialog"];
        internal static readonly string[] EtiketAlanlari = ["etiket", "label", "sinif", "class", "kategori", "category", "duygu", "sentiment", "tur", "type"];
        internal static readonly string[] OzetAlanlari = ["ozet", "summary", "abstract"];
        internal static readonly string[] KodAlanlari = ["kod", "code", "solution", "cozum"];

        /// <summary>
        /// Görev türünü ve kısa Türkçe gerekçesini tahmin eder. Varsayılan kural ALAN ADLARINA bakar
        /// (CSV ve JSON için ortak). Alan adı olmayan biçimler (düz metin) bunu EZER (override).
        /// </summary>
        protected virtual (GorevTuru gorev, string gerekce) GorevTuruTahminEt(OkumaSonucu okuma)
        {
            var alanlar = okuma.Alanlar.ToDictionary(a => a, MetinIstatistigi.AlanAdiniSadelestir);
            string? Bul(string[] adaylar) => alanlar.FirstOrDefault(a => adaylar.Contains(a.Value)).Key;

            if (Bul(SohbetAlanlari) is { } sohbet)
                return (GorevTuru.Sohbet, $"\"{sohbet}\" alanı çok turlu bir sohbet yapısını gösteriyor.");

            var soru = Bul(SoruAlanlari);
            var cevap = Bul(CevapAlanlari);
            if (Bul(TalimatAlanlari) is { } talimat && cevap is not null)
                return (GorevTuru.Sohbet, $"\"{talimat}\" ve \"{cevap}\" alanları talimat–yanıt (instruction tuning) yapısını gösteriyor.");

            if (Bul(KodAlanlari) is { } kod)
                return (GorevTuru.KodUretimi, $"\"{kod}\" alanı kod içeriyor.");

            if (Bul(OzetAlanlari) is { } ozet)
                return (GorevTuru.Ozetleme, $"\"{ozet}\" alanı her metin için bir özet içeriyor.");

            if (soru is not null && cevap is not null)
                return (GorevTuru.SoruCevap, $"\"{soru}\" ve \"{cevap}\" alanları soru–cevap çiftlerini gösteriyor.");

            if (Bul(EtiketAlanlari) is { } etiket)
            {
                var farkli = okuma.Ornekler.Select(o => o.Deger(etiket)).Where(d => !string.IsNullOrWhiteSpace(d))
                                  .Distinct(StringComparer.OrdinalIgnoreCase).Count();
                if (farkli >= 2 && farkli <= Math.Max(2, okuma.Ornekler.Count / 2))
                    return (GorevTuru.Siniflandirma, $"\"{etiket}\" alanında {farkli} farklı değer tekrar ediyor; bunlar sınıf etiketleri.");
            }

            // Alan adı tanınmadı: iki alanlı veride ilk alan çoğunlukla "?" ile bitiyorsa soru–cevaptır.
            if (okuma.Alanlar.Count == 2)
            {
                var ilk = okuma.Alanlar[0];
                var soruOrani = okuma.Ornekler.Count(o => o.Deger(ilk)?.TrimEnd().EndsWith('?') == true) / (double)okuma.Ornekler.Count;
                if (soruOrani >= 0.6)
                    return (GorevTuru.SoruCevap, $"\"{ilk}\" alanındaki değerlerin %{soruOrani * 100:0}'ı soru işaretiyle bitiyor.");
            }

            if (okuma.Alanlar.Count == 1)
                return (GorevTuru.MetinUretimi, $"Tek bir metin alanı (\"{okuma.Alanlar[0]}\") var; model bu metinlerin üslubunda metin üretmeyi öğrenir.");

            return (GorevTuru.Belirsiz,
                "Alan adlarından görev anlaşılamadı. Alanları ör. soru/cevap, metin/etiket veya instruction/output olarak adlandırırsanız tahmin iyileşir.");
        }

        /// <summary>Sınıflandırma verisinde her etiketten kaç örnek olduğunu sayar (dengesizliği görmek için).</summary>
        static Dictionary<string, int>? EtiketDagiliminiBul(OkumaSonucu okuma)
        {
            var etiket = okuma.Alanlar.FirstOrDefault(a => EtiketAlanlari.Contains(MetinIstatistigi.AlanAdiniSadelestir(a)));
            if (etiket is null) return null;
            return okuma.Ornekler
                .Select(o => o.Deger(etiket)?.Trim())
                .Where(d => !string.IsNullOrEmpty(d))
                .GroupBy(d => d!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count());
        }
    }
}
