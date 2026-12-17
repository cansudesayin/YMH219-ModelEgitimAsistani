using System.Globalization;
using System.Text;
using System.Text.Json;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru.Ollama;

namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// YAPAY ZEKÂ öneri stratejisi (<see cref="IModelRecommender"/>'ın ikinci uygulaması): Ollama'da çalışan yerel
    /// Qwen modeline (varsayılan qwen2.5:3b) veri setini anlatır; modeli, rank'i, öğrenme oranını, epoch'u ve QLoRA'yı
    /// gerekçesiyle seçtirir.
    ///
    /// Güvenlik önlemleri (küçük bir dil modeli hata yapabilir):
    ///  - Model yalnızca <see cref="RuleBasedRecommender.UygunModeller"/> listesinden seçebilir; JSON şemasında bu adlar
    ///    "enum" olarak verilir, Ollama başka bir ad yazmasına izin vermez.
    ///  - Her sayısal değer makul aralıkta mı diye denetlenir; aralık dışıysa kural tabanlı değer kullanılır ve bu
    ///    kullanıcıya not olarak gösterilir.
    ///  - Model GPU'ya 16-bit LoRA ile sığmıyorsa QLoRA zorunlu tutulur.
    ///
    /// KOMPOZİSYON: Bu sınıf bir <see cref="RuleBasedRecommender"/> içerir (has-a) ve onu referans/yedek değer için kullanır.
    /// Ollama'ya ulaşılamazsa <see cref="OllamaException"/> fırlatır; servis bunu yakalayıp kural tabanlıya geçer.
    /// </summary>
    public class LlmRecommender(OllamaIstemcisi ollama, RuleBasedRecommender kuralTabanli) : IModelRecommender
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;   // modele sayılar "0.0002" biçiminde gitsin

        public OneriStratejisi Strateji => OneriStratejisi.YapayZeka;
        public string Ad => $"Yapay zekâ (Ollama · {ollama.Model})";

        /// <summary>Yanıt için beklenecek en uzun süre (ayarlardan); ekranda kullanıcıya söylenir.</summary>
        public int ZamanAsimiSaniye => ollama.ZamanAsimiSaniye;

        public async Task<OneriTaslagi> OnerAsync(OneriGirdisi girdi, IProgress<OneriIlerlemesi>? ilerleme = null,
                                                  CancellationToken iptal = default)
        {
            // 1) Kural tabanlı ön hesap: aday listesi, dizi uzunluğu ve yedek değerler buradan gelir.
            //    (Veri seti analiz edilmemişse burada Türkçe IsKuraliException çıkar.)
            var referans = await kuralTabanli.OnerAsync(girdi, null, iptal);
            var adaylar = Adaylar(girdi, referans);

            // 2) Ollama hazır mı? Kapalıysa 120 sn beklemeden hemen haber ver.
            ilerleme?.Report(new OneriIlerlemesi("Ollama'ya bağlanılıyor…"));
            var durum = await ollama.DurumuAlAsync(iptal);
            if (!durum.Erisilebilir)
                throw new OllamaException(ollama.ErisilemediMesaji, OllamaHataTuru.Erisilemedi);
            if (!durum.ModelVar)
                throw new OllamaException(ollama.ModelYokMesaji, OllamaHataTuru.ModelYok);

            var asama = durum.Bellekte
                ? "Yapay zekâ düşünüyor…"
                : "Model belleğe yükleniyor, ardından yapay zekâ düşünecek…";
            ilerleme?.Report(new OneriIlerlemesi(asama));

            // 3) Soru: sistem mesajı (rol + kurallar) ve kullanıcı mesajı (veri seti + adaylar + referans).
            var tokenIlerlemesi = ilerleme is null ? null
                : new SenkronIlerleme<int>(t => ilerleme.Report(new OneriIlerlemesi("Yapay zekâ düşünüyor…", t)));
            var yanit = await ollama.SohbetAsync(SistemMesaji, KullaniciMesaji(girdi, adaylar, referans),
                                                 JsonSemasi(adaylar), tokenIlerlemesi, iptal);

            // 4) Yanıtı oku ve denetle.
            ilerleme?.Report(new OneriIlerlemesi("Yanıt denetleniyor…", yanit.TokenSayisi));
            return YanitiDenetle(yanit, girdi, adaylar, referans);
        }

        // ------------------------------------------------------------------ İstem (prompt)

        // HIZ NOTU: Model bu bilgisayarda CPU'da çalışır (~3-8 token/sn). Bu yüzden istem ve yanıt KISA tutulur:
        //  - en fazla 5 aday gönderilir, yalnızca karar için gereken bilgiler yazılır,
        //  - modele yalnızca asıl kararlar sorulur (model, rank, öğrenme oranı, epoch, QLoRA) + 3 cümlelik gerekçe;
        //    alpha (= 2×rank), dropout, batch ve dizi uzunluğu veri/bellek hesabından gelir.
        //  - Sistem mesajı SABİTTİR: ısıtma sırasında bir kez gönderilir; Ollama ortak başlangıcı önbellekte tuttuğu için
        //    gerçek istekte yeniden işlenmez (OllamaIsitici).

        /// <summary>Yapay zekânın rolü ve kuralları. Isıtmada da aynısı gönderilir (önbelleğe alınsın diye sabit).</summary>
        public const string SistemMesaji =
            "Sen Qwen modellerinin LoRA ile ince ayarı konusunda uzman bir danışmansın. " +
            "Verilen veri seti için ADAYLAR arasından bir model seç ve LoRA ayarlarını belirle. " +
            "Az veride küçük model ve düşük rank ezberlemeyi azaltır. Model GPU belleğine LoRA ile sığmıyorsa qlora true olmalı. " +
            "Kural tabanlı ön öneri yalnızca referanstır. 'gerekce' alanını Türkçe ve en fazla 3 kısa cümle yaz.";

        /// <summary>Uygun modellerden, kural tabanlı önerinin boyutuna en yakın en fazla 5 aday (istem kısa kalsın).</summary>
        static List<QwenModel> Adaylar(OneriGirdisi girdi, OneriTaslagi referans) =>
            RuleBasedRecommender.UygunModeller(girdi, referans.Ayarlar.MaksimumDiziUzunlugu)
                .OrderBy(m => (m.Uzmanlik == referans.Model.Uzmanlik ? 0 : 3)
                              + Math.Abs(Math.Log2(m.ParametreMilyar / referans.Model.ParametreMilyar)))
                .Take(5)
                .ToList();

        static string KullaniciMesaji(OneriGirdisi g, List<QwenModel> adaylar, OneriTaslagi referans)
        {
            var v = g.VeriSeti;
            var a = referans.Ayarlar;
            var s = new StringBuilder();
            s.AppendLine(Inv, $"VERİ SETİ: {v.OrnekSayisi} örnek, görev {v.GorevTuru.GorunenAd()}, dil {v.Dil ?? "belirsiz"}, " +
                              $"ortalama {v.OrtalamaTokenSayisi} / en uzun {v.MaksimumTokenSayisi} token.");
            s.AppendLine(Inv, $"GPU: {g.Gpu.VramGb} GB.");
            s.AppendLine("ADAYLAR (ad, LoRA belleği, QLoRA belleği):");
            foreach (var m in adaylar)
                s.AppendLine(Inv, $"- {m.Ad}: {m.TahminiLoraVramGb:0.#} GB, {m.TahminiQLoraVramGb:0.#} GB");
            s.Append(Inv, $"ÖN ÖNERİ: {referans.Model.Ad}, r={a.Rank}, lr={a.OgrenmeOrani}, epoch={a.EpochSayisi}, " +
                          $"qlora={(a.QLoraKullan ? "true" : "false")}");
            return s.ToString();
        }

        /// <summary>
        /// Ollama "structured outputs": yanıt bu JSON şemasına uymak ZORUNDADIR. "model"in "enum" olması, yapay zekânın
        /// aday listesinde olmayan bir ad uydurmasını engeller. Gerekçe en sonda: önce kararlar, sonra açıklaması.
        /// </summary>
        static object JsonSemasi(List<QwenModel> adaylar) => new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["model"] = new { type = "string", @enum = adaylar.Select(m => m.Ad).ToArray() },
                ["r"] = new { type = "integer" },
                ["lr"] = new { type = "number" },
                ["epoch"] = new { type = "integer" },
                ["qlora"] = new { type = "boolean" },
                ["gerekce"] = new { type = "string" },
            },
            required = new[] { "model", "r", "lr", "epoch", "qlora", "gerekce" },
        };

        // ------------------------------------------------------------------ Yanıt denetimi

        OneriTaslagi YanitiDenetle(OllamaYaniti yanit, OneriGirdisi girdi, List<QwenModel> adaylar, OneriTaslagi referans)
        {
            JsonElement kok;
            try
            {
                using var belge = JsonDocument.Parse(yanit.Metin);
                kok = belge.RootElement.Clone();
            }
            catch (JsonException ex)
            {
                throw new OllamaException("Yapay zekânın yanıtı JSON olarak okunamadı.", OllamaHataTuru.GecersizYanit, ex);
            }
            if (kok.ValueKind != JsonValueKind.Object)
                throw new OllamaException("Yapay zekâ beklenen biçimde yanıt vermedi.", OllamaHataTuru.GecersizYanit);

            var r = referans.Ayarlar;
            var duzeltmeler = new List<string>();

            // Model: adaylardan biri olmalı (şema bunu zorlar; yine de denetlenir).
            var ad = Metin(kok, "model");
            var model = adaylar.FirstOrDefault(m => string.Equals(m.Ad, ad, StringComparison.OrdinalIgnoreCase));
            if (model is null)
            {
                model = referans.Model;
                duzeltmeler.Add($"model \"{ad}\" aday listesinde yok → {model.Ad}");
            }

            // Yapay zekânın kararları: makul aralık dışındaysa kural tabanlı değer.
            var rank = Tam(kok, "r", 2, 128, r.Rank, "rank", duzeltmeler);
            var lr = Ondalik(kok, "lr", 1e-5, 1e-3, r.OgrenmeOrani, "öğrenme oranı", duzeltmeler);
            var epoch = Tam(kok, "epoch", 1, 10, r.EpochSayisi, "epoch", duzeltmeler);
            // Hesaplananlar: alpha yaygın kuralla, dropout ve batch veri/bellek hesabından.
            var alpha = Math.Min(512, rank * 2);
            var dropout = r.Dropout;
            var batch = r.BatchBoyutu;
            var birikim = r.GradyanBirikimi;

            var qlora = kok.TryGetProperty("qlora", out var q) && q.ValueKind is JsonValueKind.True;
            if (!qlora && model.TahminiLoraVramGb > girdi.Gpu.VramGb)
            {
                qlora = true;
                duzeltmeler.Add($"{model.Ad} 16-bit LoRA ile {girdi.Gpu.VramGb} GB'a sığmadığı için QLoRA açıldı");
            }

            // Dizi uzunluğu ve hedef katmanlar veri setinden hesaplanır (modele sorulmaz).
            var ayarlar = new LoraAyarlari(rank, alpha, dropout, lr, batch, birikim, epoch,
                                           r.MaksimumDiziUzunlugu, qlora, r.HedefModuller);

            var yzGerekcesi = Metin(kok, "gerekce").Trim();
            if (yzGerekcesi.Length == 0)
                yzGerekcesi = "(Yapay zekâ gerekçe yazmadı.)";
            if (yzGerekcesi.Length > 1800)
                yzGerekcesi = yzGerekcesi[..1800] + "…";

            var g = new StringBuilder();
            g.AppendLine($"Yapay zekânın değerlendirmesi ({ollama.Model}, {yanit.Sure.TotalSeconds:0.#} sn):");
            g.AppendLine(yzGerekcesi);
            g.AppendLine();
            g.AppendLine("Uygulamanın denetimi:");
            g.AppendLine($"• Seçilen model aday listesinden: aktif, bağlamı yeterli ve {girdi.Gpu.VramGb} GB belleğe sığıyor " +
                         $"({(qlora ? $"QLoRA ~{model.TahminiQLoraVramGb:0.#} GB" : $"LoRA ~{model.TahminiLoraVramGb:0.#} GB")}).");
            g.AppendLine(ReferenceEquals(model, referans.Model)   // ikisi de girdideki aynı listeden gelir
                ? "• Kural tabanlı yöntem de aynı modeli önerirdi."
                : $"• Kural tabanlı yöntem {referans.Model.Ad} modelini önerirdi; yapay zekâ farklı bir seçim yaptı.");
            g.AppendLine($"• Yapay zekâ model, rank, öğrenme oranı, epoch ve QLoRA'yı seçti. Alpha = 2×rank; dropout, batch × birikim " +
                         $"({batch}×{birikim}), maksimum dizi uzunluğu ({r.MaksimumDiziUzunlugu:N0} token) ve hedef katmanlar " +
                         "veri setinin analizinden ve bellekten hesaplandı.");
            foreach (var d in duzeltmeler)
                g.AppendLine($"• Düzeltme: {d}.");

            var not = duzeltmeler.Count == 0 ? null
                : $"Yapay zekânın {duzeltmeler.Count} değeri geçerli aralık dışındaydı; bunlar için kural tabanlı değerler kullanıldı.";

            return new OneriTaslagi(model, ayarlar, g.ToString().TrimEnd(), not, ollama.Model, yanit.Sure);
        }

        static string Metin(JsonElement kok, string alan) =>
            kok.TryGetProperty(alan, out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : "";

        static int Tam(JsonElement kok, string alan, int enAz, int enFazla, int yedek, string ad, List<string> duzeltmeler)
        {
            if (kok.TryGetProperty(alan, out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetDouble(out var x)
                && x >= enAz && x <= enFazla)
                return (int)Math.Round(x);
            duzeltmeler.Add($"{ad} {Ham(kok, alan)} → {yedek}");
            return yedek;
        }

        static double Ondalik(JsonElement kok, string alan, double enAz, double enFazla, double yedek, string ad, List<string> duzeltmeler)
        {
            if (kok.TryGetProperty(alan, out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetDouble(out var x)
                && x >= enAz && x <= enFazla)
                return x;
            duzeltmeler.Add($"{ad} {Ham(kok, alan)} → {yedek.ToString("0.######", CultureInfo.CurrentCulture)}");
            return yedek;
        }

        static string Ham(JsonElement kok, string alan) =>
            kok.TryGetProperty(alan, out var d) ? d.GetRawText() : "(yok)";

        /// <summary>
        /// IProgress'in senkron hâli: Report çağrıldığı anda hemen iletir. (Progress&lt;T&gt; kendi bağlamına gönderir;
        /// burada yalnızca dış ilerleme nesnesine aktarıldığı için ek bir aracıya gerek yoktur.)
        /// </summary>
        sealed class SenkronIlerleme<T>(Action<T> eylem) : IProgress<T>
        {
            public void Report(T deger) => eylem(deger);
        }
    }
}
