using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>
    /// Google Colab not defteri (.ipynb) üretir. Hücreler: kurulum → ayarlar → veri → model + LoRA → eğitim →
    /// loss grafiği → deneme → adaptörü indirme.
    ///
    /// Tasarım kararları:
    ///  - Ayarlar notebook'a GÖMÜLÜR (yalnızca notebook + veri dosyası yüklense de çalışır); klasörde
    ///    egitim_yapilandirmasi.json da yüklenmişse onun (düzenlenmiş) değerleri kullanılır.
    ///  - Sürümden sürüme değişen üst düzey sarmalayıcılar (TRL SFTTrainer parametreleri) yerine kararlı
    ///    transformers <c>Trainer</c> + peft kullanılır.
    ///  - Python kodu sabittir; yalnızca ayarlar değişir. Kod, uygulamadaki analizciyle aynı kurallarla veriyi okur
    ///    (CSV başlıklı, JSON/JSONL, düz metinde boş satırla ayrılmış paragraflar; UTF-8 olmazsa Türkçe Windows kodlaması).
    /// </summary>
    public sealed class NotebookDisaAktarici : DisaAktarici
    {
        public override string DosyaAdi => "colab_egitim.ipynb";
        public override string Aciklama => "Google Colab not defteri (eğitim kodu)";

        public override string Olustur(EgitimYapilandirmasi y)
        {
            var c = CultureInfo.InvariantCulture;
            var hucreler = new JsonArray
            {
                Markdown($"""
                    # {y.IsAdi} — LoRA ince ayarı (Google Colab)

                    Bu not defteri **Model Eğitim Asistanı** tarafından {y.OlusturmaTarihi:dd.MM.yyyy HH:mm} tarihinde üretildi.

                    - **Model:** `{y.HuggingFaceId}` ({y.ParametreMilyar.ToString("0.#", c)} milyar parametre)
                    - **Yöntem:** {(y.QLora ? "QLoRA (temel model 4-bit)" : "LoRA")} · r={y.Rank}, alpha={y.Alpha} · {y.EpochSayisi} epoch
                    - **Veri:** `{y.VeriDosyasi}` — {y.OrnekSayisi} örnek, {y.Gorev}, {y.Dil}

                    **Başlamadan önce:** *Çalışma zamanı → Çalışma zamanı türünü değiştir →* **T4 GPU** seçin,
                    sonra *Çalışma zamanı →* **Tümünü çalıştır**. Veri dosyası istendiğinde `{y.VeriDosyasi}` dosyasını seçin.
                    """),
                Kod("""
                    # 1) Gerekli kütüphaneler (birkaç dakika sürebilir)
                    !pip install -q -U transformers peft datasets accelerate bitsandbytes
                    """),
                Kod($$"""
                    # 2) Uygulamanın önerdiği ayarlar
                    import json, os

                    cfg = json.loads({{JsonSerializer.Serialize(JsonDisaAktarici.JsonMetni(y))}})
                    if os.path.exists("{{JsonDisaAktarici.Dosya}}"):
                        # Ayarları düzenleyip dosyayı da yüklediyseniz onun değerleri kullanılır.
                        with open("{{JsonDisaAktarici.Dosya}}", encoding="utf-8") as f:
                            cfg = json.load(f)
                        print("Ayarlar {{JsonDisaAktarici.Dosya}} dosyasından okundu.")
                    m, l, e, v = cfg["model"], cfg["lora"], cfg["egitim"], cfg["veri"]
                    print(f"Model: {m['huggingface_id']} | LoRA r={l['r']} alpha={l['alpha']} | "
                          f"epoch={e['epoch']} | öğrenme oranı={e['ogrenme_orani']} | QLoRA={e['qlora_4bit']}")
                    """),
                Kod(VeriHucresi),
                Kod(ModelHucresi),
                Kod(EgitimHucresi),
                Kod(GrafikHucresi),
                Kod(DenemeHucresi),
                Kod(KaydetHucresi),
            };

            var notDefteri = new JsonObject
            {
                ["nbformat"] = 4,
                ["nbformat_minor"] = 0,
                ["metadata"] = new JsonObject
                {
                    ["colab"] = new JsonObject { ["provenance"] = new JsonArray(), ["name"] = DosyaAdi },
                    ["kernelspec"] = new JsonObject { ["name"] = "python3", ["display_name"] = "Python 3" },
                    ["language_info"] = new JsonObject { ["name"] = "python" },
                    ["accelerator"] = "GPU",   // Colab açılışta GPU'lu çalışma zamanı önerir
                },
                ["cells"] = hucreler,
            };
            return notDefteri.ToJsonString(new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            }) + "\n";
        }

        // ------------------------------------------------------------ hücre yardımcıları

        static JsonObject Markdown(string metin) => new()
        {
            ["cell_type"] = "markdown",
            ["metadata"] = new JsonObject(),
            ["source"] = Satirlar(metin),
        };

        static JsonObject Kod(string kod) => new()
        {
            ["cell_type"] = "code",
            ["metadata"] = new JsonObject(),
            ["execution_count"] = null,
            ["outputs"] = new JsonArray(),
            ["source"] = Satirlar(kod),
        };

        /// <summary>
        /// .ipynb biçimi: kaynak, her biri "\n" ile biten satırlar listesidir (sonuncusu hariç). Bu C# dosyası CRLF
        /// satır sonlu olduğundan ham metindeki "\r" atılır (Python kodunda yalnızca "\n" olmalı).
        /// </summary>
        static JsonArray Satirlar(string metin)
        {
            var satirlar = metin.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
            var dizi = new JsonArray();
            for (var i = 0; i < satirlar.Length; i++)
                dizi.Add(i < satirlar.Length - 1 ? satirlar[i] + "\n" : satirlar[i]);
            return dizi;
        }

        // ------------------------------------------------------------ sabit Python hücreleri

        const string VeriHucresi = """
            # 3) Veri dosyasını yükle ve eğitim örneklerine çevir
            import csv, io, re

            if not os.path.exists(v["dosya"]):
                from google.colab import files
                print(f"Lütfen veri dosyasını seçin: {v['dosya']}")
                files.upload()
            if not os.path.exists(v["dosya"]):
                raise FileNotFoundError(f"{v['dosya']} bulunamadı. Dosyayı yükleyip bu hücreyi yeniden çalıştırın.")

            def metni_oku(yol):
                try:
                    with open(yol, encoding="utf-8-sig") as f:
                        return f.read()
                except UnicodeDecodeError:
                    with open(yol, encoding="cp1254") as f:   # Türkçe Windows kodlaması
                        return f.read()

            def kayitlari_oku():
                metin = metni_oku(v["dosya"]).replace("\r\n", "\n")
                if v["format"] == "csv":
                    return list(csv.DictReader(io.StringIO(metin, newline="")))
                if v["format"] == "json":
                    try:
                        veri = json.loads(metin)
                    except json.JSONDecodeError:            # JSONL: her satır bir kayıt
                        veri = [json.loads(s) for s in metin.splitlines() if s.strip()]
                    if isinstance(veri, dict):              # {"data": [...]} gibi sarmalanmış liste
                        veri = next((d for d in veri.values() if isinstance(d, list)), [veri])
                    return [k if isinstance(k, dict) else {"metin": str(k)} for k in veri]
                # Düz metin: boş satırla ayrılan her paragraf bir örnek; boş satır yoksa her satır bir örnek.
                if re.search(r"\n\s*\n", metin):
                    bloklar = re.split(r"\n\s*\n", metin)
                else:
                    bloklar = metin.split("\n")
                return [{"metin": b.strip()} for b in bloklar if b.strip()]

            ROLLER = {"user": "user", "human": "user", "assistant": "assistant", "gpt": "assistant",
                      "bot": "assistant", "system": "system"}

            def ornege_cevir(k):
                # Sohbet verisi -> mesaj listesi (system / user / assistant); düz metin -> metin.
                if v["mod"] == "mesajlar":
                    return [{"role": ROLLER.get(str(x.get("role", x.get("from", "user"))).lower(), "user"),
                             "content": str(x.get("content", x.get("value", "")))} for x in k[v["mesaj_alani"]]]
                girdi = "\n".join(str(k[a]) for a in v["girdi_alanlari"] if k.get(a) not in (None, ""))
                if v["mod"] == "metin":
                    return girdi
                mesajlar = [{"role": "system", "content": v["sistem_talimati"]}] if v.get("sistem_talimati") else []
                return mesajlar + [{"role": "user", "content": girdi},
                                   {"role": "assistant", "content": str(k.get(v["cikti_alani"], ""))}]

            ornekler = [ornege_cevir(k) for k in kayitlari_oku()]
            ornekler = [o for o in ornekler if o]
            print(f"{len(ornekler)} örnek hazır. İlk örnek:")
            print(json.dumps(ornekler[0], ensure_ascii=False, indent=2)[:800])
            """;

        const string ModelHucresi = """
            # 4) Modeli yükle ve LoRA katmanlarını ekle
            import torch
            from transformers import AutoTokenizer, AutoModelForCausalLM, BitsAndBytesConfig
            from peft import LoraConfig, get_peft_model, prepare_model_for_kbit_training

            if not torch.cuda.is_available():
                raise RuntimeError("GPU bulunamadı. Çalışma zamanı -> Çalışma zamanı türünü değiştir -> T4 GPU seçin.")
            bf16 = torch.cuda.is_bf16_supported()            # T4: hayır (fp16 kullanılır); L4 / A100: evet
            tur = torch.bfloat16 if bf16 else torch.float16

            tokenizer = AutoTokenizer.from_pretrained(m["huggingface_id"])
            if tokenizer.pad_token is None:
                tokenizer.pad_token = tokenizer.eos_token

            nicemleme = None
            if e["qlora_4bit"]:   # QLoRA: temel model 4-bit yüklenir, bellek yaklaşık 4 kat azalır
                nicemleme = BitsAndBytesConfig(load_in_4bit=True, bnb_4bit_quant_type="nf4",
                                               bnb_4bit_compute_dtype=tur, bnb_4bit_use_double_quant=True)
            model = AutoModelForCausalLM.from_pretrained(m["huggingface_id"], torch_dtype=tur,
                                                         quantization_config=nicemleme, device_map="auto")
            model.config.use_cache = False
            if nicemleme is not None:
                model = prepare_model_for_kbit_training(model)   # gradient checkpointing'i de açar
            else:
                model.gradient_checkpointing_enable()
                model.enable_input_require_grads()

            model = get_peft_model(model, LoraConfig(r=l["r"], lora_alpha=l["alpha"], lora_dropout=l["dropout"],
                                                     target_modules=l["hedef_moduller"], bias="none",
                                                     task_type="CAUSAL_LM"))
            # Yalnızca LoRA ağırlıkları eğitilir; karışık duyarlıklı eğitimde bunlar fp32 tutulmalı.
            for p in model.parameters():
                if p.requires_grad:
                    p.data = p.data.float()
            model.print_trainable_parameters()
            """;

        const string EgitimHucresi = """
            # 5) Eğit
            from datasets import Dataset
            from transformers import Trainer, TrainingArguments, DataCollatorForLanguageModeling

            def metne_cevir(o):
                if isinstance(o, str):
                    return o + tokenizer.eos_token
                return tokenizer.apply_chat_template(o, tokenize=False)

            veri = Dataset.from_dict({"text": [metne_cevir(o) for o in ornekler]})
            veri = veri.map(lambda b: tokenizer(b["text"], truncation=True, max_length=e["maks_dizi_uzunlugu"]),
                            batched=True, remove_columns=["text"])

            ayarlar = TrainingArguments(
                output_dir="cikti",
                num_train_epochs=e["epoch"],
                per_device_train_batch_size=e["batch_boyutu"],
                gradient_accumulation_steps=e["gradyan_birikimi"],
                learning_rate=e["ogrenme_orani"],
                lr_scheduler_type="cosine",
                logging_steps=1,
                save_strategy="no",
                fp16=not bf16,
                bf16=bf16,
                optim="paged_adamw_8bit" if e["qlora_4bit"] else "adamw_torch",
                report_to="none",
            )
            trainer = Trainer(model=model, args=ayarlar, train_dataset=veri,
                              data_collator=DataCollatorForLanguageModeling(tokenizer, mlm=False))
            trainer.train()
            """;

        const string GrafikHucresi = """
            # 6) Loss grafiği (uygulamadaki eğitim ekranıyla aynı eksenler)
            import matplotlib.pyplot as plt

            noktalar = [(x["epoch"], x["loss"]) for x in trainer.state.log_history if "loss" in x]
            plt.figure(figsize=(8, 4))
            plt.plot([n[0] for n in noktalar], [n[1] for n in noktalar])
            plt.xlabel("Epoch")
            plt.ylabel("Loss")
            plt.title(cfg["is_adi"] + " - eğitim kaybı")
            plt.grid(alpha=0.3)
            plt.show()
            print(f"Loss: {noktalar[0][1]:.3f} -> {noktalar[-1][1]:.3f}")
            """;

        const string DenemeHucresi = """
            # 7) Eğitilen modeli ilk örneğin girdisiyle dene
            model.eval()
            ilk = ornekler[0]
            if isinstance(ilk, str):
                istem = ilk[:200]
            else:
                soru = ilk[:-1] if ilk and ilk[-1]["role"] == "assistant" else ilk
                istem = tokenizer.apply_chat_template(soru, tokenize=False, add_generation_prompt=True)
            girdi = tokenizer(istem, return_tensors="pt", add_special_tokens=False).to(model.device)
            with torch.no_grad():
                cikti = model.generate(**girdi, max_new_tokens=128, do_sample=False, pad_token_id=tokenizer.pad_token_id)
            print(tokenizer.decode(cikti[0][girdi["input_ids"].shape[1]:], skip_special_tokens=True))
            """;

        const string KaydetHucresi = """
            # 8) LoRA adaptörünü kaydet ve indir (yalnızca eğitilen küçük ağırlıklar; temel model indirilmez)
            import shutil
            from google.colab import files

            model.save_pretrained("lora_adaptoru")
            tokenizer.save_pretrained("lora_adaptoru")
            with open("lora_adaptoru/egitim_yapilandirmasi.json", "w", encoding="utf-8") as f:
                json.dump(cfg, f, ensure_ascii=False, indent=2)
            shutil.make_archive("lora_adaptoru", "zip", "lora_adaptoru")
            files.download("lora_adaptoru.zip")
            """;
    }
}
