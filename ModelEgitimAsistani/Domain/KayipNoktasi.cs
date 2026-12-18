using System.Globalization;
using System.Text;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Loss grafiğinin bir noktası: (kesirli) epoch ve o andaki eğitim kaybı. Değiştirilemez değer nesnesi (record).
    /// Metne çevirme/okuma da burada: <see cref="TrainingJob.KayipGecmisi"/> sütunu "epoch;loss|epoch;loss" biçimindedir.
    /// </summary>
    public readonly record struct KayipNoktasi(double Epoch, double Kayip)
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;   // "0.5" (ondalık nokta): kültürden bağımsız saklama

        public static IReadOnlyList<KayipNoktasi> Coz(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin)) return [];
            var liste = new List<KayipNoktasi>();
            foreach (var parca in metin.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                var ikili = parca.Split(';');
                if (ikili.Length == 2
                    && double.TryParse(ikili[0], NumberStyles.Float, Inv, out var e)
                    && double.TryParse(ikili[1], NumberStyles.Float, Inv, out var k))
                    liste.Add(new KayipNoktasi(e, k));   // bozuk parça atlanır; grafik yine çizilir
            }
            return liste;
        }

        public static string Ekle(string? metin, KayipNoktasi nokta)
        {
            var s = new StringBuilder(metin);
            if (s.Length > 0) s.Append('|');
            s.Append(nokta.Epoch.ToString("0.###", Inv)).Append(';').Append(nokta.Kayip.ToString("0.####", Inv));
            return s.ToString();
        }
    }
}
