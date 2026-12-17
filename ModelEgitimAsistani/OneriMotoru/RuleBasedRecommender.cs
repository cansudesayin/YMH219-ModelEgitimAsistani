using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.OneriMotoru
{
    /// <summary>
    /// KURAL TABANLI öneri stratejisi (<see cref="IModelRecommender"/>'ın bir uygulaması).
    ///
    /// Yapay zekâ kullanmaz; her kararı açıkça yazılmış bir kurala dayanır ve her kural gerekçeye bir madde ekler.
    /// Bu yüzden her zaman çalışır ve aynı girdiye her zaman aynı öneriyi verir (deterministik).
    /// Yapay zekâ stratejisi erişilemediğinde (Ollama kapalı) bu strateji devreye girer.
    ///
    /// Adımlar:
    ///  1) Maksimum dizi uzunluğu  ← en uzun örneğin token sayısı
    ///  2) Hedef model boyutu      ← örnek sayısı + görev türü + dil
    ///  3) Model seçimi            ← hedef boyuta en yakın, bağlamı yeten ve GPU'ya sığan aktif model
    ///  4) LoRA ayarları           ← örnek sayısı, model boyutu, dizi uzunluğu ve GPU belleği
    /// </summary>
    public class RuleBasedRecommender : IModelRecommender
    {
        /// <summary>Model boyutu basamakları (milyar parametre). Hedef boyut bunlardan biri olur.</summary>
        static readonly double[] BoyutBasamaklari = [0.5, 1.5, 3, 7, 14];

        /// <summary>Sohbet şablonu ve özel token'lar için en uzun örneğe eklenen pay (token).</summary>
        const int SablonPayi = 64;

        /// <summary>Önerilen en uzun dizi; daha uzunu Colab'da belleği hızla tüketir.</summary>
        const int EnUzunDizi = 4096;

        /// <summary>Hedeflenen etkin batch boyutu (batch × gradyan birikimi).</summary>
        const int HedefEtkinBatch = 16;

        public OneriStratejisi Strateji => OneriStratejisi.KuralTabanli;
        public string Ad => "Kural tabanlı";

        /// <summary>Kural tabanlı öneri anında hesaplanır; ilerleme bildirmeye gerek yoktur.</summary>
        public Task<OneriTaslagi> OnerAsync(OneriGirdisi girdi, IProgress<OneriIlerlemesi>? ilerleme = null,
                                            CancellationToken iptal = default)
        {
            iptal.ThrowIfCancellationRequested();
            var vs = girdi.VeriSeti;
            if (!vs.AnalizEdildiMi || vs.OrnekSayisi is not int ornek || ornek <= 0)
                throw new IsKuraliException(
                    $"\"{vs.Ad}\" henüz analiz edilmedi. Önce Veri Setleri ekranında \"Analiz Et\" düğmesine tıklayın.");

            var maksToken = vs.MaksimumTokenSayisi ?? 0;
            var gerekce = new List<string>
            {
                $"Veri seti: {ornek:N0} örnek, görev \"{vs.GorevTuru.GorunenAd()}\", dil {vs.Dil ?? "belirsiz"}, " +
                $"ortalama ~{vs.OrtalamaTokenSayisi ?? 0:N0} / en uzun ~{maksToken:N0} token.",
            };

            // 1) Dizi uzunluğu
            var dizi = DiziUzunlugu(maksToken, gerekce);

            // 2) Hedef boyut ve uzmanlık
            var hedefB = HedefBoyut(vs, ornek, gerekce);
            var uzmanlik = vs.GorevTuru == GorevTuru.KodUretimi ? ModelUzmanligi.Kod : ModelUzmanligi.Genel;

            // 3) Model seçimi
            var adaylar = UygunModeller(girdi, dizi);
            if (adaylar.Count == 0)
                throw new IsKuraliException(UygunModelYokMesaji(girdi, dizi));

            var model = adaylar
                .OrderBy(m => Skor(m, hedefB, uzmanlik, girdi.Gpu))
                .ThenBy(m => m.ParametreMilyar)   // eşitlikte küçük olan (daha ucuz)
                .First();
            ModelGerekcesi(model, hedefB, uzmanlik, girdi.Gpu, gerekce);

            // 4) LoRA ayarları
            var ayarlar = LoraAyarlariHesapla(vs, ornek, model, dizi, girdi.Gpu, gerekce);

            iptal.ThrowIfCancellationRequested();
            var metin = string.Join(Environment.NewLine, gerekce.Select(m => "• " + m));
            return Task.FromResult(new OneriTaslagi(model, ayarlar, metin));
        }

        /// <summary>
        /// Bu girdi için seçilebilecek modeller: aktif, bağlamı <paramref name="diziUzunlugu"/>'na yeten ve
        /// QLoRA ile bile olsa GPU belleğine sığan modeller. Yapay zekâ stratejisi de AYNI listeden seçim yapar.
        /// </summary>
        public static List<QwenModel> UygunModeller(OneriGirdisi girdi, int diziUzunlugu) =>
            girdi.Modeller
                .Where(m => m.AktifMi
                         && m.BaglamUzunlugu >= diziUzunlugu
                         && m.TahminiQLoraVramGb <= girdi.Gpu.VramGb)
                .ToList();

        // ------------------------------------------------------------------ 1) Dizi uzunluğu

        /// <summary>
        /// En uzun örnek + şablon payı, 2'nin kuvvetine yuvarlanır (256 … 4096).
        /// Daha uzun örnekler eğitimde kesilir; bu durumda gerekçeye uyarı eklenir.
        /// </summary>
        static int DiziUzunlugu(int maksToken, List<string> gerekce)
        {
            var gereken = maksToken + SablonPayi;
            var dizi = 256;
            while (dizi < gereken && dizi < EnUzunDizi)
                dizi *= 2;

            gerekce.Add(gereken > EnUzunDizi
                ? $"Maksimum dizi uzunluğu {dizi:N0} token: en uzun örnek bundan uzun, eğitimde kesilecek (daha kısa örnekler önerilir)."
                : $"Maksimum dizi uzunluğu {dizi:N0} token: en uzun örnek (~{maksToken:N0}) ve sohbet şablonu için ~{SablonPayi} token pay sığar.");
            return dizi;
        }

        // ------------------------------------------------------------------ 2) Hedef boyut

        static double HedefBoyut(VeriSeti vs, int ornek, List<string> gerekce)
        {
            // Örnek sayısına göre başlangıç basamağı: az veride büyük model ezberler (overfitting) ve kaynak israfıdır.
            var (basamak, aciklama) = ornek switch
            {
                < 200 => (0, "200'den az örnek var; küçük veride büyük model ezberler, küçük model yeterli"),
                < 2_000 => (1, "200–2.000 örnek arası; küçük-orta boy model uygun"),
                < 20_000 => (2, "2.000–20.000 örnek arası; orta boy model veriden yararlanabilir"),
                _ => (3, "20.000'den fazla örnek var; büyük model veriden yararlanabilir"),
            };
            gerekce.Add($"Örnek sayısı: {aciklama} (~{BoyutBasamaklari[basamak]:0.#}B).");

            var uretken = vs.GorevTuru is GorevTuru.Sohbet or GorevTuru.MetinUretimi or GorevTuru.Ozetleme or GorevTuru.KodUretimi;
            if (uretken)
            {
                basamak++;
                gerekce.Add("Görev serbest metin üretimi gerektirdiği için bir basamak büyük model hedeflendi.");
            }
            else if (vs.GorevTuru == GorevTuru.Siniflandirma && basamak > 0)
            {
                basamak--;
                gerekce.Add("Sınıflandırma kısa bir etiket ürettiği için bir basamak küçük model yeterli.");
            }

            var turkce = vs.Dil is not null && vs.Dil.Contains("Türkçe", StringComparison.OrdinalIgnoreCase);
            if (turkce && vs.GorevTuru != GorevTuru.Siniflandirma && basamak < 1)
            {
                basamak = 1;
                gerekce.Add("Türkçe metin üretiminde 0,5B modeller zayıf kaldığı için en az ~1,5B hedeflendi.");
            }

            basamak = Math.Clamp(basamak, 0, BoyutBasamaklari.Length - 1);
            return BoyutBasamaklari[basamak];
        }

        // ------------------------------------------------------------------ 3) Model seçimi

        /// <summary>
        /// Küçük skor = daha uygun. Hedef boyuta uzaklık (logaritmik: 0,5B→1,5B farkı 7B→14B farkına yakın sayılır),
        /// uzmanlık uyuşmazlığı ve QLoRA zorunluluğu (4-bit kalite kaybı) skoru artırır.
        /// </summary>
        static double Skor(QwenModel m, double hedefB, ModelUzmanligi uzmanlik, GpuProfili gpu)
        {
            var skor = Math.Abs(Math.Log2(m.ParametreMilyar / hedefB));
            if (m.Uzmanlik != uzmanlik) skor += 3;
            if (m.TahminiLoraVramGb > gpu.VramGb) skor += 0.25;
            return skor;
        }

        static void ModelGerekcesi(QwenModel m, double hedefB, ModelUzmanligi uzmanlik, GpuProfili gpu, List<string> gerekce)
        {
            gerekce.Add($"Hedef boyut ~{hedefB:0.#}B. Seçilen model {m.Ad} ({m.ParametreMilyar:0.#}B, bağlam {m.BaglamUzunlugu:N0} token): " +
                        $"hedefe en yakın, bağlamı yeten ve {gpu.VramGb} GB belleğe sığan aktif model.");
            if (uzmanlik == ModelUzmanligi.Kod && m.Uzmanlik == ModelUzmanligi.Kod)
                gerekce.Add("Görev kod üretimi olduğu için kod uzmanı (Coder) model tercih edildi.");
            else if (m.Uzmanlik != uzmanlik)
                gerekce.Add($"Uyarı: görevle aynı uzmanlıkta ({uzmanlik.GorunenAd()}) uygun model bulunamadı; en yakın model seçildi.");
            if (!m.Lisans.Contains("Apache", StringComparison.OrdinalIgnoreCase))
                gerekce.Add($"Not: modelin lisansı \"{m.Lisans}\"; ticari kullanım kısıtlı olabilir.");
        }

        static string UygunModelYokMesaji(OneriGirdisi girdi, int dizi)
        {
            if (!girdi.Modeller.Any(m => m.AktifMi))
                return "Model kataloğunda aktif model yok. Yöneticiden en az bir modeli aktif yapmasını isteyin.";
            if (!girdi.Modeller.Any(m => m.AktifMi && m.BaglamUzunlugu >= dizi))
                return $"Veri setindeki en uzun örnek için gereken {dizi:N0} token bağlamı destekleyen aktif model yok.";
            return $"Seçilen GPU belleğine ({girdi.Gpu.VramGb} GB) QLoRA ile bile sığan aktif model yok. " +
                   "Daha büyük bir hedef GPU seçin.";
        }

        // ------------------------------------------------------------------ 4) LoRA ayarları

        static LoraAyarlari LoraAyarlariHesapla(VeriSeti vs, int ornek, QwenModel m, int dizi, GpuProfili gpu, List<string> gerekce)
        {
            // Bellek: 16-bit LoRA sığıyorsa onu, sığmıyorsa 4-bit QLoRA'yı öner.
            var qlora = m.TahminiLoraVramGb > gpu.VramGb;
            gerekce.Add(qlora
                ? $"Bellek: LoRA ~{m.TahminiLoraVramGb:0.#} GB > {gpu.VramGb} GB olduğundan QLoRA (4-bit, ~{m.TahminiQLoraVramGb:0.#} GB) önerildi."
                : $"Bellek: LoRA ~{m.TahminiLoraVramGb:0.#} GB ≤ {gpu.VramGb} GB; 4-bit sıkıştırmaya gerek yok, kayıpsız LoRA önerildi.");

            // Rank: küçük veri / sınıflandırma için düşük rank (az parametre, ezber riski düşük).
            var rank = vs.GorevTuru == GorevTuru.Siniflandirma || ornek < 1_000 ? 8 : ornek < 10_000 ? 16 : 32;
            var alpha = rank * 2;
            var dropout = ornek < 1_000 ? 0.1 : 0.05;
            gerekce.Add($"LoRA rank r={rank}, alpha={alpha} (yaygın kural: alpha = 2×r), dropout={dropout:0.##}" +
                        (ornek < 1_000 ? " (az veride ezberi azaltmak için yüksek)." : "."));

            // Öğrenme oranı: büyük modellerde daha küçük adım.
            var lr = m.ParametreMilyar >= 7 ? 1e-4 : 2e-4;
            var epoch = ornek switch { < 100 => 5, < 1_000 => 3, < 10_000 => 2, _ => 1 };
            gerekce.Add($"Öğrenme oranı {lr:0.####} (LoRA için yaygın değer{(lr < 2e-4 ? ", büyük modelde yarıya indirildi" : "")}); " +
                        $"{epoch} epoch (veri azaldıkça model veriyi daha çok kez görmeli).");

            // Batch: uzun dizide ve dar bellekte küçülür; eksik kalan kısım gradyan birikimiyle tamamlanır.
            var batch = dizi <= 512 ? 8 : dizi <= 1_024 ? 4 : dizi <= 2_048 ? 2 : 1;
            if (qlora || m.TahminiLoraVramGb > gpu.VramGb * 0.6)
                batch = Math.Max(1, batch / 2);
            var hedefEtkin = Math.Clamp(ornek / 4, 1, HedefEtkinBatch);   // çok az veride her epoch'ta birkaç adım kalsın
            batch = Math.Min(batch, hedefEtkin);
            var birikim = Math.Max(1, hedefEtkin / batch);
            gerekce.Add($"Batch {batch} × gradyan birikimi {birikim} = etkin batch {batch * birikim} " +
                        "(dizi uzunluğu ve belleğe göre; az veride her epoch'ta birkaç güncelleme adımı kalacak şekilde).");

            // Hedef katmanlar: üretken görevde tüm doğrusal katmanlar, diğerlerinde yalnızca dikkat katmanları.
            var tumKatmanlar = vs.GorevTuru is GorevTuru.Sohbet or GorevTuru.MetinUretimi or GorevTuru.Ozetleme or GorevTuru.KodUretimi
                               || ornek >= 1_000;
            var moduller = tumKatmanlar
                ? "q_proj,k_proj,v_proj,o_proj,gate_proj,up_proj,down_proj"
                : "q_proj,k_proj,v_proj,o_proj";
            gerekce.Add(tumKatmanlar
                ? "LoRA tüm doğrusal katmanlara (dikkat + MLP) uygulanır: üretken görevde daha iyi uyum."
                : "LoRA yalnızca dikkat katmanlarına uygulanır: küçük veri için yeterli ve hafif.");

            return new LoraAyarlari(rank, alpha, dropout, lr, batch, birikim, epoch, dizi, qlora, moduller);
        }
    }
}
