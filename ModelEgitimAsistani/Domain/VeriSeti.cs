using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Projeye ait eğitim veri seti ve analiz sonuçları (VeriSetleri tablosu).
    /// Analiz alanları, dosya analiz edilene kadar boştur (null).
    /// İlişkiler: Proje (N-1), Oneriler (1-N).
    /// </summary>
    public class VeriSeti : Varlik
    {
        /// <summary>Desteklenen dosya uzantıları ve karşılık gelen formatlar.</summary>
        public static readonly IReadOnlyDictionary<string, VeriFormati> DesteklenenUzantilar =
            new Dictionary<string, VeriFormati>(StringComparer.OrdinalIgnoreCase)
            {
                [".csv"] = VeriFormati.Csv,
                [".json"] = VeriFormati.Json,
                [".jsonl"] = VeriFormati.Json,
                [".txt"] = VeriFormati.Metin,
            };

        private VeriSeti() { }

        public VeriSeti(string ad, string dosyaYolu, int projeId)
        {
            Guncelle(ad, dosyaYolu, projeId);
        }

        public string Ad { get; private set; } = string.Empty;
        public string DosyaYolu { get; private set; } = string.Empty;
        public VeriFormati Format { get; private set; }

        public int ProjeId { get; private set; }
        public Proje? Proje { get; private set; }

        // --- Analiz sonuçları ---
        public long? DosyaBoyutuBayt { get; private set; }
        public int? OrnekSayisi { get; private set; }
        public int? OrtalamaTokenSayisi { get; private set; }
        public int? MaksimumTokenSayisi { get; private set; }
        public string? Dil { get; private set; }
        public GorevTuru GorevTuru { get; private set; } = GorevTuru.Belirsiz;
        public string? AnalizOzeti { get; private set; }
        public DateTime? AnalizTarihi { get; private set; }

        public ICollection<Oneri> Oneriler { get; private set; } = new List<Oneri>();

        /// <summary>Listede gösterilen kısa dosya adı (tam yol yerine).</summary>
        [NotMapped]
        public string DosyaAdi => Path.GetFileName(DosyaYolu);

        /// <summary>Hesaplanan özellik: veritabanında sütunu yoktur.</summary>
        [NotMapped]
        public bool AnalizEdildiMi => AnalizTarihi.HasValue;

        public void Guncelle(string ad, string dosyaYolu, int projeId)
        {
            Ad = Dogrula.ZorunluMetin(ad, "Veri seti adı", enAz: 2, enFazla: 100);
            var yol = Dogrula.ZorunluMetin(dosyaYolu, "Dosya yolu", enFazla: 500);
            if (!DesteklenenUzantilar.TryGetValue(Path.GetExtension(yol), out var format))
                throw new DogrulamaException(
                    "Desteklenmeyen dosya türü. Yalnızca .csv, .json, .jsonl ve .txt dosyaları kullanılabilir.", "Dosya yolu");

            // Dosya değiştiyse eski analiz geçersizdir.
            if (!string.Equals(DosyaYolu, yol, StringComparison.OrdinalIgnoreCase))
                AnaliziTemizle();

            DosyaYolu = yol;
            Format = format;
            ProjeId = Dogrula.Secilmis(projeId, "proje");
        }

        public void AnalizSonucunuKaydet(long dosyaBoyutu, int ornekSayisi, int ortalamaToken, int maksimumToken,
                                        string? dil, GorevTuru gorevTuru, string? ozet)
        {
            DosyaBoyutuBayt = dosyaBoyutu;
            OrnekSayisi = ornekSayisi;
            OrtalamaTokenSayisi = ortalamaToken;
            MaksimumTokenSayisi = maksimumToken;
            Dil = dil;
            GorevTuru = gorevTuru;
            AnalizOzeti = ozet;
            AnalizTarihi = DateTime.Now;
        }

        void AnaliziTemizle()
        {
            DosyaBoyutuBayt = null;
            OrnekSayisi = OrtalamaTokenSayisi = MaksimumTokenSayisi = null;
            Dil = AnalizOzeti = null;
            GorevTuru = GorevTuru.Belirsiz;
            AnalizTarihi = null;
        }

        public override string ToString() => Ad;
    }
}
