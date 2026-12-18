using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Bir öneriye dayanan eğitim işi (EgitimIsleri tablosu).
    ///
    /// DURUM MAKİNESİ: İzin verilen geçişler
    ///     Bekliyor ──Baslat()──▶ Çalışıyor ──Tamamla()──▶ Bitti
    ///         ▲                      │
    ///         └──────Durdur()────────┘   (yarıda kesilen eğitim baştan başlar)
    /// Bitti son durumdur: oradan hiçbir yere geçilemez.
    /// Durum, ilerleme ve tarihler "private set"tir; yalnızca bu metotlarla değişir (KAPSÜLLEME).
    /// Kural dışı bir geçiş <see cref="DurumGecisiException"/> fırlatır.
    /// </summary>
    public class TrainingJob : Varlik
    {
        private TrainingJob() { }

        public TrainingJob(int oneriId, string ad, EgitimModu mod)
        {
            OneriId = Dogrula.Secilmis(oneriId, "öneri");
            AdDegistir(ad);
            Mod = mod;
            Durum = EgitimDurumu.Bekliyor;
        }

        public string Ad { get; private set; } = string.Empty;

        public int OneriId { get; private set; }
        public Oneri? Oneri { get; private set; }

        public EgitimModu Mod { get; private set; }
        public EgitimDurumu Durum { get; private set; }

        /// <summary>0–100 arası ilerleme yüzdesi.</summary>
        public double IlerlemeYuzdesi { get; private set; }
        public int MevcutEpoch { get; private set; }

        /// <summary>Son kaydedilen eğitim kaybı (loss).</summary>
        public double? SonKayip { get; private set; }

        public DateTime? BaslangicTarihi { get; private set; }
        public DateTime? BitisTarihi { get; private set; }

        [NotMapped]
        public TimeSpan? Sure => BaslangicTarihi is null ? null : (BitisTarihi ?? DateTime.Now) - BaslangicTarihi.Value;

        /// <summary>Listede gösterilen ve aramada kullanılan Türkçe adlar ("Çalışıyor", "Simülasyon").</summary>
        [NotMapped] public string DurumAdi => Durum.GorunenAd();
        [NotMapped] public string ModAdi => Mod.GorunenAd();

        public void AdDegistir(string ad) =>
            Ad = Dogrula.ZorunluMetin(ad, "İş adı", enAz: 3, enFazla: 100);

        /// <summary>Eğitim yöntemi yalnızca iş başlamadan önce değiştirilebilir.</summary>
        public void ModDegistir(EgitimModu mod)
        {
            if (mod == Mod) return;
            DurumOlmali(EgitimDurumu.Bekliyor, "için yöntem değiştirilebilir");
            Mod = mod;
        }

        public void Baslat()
        {
            DurumOlmali(EgitimDurumu.Bekliyor, "başlatılabilir");
            Durum = EgitimDurumu.Calisiyor;
            BaslangicTarihi = DateTime.Now;
            IlerlemeYuzdesi = 0;
            MevcutEpoch = 0;
        }

        public void IlerlemeKaydet(int epoch, double yuzde, double kayip)
        {
            DurumOlmali(EgitimDurumu.Calisiyor, "ilerleme kaydedebilir");
            if (yuzde < IlerlemeYuzdesi)
                throw new DurumGecisiException("İlerleme yüzdesi geri gidemez.");
            MevcutEpoch = Math.Max(0, epoch);
            IlerlemeYuzdesi = Math.Min(100, yuzde);
            SonKayip = kayip;
        }

        /// <summary>
        /// Çalışan eğitimi durdurur: iş "Bekliyor"a döner ve ilerleme sıfırlanır (LoRA eğitimi kaldığı yerden sürmez;
        /// yeniden başlatılınca baştan başlar). Uygulama eğitim sürerken kapanırsa açılışta da bu çağrılır.
        /// </summary>
        public void Durdur()
        {
            DurumOlmali(EgitimDurumu.Calisiyor, "durdurulabilir");
            Durum = EgitimDurumu.Bekliyor;
            IlerlemeYuzdesi = 0;
            MevcutEpoch = 0;
            SonKayip = null;
            BaslangicTarihi = null;
        }

        public void Tamamla()
        {
            DurumOlmali(EgitimDurumu.Calisiyor, "tamamlanabilir");
            Durum = EgitimDurumu.Bitti;
            IlerlemeYuzdesi = 100;
            BitisTarihi = DateTime.Now;
        }

        void DurumOlmali(EgitimDurumu beklenen, string islem)
        {
            if (Durum != beklenen)
                throw new DurumGecisiException(
                    $"Yalnızca \"{beklenen.GorunenAd()}\" durumundaki bir iş {islem}. Bu işin durumu: \"{Durum.GorunenAd()}\".");
        }

        public override string ToString() => Ad;
    }
}
