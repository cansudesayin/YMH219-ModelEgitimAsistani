using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// FACTORY (fabrika) deseni: dosya uzantısına bakıp uygun <see cref="DatasetAnalyzer"/> alt sınıfını üretir.
    /// Çağıran kod (<c>VeriSetiServisi</c>) "new CsvAnalyzer()" gibi somut sınıfları hiç bilmez; yalnızca
    /// soyut <see cref="DatasetAnalyzer"/> türüyle çalışır. Yeni bir biçim eklemek = yeni alt sınıf + buraya bir satır.
    /// </summary>
    public class AnalyzerFactory
    {
        /// <summary>
        /// Uzantıyı, <see cref="VeriSeti.DesteklenenUzantilar"/>'daki biçime; biçimi de analizciye eşler.
        /// Desteklenen uzantı listesi tek yerde (domain) tutulur, burada tekrar yazılmaz.
        /// </summary>
        public DatasetAnalyzer Olustur(string dosyaYolu)
        {
            if (!VeriSeti.DesteklenenUzantilar.TryGetValue(Path.GetExtension(dosyaYolu), out var format))
                throw new AnalizException(
                    $"\"{Path.GetExtension(dosyaYolu)}\" uzantılı dosyalar analiz edilemez. Desteklenenler: .csv, .json, .jsonl, .txt.");
            return Olustur(format);
        }

        public DatasetAnalyzer Olustur(VeriFormati format) => format switch
        {
            VeriFormati.Csv => new CsvAnalyzer(),
            VeriFormati.Json => new JsonAnalyzer(),
            VeriFormati.Metin => new TextAnalyzer(),
            _ => throw new AnalizException($"{format} biçimi için analizci tanımlı değil."),
        };
    }
}
