using System.Text;
using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.DisaAktarim;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;

namespace ModelEgitimAsistani.Services
{
    /// <summary>Dışa aktarımın sonucu: oluşturulan klasör ve dosyalar (ad — açıklama).</summary>
    public sealed record DisaAktarimSonucu(string Klasor, IReadOnlyList<string> Dosyalar, EgitimYapilandirmasi Yapilandirma);

    /// <summary>
    /// Eğitim işini Google Colab'a aktarır: seçilen klasörün altında işe ait yeni bir klasör açar; her dışa aktarıcının
    /// dosyasını yazar ve veri setini kopyalar.
    ///
    /// Servis somut biçimleri BİLMEZ: DI'a kayıtlı tüm <see cref="DisaAktarici"/> alt sınıflarını (JSON, YAML, notebook,
    /// BENIOKU) sırayla çalıştırır (polimorfizm). Dosya hataları Türkçe <see cref="DisaAktarimException"/>'a çevrilir.
    /// </summary>
    public class ColabDisaAktarmaServisi(
        EgitimServisi egitim, IRepository<TrainingJob> isler, AnalyzerFactory analizciFabrikasi,
        IEnumerable<DisaAktarici> aktaricilar)
    {
        /// <summary>BOM'suz UTF-8: Python, Colab ve YAML okuyucuları dosyanın başında BOM beklemez.</summary>
        static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        public async Task<DisaAktarimSonucu> DisaAktarAsync(int isId, string anaKlasor)
        {
            if (string.IsNullOrWhiteSpace(anaKlasor) || !Directory.Exists(anaKlasor))
                throw new DogrulamaException("Dışa aktarılacak klasör bulunamadı. Lütfen var olan bir klasör seçin.");

            var is_ = await egitim.YetkiliIsiGetirAsync(isId, "dışa aktaramazsınız");
            var veriSeti = is_.Oneri?.VeriSeti
                ?? throw new IsKuraliException("Eğitim işinin veri setine ulaşılamadı. Öneri silinmiş olabilir; listeyi yenileyin.");

            if (!File.Exists(veriSeti.DosyaYolu))
                throw new DisaAktarimException(
                    $"Veri seti dosyası bulunamadı:\n{veriSeti.DosyaYolu}\n\n" +
                    "Dosya taşınmış ya da silinmiş olabilir. Veri Setleri ekranında dosya yolunu güncelleyip yeniden deneyin.");

            // Alan adları (ör. "soru"/"cevap") veritabanında yok: dosya, analizdeki aynı analizciyle yeniden okunur.
            AnalizSonucu analiz;
            try
            {
                var analizci = analizciFabrikasi.Olustur(veriSeti.DosyaYolu);
                analiz = await Task.Run(() => analizci.Analiz(veriSeti.DosyaYolu));
            }
            catch (AnalizException ex)
            {
                throw new DisaAktarimException($"Veri seti okunamadı, dışa aktarılamadı.\n\n{ex.Message}", ex);
            }

            var yapilandirma = EgitimYapilandirmasi.Olustur(is_, analiz);
            var klasor = YeniKlasorYolu(anaKlasor, is_.Ad);
            var dosyalar = new List<string>();
            try
            {
                Directory.CreateDirectory(klasor);
                foreach (var aktarici in aktaricilar)   // POLİMORFİZM: her alt sınıf kendi biçimini üretir
                {
                    await File.WriteAllTextAsync(Path.Combine(klasor, aktarici.DosyaAdi), aktarici.Olustur(yapilandirma), Utf8);
                    dosyalar.Add($"{aktarici.DosyaAdi} — {aktarici.Aciklama}");
                }
                File.Copy(veriSeti.DosyaYolu, Path.Combine(klasor, yapilandirma.VeriDosyasi), overwrite: true);
                dosyalar.Add($"{yapilandirma.VeriDosyasi} — veri seti ({yapilandirma.OrnekSayisi} örnek)");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                throw new DisaAktarimException(
                    $"Dosyalar yazılamadı:\n{klasor}\n\n{ex.Message}\n\n" +
                    "Klasöre yazma izniniz olduğundan ve diskte yer bulunduğundan emin olun.", ex);
            }

            await isler.GuncelleAsync(isId, e => e.DisaAktarildi());
            return new DisaAktarimSonucu(klasor, dosyalar, yapilandirma);
        }

        /// <summary>
        /// "&lt;iş adı&gt; (Colab)" adlı yeni klasör yolu; varsa sonuna 2, 3... eklenir (önceki dışa aktarım ezilmez).
        /// Dosya adında geçersiz karakterler "_" olur.
        /// </summary>
        static string YeniKlasorYolu(string anaKlasor, string isAdi)
        {
            var gecersiz = Path.GetInvalidFileNameChars();
            var ad = new string(isAdi.Select(ch => gecersiz.Contains(ch) ? '_' : ch).ToArray()).Trim().TrimEnd('.');
            if (ad.Length > 60) ad = ad[..60].TrimEnd();
            if (ad.Length == 0) ad = "Egitim";

            var temel = Path.Combine(anaKlasor, $"{ad} (Colab)");
            var yol = temel;
            for (var i = 2; Directory.Exists(yol) || File.Exists(yol); i++)
                yol = $"{temel} {i}";
            return yol;
        }
    }
}
