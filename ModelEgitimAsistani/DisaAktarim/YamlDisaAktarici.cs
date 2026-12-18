using System.Globalization;
using System.Text;

namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>
    /// Yapılandırmayı YAML olarak yazar (insanın okuması ve YAML bekleyen eğitim araçları için). JSON ile AYNI ağaçtan
    /// üretilir. Harici kütüphane kullanılmaz: ağaç küçük ve yapısı belli olduğundan basit bir özyinelemeli yazıcı yeterli.
    /// Metinler her zaman çift tırnakla yazılır; böylece ":" "#" gibi YAML'da anlamlı karakterler sorun çıkarmaz.
    /// </summary>
    public sealed class YamlDisaAktarici : DisaAktarici
    {
        public override string DosyaAdi => "egitim_yapilandirmasi.yaml";
        public override string Aciklama => "aynı ayarlar, YAML biçiminde (okumak için)";

        public override string Olustur(EgitimYapilandirmasi yapilandirma)
        {
            var sb = new StringBuilder();
            sb.Append("# Model Eğitim Asistanı — Colab eğitim yapılandırması\n");
            sb.Append("# İçerik egitim_yapilandirmasi.json ile aynıdır; notebook JSON dosyasını okur.\n");
            Sozluk(sb, yapilandirma.Agac(), girinti: 0);
            return sb.ToString();
        }

        static void Sozluk(StringBuilder sb, OrderedDictionary<string, object?> sozluk, int girinti)
        {
            var bosluk = new string(' ', girinti);
            foreach (var (anahtar, deger) in sozluk)
            {
                switch (deger)
                {
                    case OrderedDictionary<string, object?> alt:
                        sb.Append(bosluk).Append(anahtar).Append(":\n");
                        Sozluk(sb, alt, girinti + 2);
                        break;
                    case IReadOnlyList<string> { Count: 0 }:
                        sb.Append(bosluk).Append(anahtar).Append(": []\n");
                        break;
                    case IEnumerable<string> liste when deger is not string:
                        sb.Append(bosluk).Append(anahtar).Append(":\n");
                        foreach (var oge in liste)
                            sb.Append(bosluk).Append("  - ").Append(Deger(oge)).Append('\n');
                        break;
                    default:
                        sb.Append(bosluk).Append(anahtar).Append(": ").Append(Deger(deger)).Append('\n');
                        break;
                }
            }
        }

        /// <summary>Tek bir değerin YAML yazımı (sayılar nokta ile, metinler kaçışlı çift tırnakta).</summary>
        static string Deger(object? deger) => deger switch
        {
            null => "null",
            bool b => b ? "true" : "false",
            int i => i.ToString(CultureInfo.InvariantCulture),
            // "R" biçimi 2e-5'i "2E-05" yazar; bazı YAML okuyucuları (PyYAML) noktasız üslü sayıyı METİN sanır.
            double d => d.ToString("0.0###############", CultureInfo.InvariantCulture),
            string s => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t") + "\"",
            _ => throw new NotSupportedException($"YAML'a yazılamayan değer türü: {deger.GetType().Name}"),
        };
    }
}
