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

        /// <summary>
        /// Ekranda gösterilen tam sayı yüzde. Liste ve eğitim ekranı AYNI yuvarlamayı kullanır (ikisi farklı değer göstermesin).
        /// </summary>
        [NotMapped] public int IlerlemeYuzdesiTam => YuzdeYuvarla(IlerlemeYuzdesi);

        public static int YuzdeYuvarla(double yuzde) => (int)Math.Round(yuzde, MidpointRounding.AwayFromZero);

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

        /// <summary>
        /// Loss geçmişi (grafik için): "epoch;loss" çiftleri, ör. "0.08;2.71|0.17;2.55|...". Tek metin sütununda saklanır
        /// (ayrı tablo gerekmez; geçmiş yalnızca bu işe aittir ve hep birlikte okunur). Dışarıdan atanamaz.
        /// </summary>
        public string? KayipGecmisi { get; private set; }

        /// <summary>Loss geçmişi nokta listesi olarak (salt okunur). Grafik bunu çizer.</summary>
        [NotMapped]
        public IReadOnlyList<KayipNoktasi> KayipNoktalari => KayipNoktasi.Coz(KayipGecmisi);

        public void Baslat()
        {
            DurumOlmali(EgitimDurumu.Bekliyor, "başlatılabilir");
            Durum = EgitimDurumu.Calisiyor;
            BaslangicTarihi = DateTime.Now;
            BitisTarihi = null;
            IlerlemeYuzdesi = 0;
            MevcutEpoch = 0;
            SonKayip = null;
            KayipGecmisi = null;
        }

        /// <param name="epoch">Kesirli epoch ilerlemesi (ör. 1.5 = ikinci epoch'un yarısı).</param>
        /// <param name="yuzde">Toplam ilerleme (0–100); geri gidemez.</param>
        /// <param name="kayip">O anki eğitim kaybı (loss).</param>
        public void IlerlemeKaydet(double epoch, double yuzde, double kayip)
        {
            DurumOlmali(EgitimDurumu.Calisiyor, "ilerleme kaydedebilir");
            if (yuzde < IlerlemeYuzdesi)
                throw new DurumGecisiException("İlerleme yüzdesi geri gidemez.");
            if (double.IsNaN(kayip) || kayip < 0)
                throw new DogrulamaException("Loss negatif olamaz.");
            MevcutEpoch = Math.Max(0, (int)Math.Ceiling(epoch));
            IlerlemeYuzdesi = Math.Min(100, yuzde);
            SonKayip = kayip;
            KayipGecmisi = KayipNoktasi.Ekle(KayipGecmisi, new KayipNoktasi(epoch, kayip));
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
            KayipGecmisi = null;
        }

        /// <summary>
        /// Colab'a son dışa aktarım zamanı (yapılandırma + notebook üretildi). Dışa aktarım işin durumunu DEĞİŞTİRMEZ:
        /// eğitim Colab'da, uygulamanın dışında yapılır.
        /// </summary>
        public DateTime? DisaAktarmaTarihi { get; private set; }

        public void DisaAktarildi() => DisaAktarmaTarihi = DateTime.Now;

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
