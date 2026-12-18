using System.Globalization;
using System.Text;

namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>Klasördeki dosyaları ve Colab'da yapılacakları adım adım anlatan Türkçe BENIOKU (Markdown).</summary>
    public sealed class BeniokuDisaAktarici : DisaAktarici
    {
        public override string DosyaAdi => "BENIOKU.md";
        public override string Aciklama => "Colab'da adım adım yapılacaklar";

        public override string Olustur(EgitimYapilandirmasi y)
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            void S(string satir = "") => sb.Append(satir).Append('\n');

            S($"# {y.IsAdi} — Google Colab ile LoRA eğitimi");
            S();
            S($"Bu klasör **Model Eğitim Asistanı** tarafından {y.OlusturmaTarihi:dd.MM.yyyy HH:mm} tarihinde üretildi.");
            S("Uygulama eğitimi yalnızca simüle eder; gerçek eğitim bu dosyalarla Google Colab'ın ücretsiz GPU'sunda yapılır.");
            S();
            S("## Dosyalar");
            S();
            S("| Dosya | İçerik |");
            S("|---|---|");
            S("| `colab_egitim.ipynb` | Eğitim not defteri (ayarlar içine gömülüdür) |");
            S($"| `{JsonDisaAktarici.Dosya}` | Ayarlar (JSON). Düzenleyip notebook ile birlikte yüklerseniz bu değerler kullanılır |");
            S("| `egitim_yapilandirmasi.yaml` | Aynı ayarlar, YAML biçiminde (okumak için) |");
            S($"| `{y.VeriDosyasi}` | Veri seti ({y.OrnekSayisi} örnek) |");
            S();
            S("## Adımlar");
            S();
            S("1. <https://colab.research.google.com> adresini açın: **Dosya → Not defteri yükle** → `colab_egitim.ipynb`.");
            S("2. **Çalışma zamanı → Çalışma zamanı türünü değiştir → T4 GPU** seçin.");
            S($"3. **Çalışma zamanı → Tümünü çalıştır**. Veri dosyası istendiğinde `{y.VeriDosyasi}` dosyasını seçin.");
            S("4. Eğitim bitince loss grafiği çizilir, model ilk örnekle denenir ve LoRA adaptörü `lora_adaptoru.zip` olarak indirilir.");
            S();
            S("## Ayarlar");
            S();
            S("| Ayar | Değer |");
            S("|---|---|");
            S($"| Model | `{y.HuggingFaceId}` ({y.ParametreMilyar.ToString("0.#", c)} milyar parametre) |");
            S($"| Yöntem | {(y.QLora ? "QLoRA (temel model 4-bit)" : "LoRA")} |");
            S($"| LoRA rank / alpha / dropout | {y.Rank} / {y.Alpha} / {y.Dropout.ToString("0.##", c)} |");
            S($"| Hedef katmanlar | {string.Join(", ", y.HedefModuller)} |");
            S($"| Öğrenme oranı | {y.OgrenmeOrani.ToString("0.######", c)} |");
            S($"| Batch × gradyan birikimi | {y.BatchBoyutu} × {y.GradyanBirikimi} |");
            S($"| Epoch | {y.EpochSayisi} |");
            S($"| Maks. dizi uzunluğu | {y.MaksimumDiziUzunlugu} token |");
            S($"| Hedef GPU belleği | {y.HedefVramGb} GB |");
            S();
            S("## Veri nasıl okunur?");
            S();
            S($"- Biçim: {y.VeriFormati.ToUpperInvariant()} · görev: {y.Gorev} · dil: {y.Dil}");
            S(y.VeriModu switch
            {
                EgitimYapilandirmasi.ModSohbet =>
                    $"- Her kayıtta **{string.Join(" + ", y.GirdiAlanlari)}** modele soru olarak verilir, **{y.CiktiAlani}** yanıt olarak öğretilir.",
                EgitimYapilandirmasi.ModMesajlar =>
                    $"- Her kayıttaki **{y.MesajAlani}** alanı hazır bir mesaj listesidir (role/content).",
                _ => "- Her örnek düz metin olarak öğretilir (model metni sürdürmeyi öğrenir).",
            });
            if (y.SistemTalimati is { } talimat)
                S($"- Sistem talimatı: \"{talimat}\"");
            S();
            S($"## Öneri gerekçesi ({y.Strateji})");
            S();
            S(y.Gerekce.ReplaceLineEndings("\n"));
            return sb.ToString();
        }
    }
}
