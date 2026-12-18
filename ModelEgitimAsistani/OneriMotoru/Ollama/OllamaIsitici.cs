using System.Diagnostics;

namespace ModelEgitimAsistani.OneriMotoru.Ollama
{
    /// <summary>Yapay zekâ modelinin hazırlık durumu (ana penceredeki ve öneri formundaki gösterge için).</summary>
    public enum IsinmaDurumu
    {
        Baslamadi,
        Kontrol,
        Yukleniyor,
        Hazir,
        Erisilemedi,
        ModelYok,
        Hata,
    }

    /// <summary>
    /// Modeli ARKA PLANDA belleğe yükler ("ısıtma"). Giriş yapılır yapılmaz başlatılır; kullanıcı menülerde gezinirken
    /// model yüklenir, böylece ilk öneride ~40 sn'lik yükleme beklenmez. keep_alive sayesinde model bellekte kalır.
    ///
    /// DI'da tek örnektir (singleton): ana pencere ve öneri formu aynı durumu görür.
    /// Durum değişince <see cref="DurumDegisti"/> olayı (event) tetiklenir. Olay arka plan iş parçacığından gelebilir;
    /// dinleyen pencere arayüzü güncellerken BeginInvoke kullanmalıdır.
    /// </summary>
    public sealed class OllamaIsitici(OllamaIstemcisi ollama)
    {
        readonly object _kilit = new();
        Task? _gorev;

        public IsinmaDurumu Durum { get; private set; } = IsinmaDurumu.Baslamadi;

        /// <summary>Durumun kullanıcıya gösterilecek Türkçe açıklaması.</summary>
        public string Aciklama { get; private set; } = "Yapay zekâ henüz kontrol edilmedi.";

        public string Model => ollama.Model;

        public event EventHandler? DurumDegisti;

        /// <summary>
        /// Isıtmayı başlatır; zaten sürüyorsa aynı görevi döndürür (iki kez yüklenmez). Bittiyse durumu yeniden kontrol eder:
        /// keep_alive süresi dolup model bellekten çıktıysa yeniden yükler. Bu metot hata FIRLATMAZ; sonuç <see cref="Durum"/>'dadır.
        /// </summary>
        // Bu oturumda sistem mesajı bir kez işletildi mi? (Model başka bir program tarafından yüklenmiş olabilir;
        // o durumda bellektedir ama bizim istemimiz önbellekte değildir.)
        bool _istemIsitildi;

        public Task IsitAsync()
        {
            lock (_kilit)
            {
                if (_gorev is { IsCompleted: false })
                    return _gorev;
                return _gorev = Task.Run(CalistirAsync);
            }
        }

        async Task CalistirAsync()
        {
            try
            {
                Ayarla(IsinmaDurumu.Kontrol, "Ollama kontrol ediliyor…");
                var durum = await ollama.DurumuAlAsync();
                if (!durum.Erisilebilir)
                {
                    Ayarla(IsinmaDurumu.Erisilemedi, ollama.ErisilemediMesaji);
                    return;
                }
                if (!durum.ModelVar)
                {
                    Ayarla(IsinmaDurumu.ModelYok, ollama.ModelYokMesaji);
                    return;
                }
                if (durum.Bellekte && _istemIsitildi)
                {
                    Ayarla(IsinmaDurumu.Hazir, $"{Model} bellekte, hazır.");
                    return;
                }

                Ayarla(IsinmaDurumu.Yukleniyor, durum.Bellekte
                    ? $"{Model} bellekte; öneri istemi hazırlanıyor…"
                    : $"{Model} belleğe yükleniyor (ilk açılışta ~40 sn)…");
                // Model yüklenirken öneri isteminin sabit kısmı (sistem mesajı) da işlenip önbelleğe alınır.
                var sure = await ollama.IsitAsync(LlmRecommender.SabitBaslangic);
                _istemIsitildi = true;
                Ayarla(IsinmaDurumu.Hazir, $"{Model} hazır (hazırlık {sure.TotalSeconds:0} sn).");
            }
            catch (OllamaException ex)
            {
                Ayarla(ex.Tur switch
                {
                    OllamaHataTuru.Erisilemedi => IsinmaDurumu.Erisilemedi,
                    OllamaHataTuru.ModelYok => IsinmaDurumu.ModelYok,
                    _ => IsinmaDurumu.Hata,
                }, ex.Message);
            }
            catch (Exception ex)
            {
                // Arka plan görevinde yakalanmayan hata kaybolur; kullanıcıya en azından durum olarak gösterilsin.
                Debug.WriteLine(ex);
                Ayarla(IsinmaDurumu.Hata, $"Yapay zekâ hazırlanamadı: {ex.Message}");
            }
        }

        void Ayarla(IsinmaDurumu durum, string aciklama)
        {
            Durum = durum;
            Aciklama = aciklama;
            DurumDegisti?.Invoke(this, EventArgs.Empty);
        }
    }
}
