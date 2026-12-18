using System.Collections.Concurrent;
using System.Diagnostics;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services;

namespace ModelEgitimAsistani.Egitim
{
    /// <summary>Eğitimde olan önemli olaylar (başladı, durdu, bitti, hata).</summary>
    public enum EgitimOlayi { Basladi, Durduruldu, Bitti, Hata }

    /// <summary>Bir simülasyon noktası kaydedildi (grafik ve ilerleme çubuğu bunu dinler).</summary>
    public sealed class EgitimIlerlemesiEventArgs(int isId, SimulasyonAdimi adim) : EventArgs
    {
        public int IsId { get; } = isId;
        public SimulasyonAdimi Adim { get; } = adim;
    }

    /// <summary>Eğitimin durumu değişti. <see cref="Mesaj"/> yalnızca hata olayında doludur.</summary>
    public sealed class EgitimDurumuEventArgs(int isId, EgitimOlayi olay, string? mesaj = null) : EventArgs
    {
        public int IsId { get; } = isId;
        public EgitimOlayi Olay { get; } = olay;
        public string? Mesaj { get; } = mesaj;
    }

    /// <summary>
    /// Simülasyon eğitimlerini ARKA PLANDA çalıştırır (tek örnek / singleton). Kullanıcı eğitim ekranını kapatsa ya da
    /// başka menüye geçse de eğitim sürer; birden çok iş aynı anda çalışabilir.
    ///
    /// GÖZLEMCİ (Observer) deseni: yönetici ekranları tanımaz; yalnızca olay (<see cref="Ilerledi"/>, <see cref="DurumDegisti"/>)
    /// yayınlar. Eğitim ekranı ve Eğitim İşleri listesi bu olaylara abone olur. Olaylar ARKA PLAN iş parçacığından gelir;
    /// aboneler arayüzü <c>BeginInvoke</c> ile günceller.
    ///
    /// Durum geçişleri her zaman <see cref="EgitimServisi"/> → <see cref="TrainingJob"/> durum makinesinden geçer
    /// (yetki ve kurallar tek yerde); yönetici yalnızca zamanlamayı ve iptali yönetir.
    /// </summary>
    public sealed class EgitimYoneticisi(EgitimServisi servis, IRepository<TrainingJob> isler)
    {
        /// <summary>Çalışan işler: iş Id → iptal kaynağı ("Durdur" bunu tetikler).</summary>
        readonly ConcurrentDictionary<int, CancellationTokenSource> _calisanlar = new();

        /// <summary>Bu oturumda durdurulan işler: eğitim ekranı "durduruldu, ilerleme sıfırlandı" açıklamasını gösterir.</summary>
        readonly ConcurrentDictionary<int, byte> _durdurulanlar = new();

        public event EventHandler<EgitimIlerlemesiEventArgs>? Ilerledi;
        public event EventHandler<EgitimDurumuEventArgs>? DurumDegisti;

        public bool CalisiyorMu(int isId) => _calisanlar.ContainsKey(isId);
        public bool HerhangiBiriCalisiyor => !_calisanlar.IsEmpty;
        public int CalisanSayisi => _calisanlar.Count;

        /// <summary>İş bu oturumda durduruldu mu (ve o zamandan beri yeniden başlatılmadı mı)?</summary>
        public bool DurdurulduMu(int isId) => _durdurulanlar.ContainsKey(isId);

        /// <summary>
        /// Simülasyonu başlatır ve HEMEN döner (eğitim arka planda sürer). İş "Bekliyor" değilse, simülasyon işi değilse
        /// ya da kullanıcının değilse Türkçe hata fırlatır.
        /// </summary>
        public async Task BaslatAsync(int isId)
        {
            var is_ = await isler.GetirAsync(isId)
                ?? throw new VeriErisimException("Eğitim işi bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");
            if (is_.Mod != EgitimModu.Simulasyon)
                throw new IsKuraliException(
                    $"\"{is_.Ad}\" Colab'a aktarım için oluşturuldu; uygulamada simüle edilmez. " +
                    "Simülasyon için işin yöntemini \"Simülasyon\" yapın (Düzenle).");
            if (CalisiyorMu(isId))
                throw new IsKuraliException($"\"{is_.Ad}\" zaten çalışıyor.");

            var plan = EgitimPlani.Olustur(is_);
            await servis.BaslatAsync(isId);   // durum makinesi: Bekliyor → Çalışıyor (+ yetki)

            var iptal = new CancellationTokenSource();
            if (!_calisanlar.TryAdd(isId, iptal))
            {
                iptal.Dispose();
                return;   // aynı anda iki kez tıklanmış; ilk başlatma sürüyor
            }
            _durdurulanlar.TryRemove(isId, out _);
            Bildir(isId, EgitimOlayi.Basladi);
            _ = Task.Run(() => CalistirAsync(isId, plan, iptal.Token));
        }

