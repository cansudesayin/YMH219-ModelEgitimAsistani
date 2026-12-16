using System.Text.Json;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// JSON ve JSONL analizcisi (<see cref="DatasetAnalyzer"/>'dan KALITIM). Desteklenen yapılar:
    ///  - Nesne dizisi: <c>[ {"soru": "...", "cevap": "..."}, ... ]</c>
    ///  - Dizi içeren nesne: <c>{ "data": [ ... ] }</c> (ilk nesne dizisi kullanılır)
    ///  - JSONL: her satırda bir JSON nesnesi (.jsonl uzantısı veya satır satır nesneler)
    /// Biçim hatasında satır ve karakter numarasını veren Türkçe mesaj üretilir.
    /// </summary>
    public class JsonAnalyzer : DatasetAnalyzer
    {
        public override VeriFormati Format => VeriFormati.Json;

        protected override OkumaSonucu OrnekleriOku(string icerik, string dosyaYolu)
        {
            var uyarilar = new List<string>();
            var ogeler = JsonlMi(icerik, dosyaYolu)
                ? JsonlOku(icerik)
                : JsonOku(icerik, uyarilar);

            var ornekler = new List<VeriOrnegi>();
            var alanlar = new List<string>();
            var atlanan = 0;
            foreach (var oge in ogeler)
            {
                var ornek = OrnegeCevir(oge);
                if (ornek is null || ornek.Alanlar.Count == 0) { atlanan++; continue; }
                ornekler.Add(ornek);
                foreach (var alan in ornek.Alanlar.Select(a => a.Key))
                    if (!alanlar.Contains(alan)) alanlar.Add(alan);
            }

            if (atlanan > 0)
                uyarilar.Add($"{atlanan} öğe nesne ya da metin olmadığı (ör. sayı, boş nesne) için atlandı.");
            var eksikAlanli = ornekler.Count(o => o.Alanlar.Count < alanlar.Count);
            if (eksikAlanli > 0)
                uyarilar.Add($"{eksikAlanli} örnekte bazı alanlar eksik.");

            return new OkumaSonucu(ornekler, alanlar, uyarilar);
        }

        /// <summary>.jsonl uzantılıysa ya da içerik "[" ile başlamayıp birden çok satırda "{" ile başlıyorsa JSONL'dir.</summary>
        static bool JsonlMi(string icerik, string dosyaYolu)
        {
            if (Path.GetExtension(dosyaYolu).Equals(".jsonl", StringComparison.OrdinalIgnoreCase)) return true;
            var dolu = icerik.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).Take(3).ToList();
            return dolu.Count >= 2 && dolu.All(s => s.StartsWith('{') && s.EndsWith('}'));
        }

        static List<JsonElement> JsonlOku(string icerik)
        {
            var sonuc = new List<JsonElement>();
            var satirlar = icerik.Split('\n');
            for (var i = 0; i < satirlar.Length; i++)
            {
                var satir = satirlar[i].Trim();
                if (satir.Length == 0) continue;
                try
                {
                    using var belge = JsonDocument.Parse(satir);
                    sonuc.Add(belge.RootElement.Clone());   // belge kapanınca öğe geçersiz olmasın diye kopyalanır
                }
                catch (JsonException)
                {
                    throw new AnalizException($"JSONL dosyasının {i + 1}. satırı geçerli bir JSON nesnesi değil. " +
                                              "Her satırda tek ve eksiksiz bir nesne olmalıdır.");
                }
            }
            return sonuc;
        }

        static List<JsonElement> JsonOku(string icerik, List<string> uyarilar)
        {
            JsonElement kok;
            try
            {
                using var belge = JsonDocument.Parse(icerik, new JsonDocumentOptions { AllowTrailingCommas = true });
                kok = belge.RootElement.Clone();
            }
            catch (JsonException ex)
            {
                // LineNumber ve BytePositionInLine 0'dan başlar; kullanıcıya 1'den başlayarak gösterilir.
                var yer = ex.LineNumber is long satir
                    ? $" {satir + 1}. satır, {(ex.BytePositionInLine ?? 0) + 1}. karakter civarında"
                    : "";
                throw new AnalizException($"JSON dosyası okunamadı:{yer} biçim hatası var. " +
                                          "Eksik virgül, tırnak ya da kapanmamış { } [ ] parantezi olabilir.");
            }

            switch (kok.ValueKind)
            {
                case JsonValueKind.Array:
                    return kok.EnumerateArray().ToList();

                case JsonValueKind.Object:
                    // { "data": [ {...}, ... ] } gibi sarmalanmış veri: ilk nesne dizisini bul.
                    foreach (var ozellik in kok.EnumerateObject())
                        if (ozellik.Value.ValueKind == JsonValueKind.Array &&
                            ozellik.Value.EnumerateArray().Any(e => e.ValueKind == JsonValueKind.Object))
                        {
                            uyarilar.Add($"Örnekler \"{ozellik.Name}\" alanındaki diziden okundu.");
                            return ozellik.Value.EnumerateArray().ToList();
                        }
                    uyarilar.Add("Dosyada tek bir nesne var; tek örnek olarak okundu.");
                    return [kok];

                default:
                    throw new AnalizException("JSON dosyasının kökü bir dizi ya da nesne olmalıdır (ör. [ {\"soru\": \"...\", \"cevap\": \"...\"} ]).");
            }
        }

        /// <summary>Bir JSON öğesini örneğe çevirir: nesne → alanlar; düz metin → tek "metin" alanı.</summary>
        static VeriOrnegi? OrnegeCevir(JsonElement oge) => oge.ValueKind switch
        {
            JsonValueKind.Object => new VeriOrnegi(oge.EnumerateObject()
                .Select(o => new KeyValuePair<string, string>(o.Name, DegeriMetneCevir(o.Value)))
                .ToList()),
            JsonValueKind.String => new VeriOrnegi([new("metin", oge.GetString() ?? "")]),
            _ => null,
        };

        /// <summary>
        /// Değeri düz metne çevirir. İç içe yapılarda (ör. sohbet verisindeki "messages" dizisi)
        /// tüm metin değerleri alt alta birleştirilir; token hesabı böylece tüm konuşmayı kapsar.
        /// </summary>
        static string DegeriMetneCevir(JsonElement deger) => deger.ValueKind switch
        {
            JsonValueKind.String => deger.GetString() ?? "",
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => deger.GetRawText(),
            JsonValueKind.Array => string.Join("\n", deger.EnumerateArray().Select(DegeriMetneCevir).Where(s => s.Length > 0)),
            JsonValueKind.Object => string.Join("\n", deger.EnumerateObject().Select(o => DegeriMetneCevir(o.Value)).Where(s => s.Length > 0)),
            _ => "",
        };
    }
}
