using System.Globalization;
using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>
    /// Colab'a aktarılacak TÜM bilgi: model, LoRA ayarları, eğitim ayarları ve verinin nasıl okunacağı.
    /// Değiştirilemez (record). Bütün dışa aktarıcılar (JSON, YAML, notebook, BENIOKU) AYNI nesneden üretir;
    /// böylece dosyalar birbiriyle hiçbir zaman çelişmez.
    /// </summary>
    public sealed record EgitimYapilandirmasi(
        string IsAdi,
        DateTime OlusturmaTarihi,
        // model
        string ModelAdi,
        string HuggingFaceId,
        double ParametreMilyar,
        // LoRA
        int Rank,
        int Alpha,
        double Dropout,
        IReadOnlyList<string> HedefModuller,
        // eğitim
        double OgrenmeOrani,
        int BatchBoyutu,
        int GradyanBirikimi,
        int EpochSayisi,
        int MaksimumDiziUzunlugu,
        bool QLora,
        // veri
        string VeriDosyasi,
        string VeriFormati,                    // "csv" | "json" | "txt"
        string Gorev,
        string Dil,
        int OrnekSayisi,
        string VeriModu,                       // "sohbet" | "metin" | "mesajlar"
        IReadOnlyList<string> GirdiAlanlari,
        string? CiktiAlani,
        string? MesajAlani,
        string? SistemTalimati,
        // öneri
        string Strateji,
        int HedefVramGb,
        string Gerekce)
    {
        /// <summary>Veri modları (notebook bunlara göre veriyi çevirir).</summary>
        public const string ModSohbet = "sohbet", ModMetin = "metin", ModMesajlar = "mesajlar";

        /// <summary>
        /// FABRİKA METODU: eğitim işinden (öneri + model + veri seti yüklü olmalı) ve veri dosyasının güncel analizinden
        /// yapılandırmayı kurar. Analiz, alan adlarını (ör. "soru", "cevap") bulmak için gerekir; veritabanında yalnızca özet var.
        /// </summary>
        public static EgitimYapilandirmasi Olustur(TrainingJob is_, AnalizSonucu analiz)
        {
            var oneri = is_.Oneri ?? throw new IsKuraliException("Eğitim işinin önerisi bulunamadı. Öneri silinmiş olabilir.");
            var model = oneri.QwenModel ?? throw new IsKuraliException("Önerilen model katalogda bulunamadı.");
            var veriSeti = oneri.VeriSeti ?? throw new IsKuraliException("Önerinin veri seti bulunamadı.");
            var a = oneri.Ayarlar;

            var (mod, girdi, cikti, mesaj) = AlanlariEslestir(analiz);
            var turkce = analiz.Dil.StartsWith("Türkçe", StringComparison.OrdinalIgnoreCase);

            return new EgitimYapilandirmasi(
                IsAdi: is_.Ad,
                OlusturmaTarihi: DateTime.Now,
                ModelAdi: model.Ad,
                HuggingFaceId: model.HuggingFaceId,
                ParametreMilyar: model.ParametreMilyar,
                Rank: a.Rank,
                Alpha: a.Alpha,
                Dropout: a.Dropout,
                HedefModuller: a.HedefModuller.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                OgrenmeOrani: a.OgrenmeOrani,
                BatchBoyutu: a.BatchBoyutu,
                GradyanBirikimi: a.GradyanBirikimi,
                EpochSayisi: a.EpochSayisi,
                MaksimumDiziUzunlugu: a.MaksimumDiziUzunlugu,
                QLora: a.QLoraKullan,
                VeriDosyasi: Path.GetFileName(veriSeti.DosyaYolu),
                VeriFormati: analiz.Format switch
                {
                    Domain.VeriFormati.Csv => "csv",
                    Domain.VeriFormati.Json => "json",
                    _ => "txt",
                },
                Gorev: analiz.GorevTuru.GorunenAd(),
                Dil: analiz.Dil,
                OrnekSayisi: analiz.OrnekSayisi,
                VeriModu: mod,
                GirdiAlanlari: girdi,
                CiktiAlani: cikti,
                MesajAlani: mesaj,
                SistemTalimati: mod == ModSohbet ? TalimatOlustur(analiz, turkce) : null,
                Strateji: oneri.Strateji.GorunenAd() + (oneri.YapayZekaModeli is { } ym ? $" ({ym})" : ""),
                HedefVramGb: oneri.HedefVramGb,
                Gerekce: oneri.Gerekce.ReplaceLineEndings("\n"));   // tüm dosyalarda aynı metin (YAML "\r" taşımaz)
        }

        /// <summary>
        /// Hangi alan modele SORULACAK (girdi), hangisi YANIT olarak öğretilecek (çıktı)?
        /// Analizcinin görev türü tahminindeki alan sözlükleri kullanılır; tanınmazsa son alan çıktı sayılır.
        /// </summary>
        static (string mod, IReadOnlyList<string> girdi, string? cikti, string? mesaj) AlanlariEslestir(AnalizSonucu analiz)
        {
            if (analiz.Format == Domain.VeriFormati.Metin)
                return (ModMetin, ["metin"], null, null);   // düz metin: her paragraf bir örnek, model metni sürdürmeyi öğrenir

            var alanlar = analiz.Alanlar;
            string? Bul(string[] adaylar) =>
                alanlar.FirstOrDefault(x => adaylar.Contains(MetinIstatistigi.AlanAdiniSadelestir(x)));

            if (Bul(DatasetAnalyzer.SohbetAlanlari) is { } sohbet)
                return (ModMesajlar, [], null, sohbet);      // hazır mesaj listesi (role/content ya da from/value)

            if (alanlar.Count < 2)
                return (ModMetin, alanlar.ToList(), null, null);

            var cikti = analiz.GorevTuru switch
            {
                GorevTuru.Siniflandirma => Bul(DatasetAnalyzer.EtiketAlanlari),
                GorevTuru.Ozetleme => Bul(DatasetAnalyzer.OzetAlanlari),
                GorevTuru.KodUretimi => Bul(DatasetAnalyzer.KodAlanlari),
                _ => Bul(DatasetAnalyzer.CevapAlanlari),
            } ?? Bul(DatasetAnalyzer.CevapAlanlari) ?? alanlar[^1];

            return (ModSohbet, alanlar.Where(x => x != cikti).ToList(), cikti, null);
        }

        /// <summary>Modele her örnekte verilecek kısa görev talimatı (verinin diline göre).</summary>
        static string TalimatOlustur(AnalizSonucu analiz, bool turkce)
        {
            var etiketler = analiz.EtiketDagilimi is { Count: > 0 } d
                ? string.Join(", ", d.OrderByDescending(x => x.Value).Select(x => x.Key))
                : null;
            return (analiz.GorevTuru, turkce) switch
            {
                (GorevTuru.Siniflandirma, true) => "Verilen metni sınıflandır ve yalnızca etiketi yaz." + (etiketler is null ? "" : $" Etiketler: {etiketler}."),
                (GorevTuru.Siniflandirma, false) => "Classify the given text and answer with the label only." + (etiketler is null ? "" : $" Labels: {etiketler}."),
                (GorevTuru.SoruCevap, true) => "Soruyu doğru, açık ve kısa yanıtla.",
                (GorevTuru.SoruCevap, false) => "Answer the question accurately and concisely.",
                (GorevTuru.Ozetleme, true) => "Verilen metni kısa ve öz biçimde özetle.",
                (GorevTuru.Ozetleme, false) => "Summarize the given text concisely.",
                (GorevTuru.KodUretimi, true) => "İsteneni yapan, çalışan ve açıklamalı kod yaz.",
                (GorevTuru.KodUretimi, false) => "Write working, commented code that does what is asked.",
                (_, true) => "Talimatları dikkatle izleyen yardımsever bir asistansın.",
                (_, false) => "You are a helpful assistant that follows instructions carefully.",
            };
        }

        /// <summary>
        /// Yapılandırmanın SIRALI ağacı (bölüm → anahtar → değer). JSON ve YAML aktarıcıları bu ağacı kendi biçimlerinde yazar:
        /// aynı veri, farklı gösterim. Anahtarlar Python'dan rahat okunsun diye ASCII ve snake_case.
        /// </summary>
        public OrderedDictionary<string, object?> Agac() => new()
        {
            ["aciklama"] = "Model Eğitim Asistanı tarafından üretildi. Google Colab'da colab_egitim.ipynb ile kullanılır.",
            ["is_adi"] = IsAdi,
            ["olusturma_tarihi"] = OlusturmaTarihi.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
            ["model"] = new OrderedDictionary<string, object?>
            {
                ["ad"] = ModelAdi,
                ["huggingface_id"] = HuggingFaceId,
                ["parametre_milyar"] = ParametreMilyar,
            },
            ["lora"] = new OrderedDictionary<string, object?>
            {
                ["r"] = Rank,
                ["alpha"] = Alpha,
                ["dropout"] = Dropout,
                ["hedef_moduller"] = HedefModuller,
            },
            ["egitim"] = new OrderedDictionary<string, object?>
            {
                ["ogrenme_orani"] = OgrenmeOrani,
                ["batch_boyutu"] = BatchBoyutu,
                ["gradyan_birikimi"] = GradyanBirikimi,
                ["epoch"] = EpochSayisi,
                ["maks_dizi_uzunlugu"] = MaksimumDiziUzunlugu,
                ["qlora_4bit"] = QLora,
            },
            ["veri"] = new OrderedDictionary<string, object?>
            {
                ["dosya"] = VeriDosyasi,
                ["format"] = VeriFormati,
                ["gorev"] = Gorev,
                ["dil"] = Dil,
                ["ornek_sayisi"] = OrnekSayisi,
                ["mod"] = VeriModu,
                ["girdi_alanlari"] = GirdiAlanlari,
                ["cikti_alani"] = CiktiAlani,
                ["mesaj_alani"] = MesajAlani,
                ["sistem_talimati"] = SistemTalimati,
            },
            ["oneri"] = new OrderedDictionary<string, object?>
            {
                ["strateji"] = Strateji,
                ["hedef_gpu_bellegi_gb"] = HedefVramGb,
                ["gerekce"] = Gerekce,
            },
        };
    }

    /// <summary>Dışa aktarım sırasında oluşan, kullanıcıya gösterilecek Türkçe hata (dosya bulunamadı, yazılamadı vb.).</summary>
    public class DisaAktarimException(string mesaj, Exception? ic = null) : Exception(mesaj, ic);
}
