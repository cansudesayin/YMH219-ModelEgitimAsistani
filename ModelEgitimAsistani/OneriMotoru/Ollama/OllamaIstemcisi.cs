using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ModelEgitimAsistani.OneriMotoru.Ollama
{
    /// <summary>Sohbetteki bir mesaj. Rol: "system" (kurallar), "user" (soru) veya "assistant" (modelin yanıtı / örnek yanıt).</summary>
    /// <remarks>JSON'a "role" ve "content" adlarıyla yazılır (PostAsJsonAsync küçük harfle başlatır).</remarks>
    public sealed record OllamaMesaji(string Role, string Content);

    /// <summary>Ollama'nın o anki durumu: sunucu çalışıyor mu, model indirilmiş mi, model şu an bellekte mi?</summary>
    public sealed record OllamaDurumu(bool Erisilebilir, bool ModelVar, bool Bellekte);

    /// <summary>Bir sohbet isteğinin sonucu: modelin yazdığı metin, geçen süre ve üretilen token sayısı.</summary>
    public sealed record OllamaYaniti(string Metin, TimeSpan Sure, int TokenSayisi);

    /// <summary>
    /// Ollama'nın HTTP arayüzü (REST API) ile konuşan istemci. Yalnızca üç uç nokta kullanılır:
    ///  - GET  /api/tags  : indirilmiş modeller (sunucu çalışıyor mu, model var mı?)
    ///  - GET  /api/ps    : şu an bellekte olan modeller
    ///  - POST /api/generate (boş istem) : modeli belleğe yükler ("ısıtma")
    ///  - POST /api/chat  : sohbet; yanıt parça parça (stream) okunur ki üretilen token sayısı canlı gösterilebilsin.
    ///
    /// Her istekte keep_alive gönderilir: model son kullanımdan sonra bu süre kadar bellekte kalır.
    /// Bütün ağ hataları Türkçe mesajlı <see cref="OllamaException"/>'a çevrilir (try/catch).
    /// </summary>
    public sealed class OllamaIstemcisi : IDisposable
    {
        readonly OllamaAyarlari _ayarlar;
        readonly HttpClient _http;

        public OllamaIstemcisi(IOptions<OllamaAyarlari> secenekler)
        {
            _ayarlar = secenekler.Value;
            _http = new HttpClient
            {
                BaseAddress = new Uri(_ayarlar.Adres.TrimEnd('/') + "/"),
                Timeout = Timeout.InfiniteTimeSpan,   // süre her istekte ayrı ayrı (CancellationToken ile) sınırlanır
            };
        }

        public string Model => _ayarlar.Model;
        public string Adres => _ayarlar.Adres;
        public int ZamanAsimiSaniye => _ayarlar.ZamanAsimiSaniye;

        /// <summary>Ollama'ya ulaşılamadığında kullanıcıya gösterilen ortak açıklama.</summary>
        public string ErisilemediMesaji =>
            $"Ollama'ya ulaşılamadı ({Adres}). WSL'de \"ollama serve\" çalışıyor mu?";

        public string ModelYokMesaji =>
            $"Ollama çalışıyor ama \"{Model}\" modeli indirilmemiş (WSL'de: ollama pull {Model}).";

        /// <summary>Kısa süreli durum kontrolü. Hata fırlatmaz; ulaşılamazsa Erisilebilir = false döner.</summary>
        public async Task<OllamaDurumu> DurumuAlAsync(CancellationToken iptal = default)
        {
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(TimeSpan.FromSeconds(_ayarlar.BaglantiZamanAsimiSaniye));
            try
            {
                var indirilenler = await _http.GetFromJsonAsync<ModelListesi>("api/tags", sure.Token);
                if (!AyniModelVar(indirilenler))
                    return new OllamaDurumu(true, false, false);
                var bellektekiler = await _http.GetFromJsonAsync<ModelListesi>("api/ps", sure.Token);
                return new OllamaDurumu(true, true, AyniModelVar(bellektekiler));
            }
            catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
            {
                return new OllamaDurumu(false, false, false);   // süre doldu: sunucu yanıt vermiyor
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException)
            {
                return new OllamaDurumu(false, false, false);
            }
        }

        /// <summary>
        /// Modeli belleğe yükler. İlk yükleme CPU'da ~40 sn sürebilir; uygulama açılışında arka planda çağrılır ki
        /// kullanıcının ilk önerisi bu süreyi beklemesin.
        /// <paramref name="sabitBaslangic"/> verilirse model yalnızca yüklenmez, bu sabit mesajlar (sistem mesajı + örnek
        /// soru/yanıt) da bir kez işlenir (1 token üretilir). Ollama, istemin ortak başlangıcını önbellekte tuttuğu için
        /// gerçek öneride bu kısım yeniden işlenmez; CPU'da bu, her öneride ~10-20 sn kazanç demektir.
        /// </summary>
        public async Task<TimeSpan> IsitAsync(IReadOnlyList<OllamaMesaji>? sabitBaslangic = null, CancellationToken iptal = default)
        {
            var kronometre = Stopwatch.StartNew();
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(TimeSpan.FromSeconds(Math.Max(_ayarlar.ZamanAsimiSaniye, 180)));
            try
            {
                using var yanit = sabitBaslangic is null
                    ? await _http.PostAsJsonAsync("api/generate", new { model = Model, keep_alive = _ayarlar.KeepAlive }, sure.Token)
                    : await _http.PostAsJsonAsync("api/chat", new
                    {
                        model = Model,
                        stream = false,
                        keep_alive = _ayarlar.KeepAlive,
                        options = new { num_predict = 1 },
                        messages = sabitBaslangic.Append(new OllamaMesaji("user", "Hazır mısın?")),
                    }, sure.Token);
                await HataVarsaFirlatAsync(yanit, sure.Token);
                return kronometre.Elapsed;
            }
            catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
            {
                throw new OllamaException("Model belleğe yüklenirken süre doldu.", OllamaHataTuru.ZamanAsimi);
            }
            catch (HttpRequestException ex)
            {
                throw new OllamaException(ErisilemediMesaji, OllamaHataTuru.Erisilemedi, ex);
            }
        }

        /// <summary>
        /// Sohbet isteği gönderir ve yanıtı parça parça okur. <paramref name="jsonSemasi"/> verilirse Ollama yanıtı bu
        /// JSON şemasına UYMAYA ZORLAR (structured outputs): model serbest metin değil, okunabilir JSON döndürür.
        /// Süre <see cref="OllamaAyarlari.ZamanAsimiSaniye"/>'yi aşarsa <see cref="OllamaHataTuru.ZamanAsimi"/> fırlatılır;
        /// kullanıcı iptal ederse <see cref="OperationCanceledException"/> olduğu gibi yukarı çıkar.
        /// <paramref name="sabitBaslangic"/>: her istekte AYNI olan mesajlar (sistem + örnek tur); ardından asıl soru gelir.
        /// </summary>
        public async Task<OllamaYaniti> SohbetAsync(IReadOnlyList<OllamaMesaji> sabitBaslangic, string kullanici, object? jsonSemasi,
                                                    IProgress<int>? tokenIlerlemesi, CancellationToken iptal = default)
        {
            var kronometre = Stopwatch.StartNew();
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(TimeSpan.FromSeconds(_ayarlar.ZamanAsimiSaniye));

            var govde = new
            {
                model = Model,
                stream = true,
                keep_alive = _ayarlar.KeepAlive,
                format = jsonSemasi,
                options = new { temperature = 0, num_predict = 350 },   // sıcaklık 0: aynı soruya aynı yanıt (demo tekrarlanabilir); num_predict: uzunluk sınırı
                messages = sabitBaslangic.Append(new OllamaMesaji("user", kullanici)),
            };

            try
            {
                using var istek = new HttpRequestMessage(HttpMethod.Post, "api/chat") { Content = JsonContent.Create(govde) };
                // ResponseHeadersRead: yanıtın tamamını beklemeden akışı okumaya başla (canlı token sayısı için).
                using var yanit = await _http.SendAsync(istek, HttpCompletionOption.ResponseHeadersRead, sure.Token);
                await HataVarsaFirlatAsync(yanit, sure.Token);

                await using var akis = await yanit.Content.ReadAsStreamAsync(sure.Token);
                using var okuyucu = new StreamReader(akis, Encoding.UTF8);
                var metin = new StringBuilder();
                var token = 0;

                // Her satır bir JSON parçasıdır: {"message":{"content":"..."},"done":false}
                while (await okuyucu.ReadLineAsync(sure.Token) is { } satir)
                {
                    if (string.IsNullOrWhiteSpace(satir)) continue;
                    using var parca = JsonDocument.Parse(satir);
                    var kok = parca.RootElement;
                    if (kok.TryGetProperty("error", out var hata))
                        throw new OllamaException($"Ollama hata bildirdi: {hata.GetString()}", OllamaHataTuru.GecersizYanit);
                    if (kok.TryGetProperty("message", out var mesaj) && mesaj.TryGetProperty("content", out var icerik))
                    {
                        metin.Append(icerik.GetString());
                        tokenIlerlemesi?.Report(++token);
                    }
                    if (kok.TryGetProperty("done", out var bitti) && bitti.GetBoolean())
                        break;
                }
                return new OllamaYaniti(metin.ToString(), kronometre.Elapsed, token);
            }
            catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
            {
                throw new OllamaException(
                    $"Yapay zekâ {_ayarlar.ZamanAsimiSaniye} sn içinde yanıt vermedi (zaman aşımı).", OllamaHataTuru.ZamanAsimi);
            }
            catch (HttpRequestException ex)
            {
                throw new OllamaException(ErisilemediMesaji, OllamaHataTuru.Erisilemedi, ex);
            }
            catch (IOException ex)
            {
                throw new OllamaException($"Ollama bağlantısı yanıt okunurken koptu: {ex.Message}", OllamaHataTuru.Erisilemedi, ex);
            }
            catch (JsonException ex)
            {
                throw new OllamaException("Ollama'nın yanıtı okunamadı (beklenmeyen biçim).", OllamaHataTuru.GecersizYanit, ex);
            }
        }

        async Task HataVarsaFirlatAsync(HttpResponseMessage yanit, CancellationToken iptal)
        {
            if (yanit.IsSuccessStatusCode) return;
            var ayrinti = await yanit.Content.ReadAsStringAsync(iptal);
            if (yanit.StatusCode == HttpStatusCode.NotFound)
                throw new OllamaException(ModelYokMesaji, OllamaHataTuru.ModelYok);
            throw new OllamaException($"Ollama hata döndürdü ({(int)yanit.StatusCode}): {ayrinti}", OllamaHataTuru.GecersizYanit);
        }

        /// <summary>Listede ayarlardaki model var mı? Etiketsiz ad ("qwen2.5") ":latest" ile eşleşir.</summary>
        bool AyniModelVar(ModelListesi? liste) =>
            liste?.Models?.Any(m => Eslesir(m.Name) || Eslesir(m.Model)) == true;

        bool Eslesir(string? ad) =>
            ad is not null && (string.Equals(ad, Model, StringComparison.OrdinalIgnoreCase)
                               || string.Equals(ad, Model + ":latest", StringComparison.OrdinalIgnoreCase));

        public void Dispose() => _http.Dispose();

        // /api/tags ve /api/ps yanıtlarının yalnızca gereken kısmı
        sealed record ModelListesi(List<ModelBilgisi>? Models);
        sealed record ModelBilgisi(string? Name, string? Model);
    }
}
