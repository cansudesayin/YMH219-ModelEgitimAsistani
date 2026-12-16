using System.Text;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Analiz
{
    /// <summary>
    /// CSV dosyası analizcisi (<see cref="DatasetAnalyzer"/>'dan KALITIM).
    /// İlk satır başlıktır (sütun adları); her sonraki satır bir örnektir.
    /// Ayırıcı (virgül, noktalı virgül veya sekme) ilk satırdan otomatik bulunur.
    /// Çift tırnak içindeki virgül, satır sonu ve "" (kaçırılmış tırnak) standart CSV kuralına göre okunur.
    /// </summary>
    public class CsvAnalyzer : DatasetAnalyzer
    {
        public override VeriFormati Format => VeriFormati.Csv;

        protected override OkumaSonucu OrnekleriOku(string icerik, string dosyaYolu)
        {
            var ayirici = AyiriciyiBul(icerik);
            var satirlar = Ayristir(icerik, ayirici);
            var uyarilar = new List<string>();

            // Tamamen boş satırlar (ör. dosya sonundaki boş satır) atlanır.
            var bosSatir = satirlar.RemoveAll(s => s.Hucreler.All(string.IsNullOrWhiteSpace));
            if (satirlar.Count == 0)
                throw new AnalizException("CSV dosyasında okunabilir satır yok.");

            var baslik = BasliklariHazirla(satirlar[0].Hucreler);
            if (satirlar.Count == 1)
                throw new AnalizException("CSV dosyasında yalnızca başlık satırı var; örnek (veri satırı) yok.");

            var ornekler = new List<VeriOrnegi>();
            int farkliSutunlu = 0, ilkFarkliSatir = 0;
            foreach (var satir in satirlar.Skip(1))
            {
                if (satir.Hucreler.Count != baslik.Count)
                {
                    farkliSutunlu++;
                    if (ilkFarkliSatir == 0) ilkFarkliSatir = satir.SatirNo;
                }
                // Eksik hücre boş kabul edilir, fazla hücre yok sayılır.
                var alanlar = baslik.Select((ad, i) =>
                    new KeyValuePair<string, string>(ad, i < satir.Hucreler.Count ? satir.Hucreler[i].Trim() : "")).ToList();
                ornekler.Add(new VeriOrnegi(alanlar));
            }

            if (bosSatir > 0)
                uyarilar.Add($"{bosSatir} boş satır atlandı.");
            if (farkliSutunlu > 0)
                uyarilar.Add($"{farkliSutunlu} satırın sütun sayısı başlıktan ({baslik.Count}) farklı (ilki {ilkFarkliSatir}. satır); " +
                             "eksik hücreler boş kabul edildi. Hücre içinde ayırıcı varsa hücreyi çift tırnağa alın.");
            if (ayirici != ',')
                uyarilar.Add($"Ayırıcı olarak {(ayirici == ';' ? "noktalı virgül (;)" : "sekme")} kullanıldı.");

            return new OkumaSonucu(ornekler, baslik, uyarilar);
        }

        /// <summary>Boş veya tekrarlanan başlıklara ad verir ("sütun3", "soru_2").</summary>
        static List<string> BasliklariHazirla(List<string> hucreler)
        {
            var sonuc = new List<string>();
            for (var i = 0; i < hucreler.Count; i++)
            {
                var ad = string.IsNullOrWhiteSpace(hucreler[i]) ? $"sütun{i + 1}" : hucreler[i].Trim();
                var aday = ad;
                for (var n = 2; sonuc.Contains(aday, StringComparer.OrdinalIgnoreCase); n++) aday = $"{ad}_{n}";
                sonuc.Add(aday);
            }
            return sonuc;
        }

        /// <summary>İlk satırda (tırnak dışında) en çok geçen ayırıcıyı seçer; hiçbiri yoksa virgül.</summary>
        static char AyiriciyiBul(string icerik)
        {
            char[] adaylar = [',', ';', '\t'];
            var sayilar = new int[adaylar.Length];
            var tirnakta = false;
            foreach (var c in icerik)
            {
                if (c == '"') tirnakta = !tirnakta;
                else if (!tirnakta && c is '\n' or '\r') break;
                else if (!tirnakta && Array.IndexOf(adaylar, c) is var i and >= 0) sayilar[i]++;
            }
            var enCok = Array.IndexOf(sayilar, sayilar.Max());
            return sayilar[enCok] == 0 ? ',' : adaylar[enCok];
        }

        sealed record CsvSatiri(int SatirNo, List<string> Hucreler);

        /// <summary>
        /// Basit bir CSV ayrıştırıcı (durum makinesi): tırnak içinde mi değil mi diye bakarak karakter karakter ilerler.
        /// Kapanmamış tırnak varsa hangi satırda açıldığını söyleyen Türkçe hata fırlatır.
        /// </summary>
        static List<CsvSatiri> Ayristir(string icerik, char ayirici)
        {
            var satirlar = new List<CsvSatiri>();
            var hucreler = new List<string>();
            var hucre = new StringBuilder();
            bool tirnakta = false;
            int satirNo = 1, kayitBaslangici = 1, tirnakAcilanSatir = 0;

            for (var i = 0; i < icerik.Length; i++)
            {
                var c = icerik[i];
                if (tirnakta)
                {
                    if (c == '"' && i + 1 < icerik.Length && icerik[i + 1] == '"') { hucre.Append('"'); i++; }   // "" → "
                    else if (c == '"') tirnakta = false;
                    else
                    {
                        if (c == '\n') satirNo++;
                        hucre.Append(c);
                    }
                    continue;
                }

                if (c == '"' && hucre.Length == 0) { tirnakta = true; tirnakAcilanSatir = satirNo; }
                else if (c == ayirici) { hucreler.Add(hucre.ToString()); hucre.Clear(); }
                else if (c is '\r' or '\n')
                {
                    if (c == '\r' && i + 1 < icerik.Length && icerik[i + 1] == '\n') i++;   // \r\n tek satır sonu
                    hucreler.Add(hucre.ToString()); hucre.Clear();
                    satirlar.Add(new CsvSatiri(kayitBaslangici, hucreler));
                    hucreler = [];
                    satirNo++;
                    kayitBaslangici = satirNo;
                }
                else hucre.Append(c);
            }

            if (tirnakta)
                throw new AnalizException($"CSV dosyası okunamadı: {tirnakAcilanSatir}. satırda açılan çift tırnak (\") kapatılmamış.");

            if (hucre.Length > 0 || hucreler.Count > 0)
            {
                hucreler.Add(hucre.ToString());
                satirlar.Add(new CsvSatiri(kayitBaslangici, hucreler));
            }
            return satirlar;
        }
    }
}
