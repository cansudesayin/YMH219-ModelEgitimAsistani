using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Raporlar
{
    /// <summary>Rapor sütununun altındaki özet satırında ne hesaplanacağı.</summary>
    public enum RaporOzetTuru { Yok, Say, Topla, Ortalama }

    /// <summary>Sütun değerinin renkli etiket (rozet) olarak gösterilmesi; rengi ekran seçer (rapor renk bilmez).</summary>
    public enum RaporRozeti { Yok, EgitimDurumu, Strateji, Analiz }

    /// <summary>
    /// Bir rapor sütununun TANIMI. Rapor arayüzü bilmez; yalnızca "hangi alan, hangi başlık, hangi biçim" der.
    /// Ekran (tablo) ve dışa aktarma (PDF / Excel) bu tanımdan kurulur.
    /// </summary>
    /// <param name="Alan">Satır kaydındaki özelliğin adı (ör. nameof(EgitimIsiSatiri.Durum)).</param>
    /// <param name="Pay">Sütunun genişlik payı (null: uzun metin, en büyük pay).</param>
    /// <param name="Bicim">.NET biçim dizgisi (ör. "dd.MM.yyyy", "0.00", "P0").</param>
    public sealed record RaporKolonu(
        string Alan, string Baslik, int? Pay = null, string? Bicim = null, bool Sayisal = false,
        RaporOzetTuru Ozet = RaporOzetTuru.Yok, RaporRozeti Rozet = RaporRozeti.Yok);

    /// <summary>Raporun üstünde gösterilen kısa özet ("Toplam iş: 5").</summary>
    public sealed record RaporOzeti(string Baslik, string Deger);

    /// <summary>Raporların kullandığı ham veri: kullanıcının görebildiği kayıtlar (yetki servis katmanında uygulanmıştır).</summary>
    public sealed record RaporKaynagi(
        IReadOnlyList<Proje> Projeler,
        IReadOnlyList<VeriSeti> VeriSetleri,
        IReadOnlyList<Oneri> Oneriler,
        IReadOnlyList<TrainingJob> Isler);

    /// <summary>
    /// Raporun filtresi. Tarihler GÜN olarak alınır ve iki uç da dahildir (19.12 → 19.12 23:59'a kadar).
    /// Kurucuda doğrulanır: başlangıç bitişten sonra olamaz (değiştirilemez kayıt; geçersiz filtre oluşamaz).
    /// </summary>
    public sealed record RaporFiltresi
    {
        public DateTime? Baslangic { get; }
        public DateTime? Bitis { get; }
        public int? ProjeId { get; }
        public string? ProjeAdi { get; }

        public RaporFiltresi(DateTime? baslangic = null, DateTime? bitis = null, int? projeId = null, string? projeAdi = null)
        {
            if (baslangic is DateTime b && bitis is DateTime s && b.Date > s.Date)
                throw new DogrulamaException("Bitiş tarihi başlangıç tarihinden önce olamaz.", nameof(Bitis));
            Baslangic = baslangic?.Date;
            Bitis = bitis?.Date;
            ProjeId = projeId;
            ProjeAdi = projeAdi;
        }

        public static RaporFiltresi Tumu { get; } = new();

        /// <summary>Tarih aralığın içinde mi? (Uçlar dahil.)</summary>
        public bool TarihUygun(DateTime tarih) =>
            (Baslangic is null || tarih >= Baslangic.Value) && (Bitis is null || tarih < Bitis.Value.AddDays(1));

        public bool ProjeUygun(int projeId) => ProjeId is null || ProjeId == projeId;

        /// <summary>Raporun başlığına yazılan açıklama: "Proje: X · 01.12.2026 – 19.12.2026".</summary>
        public string Aciklama
        {
            get
            {
                var proje = ProjeId is null ? "Tüm projeler" : $"Proje: {ProjeAdi}";
                var tarih = (Baslangic, Bitis) switch
                {
                    (null, null) => "tüm tarihler",
                    (DateTime b, null) => $"{b:dd.MM.yyyy} ve sonrası",
                    (null, DateTime s) => $"{s:dd.MM.yyyy} ve öncesi",
                    (DateTime b, DateTime s) => $"{b:dd.MM.yyyy} – {s:dd.MM.yyyy}",
                };
                return $"{proje} · {tarih}";
            }
        }
    }

    /// <summary>Bir raporun çalıştırılmış hali: satırlar, özetler ve hangi filtreyle ne zaman üretildiği.</summary>
    public sealed record RaporSonucu(
        Rapor Rapor, IReadOnlyList<object> Satirlar, IReadOnlyList<RaporOzeti> Ozetler, RaporFiltresi Filtre, DateTime Zaman);

    /// <summary>
    /// Tüm raporların SOYUT taban sınıfı. Ekran ve dışa aktarma yalnızca bu türü bilir (POLİMORFİZM): listeye yeni bir rapor
    /// eklemek = yeni bir alt sınıf + DI'da bir satır (ekran kodu değişmez; Açık/Kapalı ilkesi).
    /// <para>
    /// <see cref="Olustur"/> bir ŞABLON METOTTUR (Template Method): adımların sırası burada sabittir
    /// (filtrele → satır üret → özet hesapla); alt sınıflar yalnızca değişen adımları doldurur.
    /// </para>
    /// </summary>
    public abstract class Rapor
    {
        /// <summary>Listede görünen ad (ör. "Eğitim İşleri").</summary>
        public abstract string Ad { get; }

        /// <summary>Raporun ne gösterdiği (tek cümle).</summary>
        public abstract string Aciklama { get; }

        /// <summary>Tarih filtresinin hangi tarihe uygulandığı (kullanıcıya gösterilir).</summary>
        public abstract string TarihAlani { get; }

        /// <summary>Dışa aktarılan dosyanın adı (uzantısız, Türkçe karakter ve boşluk içermez).</summary>
        public abstract string DosyaAdi { get; }

        /// <summary>Raporda hiç satır yoksa gösterilecek yönlendirici mesaj.</summary>
        public abstract string BosMesaj { get; }

        public abstract IReadOnlyList<RaporKolonu> Kolonlar { get; }

        /// <summary>Şablon metot: alt sınıflar bunu DEĞİL, aşağıdaki soyut adımları ezer.</summary>
        public RaporSonucu Olustur(RaporKaynagi kaynak, RaporFiltresi filtre)
        {
            ArgumentNullException.ThrowIfNull(kaynak);
            ArgumentNullException.ThrowIfNull(filtre);
            var satirlar = SatirlariUret(kaynak, filtre);
            return new RaporSonucu(this, satirlar, OzetleriHesapla(satirlar), filtre, DateTime.Now);
        }

        /// <summary>Filtreye uyan kayıtlardan rapor satırlarını üretir.</summary>
        protected abstract IReadOnlyList<object> SatirlariUret(RaporKaynagi kaynak, RaporFiltresi filtre);

        /// <summary>Raporun üstündeki kısa özetler. Varsayılan: yalnızca kayıt sayısı (alt sınıf genişletebilir — sanal metot).</summary>
        protected virtual IReadOnlyList<RaporOzeti> OzetleriHesapla(IReadOnlyList<object> satirlar) =>
            [new("Kayıt", satirlar.Count.ToString())];

        public override string ToString() => Ad;   // açılır listede ad görünsün
    }

    /// <summary>
    /// GENERIC ara sınıf: satır türü (<typeparamref name="TSatir"/>) belli olan raporlar bundan türer.
    /// Alt sınıf satırları KENDİ türüyle üretir ve özetler; tür dönüşümü (object ↔ TSatir) burada bir kez yapılır.
    /// </summary>
    public abstract class Rapor<TSatir> : Rapor where TSatir : class
    {
        protected sealed override IReadOnlyList<object> SatirlariUret(RaporKaynagi kaynak, RaporFiltresi filtre) =>
            Satirlar(kaynak, filtre).ToList();   // List<TSatir>: tablo sütunları satır türünden okur (kovaryans ile object listesi)

        protected sealed override IReadOnlyList<RaporOzeti> OzetleriHesapla(IReadOnlyList<object> satirlar) =>
            Ozetler(satirlar.Cast<TSatir>().ToList());

        /// <summary>Filtreye uyan satırlar (türü belli).</summary>
        protected abstract IEnumerable<TSatir> Satirlar(RaporKaynagi kaynak, RaporFiltresi filtre);

        /// <summary>Satırlardan özetler (türü belli).</summary>
        protected abstract IReadOnlyList<RaporOzeti> Ozetler(IReadOnlyList<TSatir> satirlar);

        /// <summary>Yardımcı: yüzdeyi "%71" biçiminde yazar.</summary>
        protected static string Yuzde(double oran) => oran.ToString("P0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
    }
}
