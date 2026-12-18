using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>
    /// Yapılandırmayı JSON olarak yazar. Notebook ayarları bu dosyadan okur (kullanıcı dosyayı düzenleyip yüklerse
    /// değişiklikleri kullanılır). Türkçe harfler kaçışsız (okunaklı) yazılır.
    /// </summary>
    public sealed class JsonDisaAktarici : DisaAktarici
    {
        public const string Dosya = "egitim_yapilandirmasi.json";

        public override string DosyaAdi => Dosya;
        public override string Aciklama => "ayarlar (notebook bunu okur; düzenlenebilir)";

        public override string Olustur(EgitimYapilandirmasi yapilandirma) => JsonMetni(yapilandirma);

        /// <summary>Notebook da yedek olarak aynı JSON'u gömer; bu yüzden statik ve herkese açık.</summary>
        public static string JsonMetni(EgitimYapilandirmasi yapilandirma)
        {
            using var akis = new MemoryStream();
            using (var yazici = new Utf8JsonWriter(akis, new JsonWriterOptions
                   {
                       Indented = true,
                       Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // "ğ" olduğu gibi, "\u011F" değil
                   }))
            {
                Yaz(yazici, yapilandirma.Agac());
            }
            return Encoding.UTF8.GetString(akis.ToArray()) + "\n";
        }

        /// <summary>Ağacı özyinelemeli (recursive) yazar: sözlük → nesne, liste → dizi, diğerleri → değer.</summary>
        static void Yaz(Utf8JsonWriter y, object? deger)
        {
            switch (deger)
            {
                case null: y.WriteNullValue(); break;
                case string s: y.WriteStringValue(s); break;
                case bool b: y.WriteBooleanValue(b); break;
                case int i: y.WriteNumberValue(i); break;
                case double d: y.WriteNumberValue(d); break;
                case OrderedDictionary<string, object?> sozluk:
                    y.WriteStartObject();
                    foreach (var (anahtar, alt) in sozluk)
                    {
                        y.WritePropertyName(anahtar);
                        Yaz(y, alt);
                    }
                    y.WriteEndObject();
                    break;
                case IEnumerable<string> liste:
                    y.WriteStartArray();
                    foreach (var oge in liste) y.WriteStringValue(oge);
                    y.WriteEndArray();
                    break;
                default:
                    throw new NotSupportedException($"JSON'a yazılamayan değer türü: {deger.GetType().Name}");
            }
        }
    }
}