        /// <summary>
        /// Çalışan simülasyonu durdurur (iş "Bekliyor"a döner). İş bu oturumda çalışmıyorsa ama veritabanında "Çalışıyor"
        /// görünüyorsa (ör. uygulama eğitim sırasında kapanmış) doğrudan durdurulur.
        /// </summary>
        public async Task DurdurAsync(int isId)
        {
            if (_calisanlar.TryGetValue(isId, out var iptal))
            {
                iptal.Cancel();   // arka plan döngüsü durdurup olayı yayınlar
                return;
            }
            await servis.DurdurAsync(isId);
            Bildir(isId, EgitimOlayi.Durduruldu);
        }

        /// <summary>Uygulama kapanırken: çalışan tüm eğitimleri durdurur ve kısa bir süre bitmelerini bekler.</summary>
        public async Task HepsiniDurdurAsync(TimeSpan? enFazla = null)
        {
            foreach (var iptal in _calisanlar.Values)
                iptal.Cancel();
            var sure = Stopwatch.StartNew();
            while (!_calisanlar.IsEmpty && sure.Elapsed < (enFazla ?? TimeSpan.FromSeconds(3)))
                await Task.Delay(50);
        }

        async Task CalistirAsync(int isId, EgitimPlani plan, CancellationToken iptal)
        {
            try
            {
                var bekleme = EgitimSimulatoru.NoktaBeklemesi(plan);
                foreach (var adim in EgitimSimulatoru.Adimlar(plan))
                {
                    await Task.Delay(bekleme, iptal);
                    await servis.IlerlemeKaydetAsync(isId, adim.Epoch, adim.Yuzde, adim.Kayip);
                    Ilerledi?.Invoke(this, new EgitimIlerlemesiEventArgs(isId, adim));
                }
                await servis.TamamlaAsync(isId);   // Çalışıyor → Bitti
                Bildir(isId, EgitimOlayi.Bitti);
            }
            catch (OperationCanceledException)
            {
                await GuvenliDurdurAsync(isId);
                Bildir(isId, EgitimOlayi.Durduruldu);
            }
            catch (Exception ex)
            {
                // Arka plan görevindeki hata kaybolmasın: iş durdurulur ve kullanıcıya olayla bildirilir.
                Debug.WriteLine(ex);
                await GuvenliDurdurAsync(isId);
                var mesaj = ex is VeriErisimException or IsKuraliException or DurumGecisiException or DogrulamaException
                    ? ex.Message
                    : $"Beklenmeyen bir hata oluştu: {ex.Message}";
                Bildir(isId, EgitimOlayi.Hata, $"Eğitim durduruldu. {mesaj}");
            }
            finally
            {
                if (_calisanlar.TryRemove(isId, out var kaynak))
                    kaynak.Dispose();
            }
        }

        /// <summary>Durdurmayı dener; iş silinmiş ya da zaten durmuşsa sessizce geçer (asıl hata zaten bildiriliyor).</summary>
        async Task GuvenliDurdurAsync(int isId)
        {
            try { await servis.DurdurAsync(isId); }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }

        void Bildir(int isId, EgitimOlayi olay, string? mesaj = null)
        {
            if (olay is EgitimOlayi.Durduruldu or EgitimOlayi.Hata)
                _durdurulanlar[isId] = 0;

            DurumDegisti?.Invoke(this, new EgitimDurumuEventArgs(isId, olay, mesaj));
        }
    }
}
