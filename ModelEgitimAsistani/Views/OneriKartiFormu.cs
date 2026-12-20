using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Bir önerinin ayrıntı penceresi (salt okunur):
    ///  - üstte BÜYÜK kart: önerilen model, hangi stratejinin ürettiği ("Ollama" / "Kural tabanlı" etiketi),
    ///    model bilgisi, yöntem ve tahmini bellek,
    ///  - strateji notu (ör. "Ollama'ya ulaşılamadı; kural tabanlı öneriye geçildi"),
    ///  - LoRA ayarları küçük kartlarda,
    ///  - gerekçe.
    /// Yeni öneri oluşturulunca ve listede "Öneri Kartı" düğmesiyle aynı pencere açılır.
    /// </summary>
    public class OneriKartiFormu : XtraForm
    {
        const int MantiksalGenislik = 700;
        readonly LayoutControl _yerlesim = new();

        public OneriKartiFormu(Oneri oneri)
        {
            var model = oneri.QwenModel ?? throw new ArgumentException("Önerinin modeli yüklenmemiş.", nameof(oneri));
            var veriSeti = oneri.VeriSeti;
            var ayar = oneri.Ayarlar;
            var gpu = GpuProfili.Bul(oneri.HedefVramGb);

            Text = $"Öneri — {veriSeti?.Ad}";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(LogicalToDeviceUnits(MantiksalGenislik), LogicalToDeviceUnits(600));   // OnLoad'da içeriğe göre düzeltilir

            _yerlesim.Dock = DockStyle.Fill;
            _yerlesim.AutoScroll = false;
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = Stil.FormKenari;
            Controls.Add(_yerlesim);

            // ---- Üst satır: hangi veri seti için, ne zaman
            var ust = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"<color={GriHtml}>Veri seti: <b>{Html(veriSeti?.Ad)}</b>" +
                       (veriSeti?.Proje is { } proje ? $" · Proje: {Html(proje.Ad)}" : "") +
                       $" · {oneri.OlusturmaTarihi:g}</color>",
            };
            _yerlesim.AddItem(string.Empty, ust).SabitYukseklik(24);

            // ---- BÜYÜK KART: önerilen model + strateji etiketi
            var vramMetni = ayar.QLoraKullan
                ? $"QLoRA (4-bit) · tahmini bellek ~{model.TahminiQLoraVramGb:0.#} GB"
                : $"LoRA · tahmini bellek ~{model.TahminiLoraVramGb:0.#} GB";
            var kart = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Padding = new Padding(LogicalToDeviceUnits(16)),
                Text = $"<color={GriHtml}>ÖNERİLEN MODEL</color>     {RozetHtml(TemaRenkleri.StratejiRozeti(oneri))}" +
                       (oneri.YanitSuresiMs is int ms ? $"  <color={GriHtml}>yanıt süresi {ms / 1000.0:0.#} sn</color>" : "") + "<br>" +
                       $"<size=+12><b><color={RenkHtml(TemaRenkleri.Vurgu)}>{Html(model.Ad)}</color></b></size><br>" +
                       $"{model.ParametreMilyar:0.#} milyar parametre · {model.BaglamUzunlugu:N0} token bağlam · " +
                       $"{model.Uzmanlik.GorunenAd()} · {Html(model.Lisans)}<br>" +
                       $"<b>{vramMetni}</b> <color={GriHtml}>· hedef GPU: {Html(gpu.Ad)}</color>",
            };
            kart.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            kart.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _yerlesim.AddItem(string.Empty, kart).SabitYukseklik(140);

            // ---- Tahmini eğitim süresi (KABA tahmin; nasıl hesaplandığı satırın ipucunda)
            _yerlesim.AddItem(string.Empty, SureSatiri(oneri, model, ayar, gpu)).SabitYukseklik(30);

            // ---- Strateji notu ve elle düzenleme notu (varsa): kullanıcı neyin neden olduğunu açıkça görsün
            var notlar = new List<string>();
            if (!string.IsNullOrWhiteSpace(oneri.StratejiNotu))
                notlar.Add(Html(oneri.StratejiNotu));
            if (oneri.AyarlarDuzenlenmeTarihi is DateTime d)
                notlar.Add($"LoRA ayarları {d:g} tarihinde elle değiştirildi; aşağıdaki gerekçe ilk öneriye aittir.");
            if (notlar.Count > 0)
            {
                var not = new LabelControl
                {
                    AllowHtmlString = true,
                    AutoSizeMode = LabelAutoSizeMode.None,
                    Text = $"<color={RenkHtml(TemaRenkleri.Turuncu)}><b>Not:</b> {string.Join("<br>", notlar)}</color>",
                };
                not.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                _yerlesim.AddItem(string.Empty, not).SabitYukseklik(notlar.Count == 1 ? 40 : 58);
            }

            // ---- LoRA ayarları: 2 satır × 3 kart. Her kartta ⓘ: üzerine gelince ayarın sade Türkçe açıklaması (LoraAciklamalari).
            var izgara = KartIzgarasi(this, 3,
            [
                KartOlustur($"r={ayar.Rank} · α={ayar.Alpha}", "LoRA rank · alpha", [LoraAciklamalari.Rank, LoraAciklamalari.Alpha], buyutme: 3),
                KartOlustur($"{ayar.OgrenmeOrani:0.######}", "öğrenme oranı", [LoraAciklamalari.OgrenmeOrani], buyutme: 3),
                KartOlustur($"{ayar.EpochSayisi}", "epoch", [LoraAciklamalari.Epoch], buyutme: 3),
                KartOlustur($"{ayar.BatchBoyutu} × {ayar.GradyanBirikimi}", $"batch × birikim (etkin {ayar.EtkinBatchBoyutu})",
                    [LoraAciklamalari.Batch], buyutme: 3),
                KartOlustur($"{ayar.MaksimumDiziUzunlugu:N0}", "maks. dizi uzunluğu (token)", [LoraAciklamalari.DiziUzunlugu], buyutme: 3),
                KartOlustur($"{ayar.Dropout:0.##}", "dropout", [LoraAciklamalari.Dropout], buyutme: 3),
            ]);
            var izgaraOgesi = _yerlesim.AddItem("LoRA ayarları (ⓘ: açıklama için kartın üzerine gelin)", izgara);
            izgaraOgesi.TextLocation = Locations.Top;
            izgaraOgesi.SabitYukseklik(160);

            var katmanlar = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"<color={GriHtml}>Hedef katmanlar: {Html(ayar.HedefModuller.Replace(",", ", "))}</color>",
            };
            katmanlar.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _yerlesim.AddItem(string.Empty, katmanlar).SabitYukseklik(24);

            // ---- Gerekçe
            var gerekce = new MemoEdit { Text = oneri.Gerekce.ReplaceLineEndings(Environment.NewLine) };
            gerekce.Properties.ReadOnly = true;
            gerekce.Properties.ScrollBars = ScrollBars.Vertical;
            gerekce.Properties.WordWrap = true;
            var gerekceOgesi = _yerlesim.AddItem("Gerekçe", gerekce);
            gerekceOgesi.TextLocation = Locations.Top;
            gerekceOgesi.SabitYukseklik(200);

            // ---- Kapat
            var kapat = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.OK };
            var bosluk = new EmptySpaceItem();
            _yerlesim.Root.AddItem(bosluk);
            var kapatOgesi = new LayoutControlItem { Control = kapat, TextVisible = false };
            _yerlesim.Root.AddItem(kapatOgesi, bosluk, DevExpress.XtraLayout.Utils.InsertType.Right);
            kapatOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            kapatOgesi.MinSize = kapatOgesi.MaxSize = new Size(120, 36);
            AcceptButton = CancelButton = kapat;
            ActiveControl = kapat;
        }

        /// <summary>
        /// "Hedef GPU'da tahmini eğitim süresi: ~X dk" satırı. Hesap <see cref="EgitimSuresiTahmini"/>'nde (saf sınıf);
        /// burada yalnızca gösterilir. Tahmin olduğu metinde AÇIKÇA yazar; ayrıntı (formül ve girdiler) ipucundadır.
        /// </summary>
        LabelControl SureSatiri(Oneri oneri, QwenModel model, LoraAyarlari ayar, GpuProfili gpu)
        {
            var tahmin = EgitimSuresiTahmini.Hesapla(oneri.VeriSeti?.OrnekSayisi, oneri.VeriSeti?.OrtalamaTokenSayisi,
                ayar.MaksimumDiziUzunlugu, ayar.EpochSayisi, model.ParametreMilyar, ayar.QLoraKullan, gpu.VramGb);
            var satir = new LabelControl { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None };
            satir.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            if (tahmin is null)
            {
                satir.Text = $"⏱ Hedef GPU'da tahmini eğitim süresi: <color={GriHtml}>hesaplanamadı (veri seti analiz bilgisi yok)</color>";
                return satir;
            }
            satir.Text = $"⏱ Hedef GPU'da tahmini eğitim süresi: <b>{tahmin.SureMetni}</b>  " +
                         $"<color={GriHtml}>(kaba tahmin; model indirme ve yükleme hariç) <color={RenkHtml(TemaRenkleri.Vurgu)}>ⓘ</color></color>";
            var tip = new SuperToolTip { MaxWidth = LogicalToDeviceUnits(360) };
            tip.Items.AddTitle("Bu süre nasıl tahmin edildi?");
            tip.Items.Add(
                $"{oneri.VeriSeti!.OrnekSayisi:N0} örnek × ~{tahmin.OrnekBasinaToken:N0} token × {ayar.EpochSayisi} epoch = ~{tahmin.ToplamToken:N0} token " +
                (tahmin.OrnekBasinaToken >= ayar.MaksimumDiziUzunlugu
                    ? "(örnekler maksimum dizi uzunluğunda kesilir).\n"
                    : $"(ortalama ~{oneri.VeriSeti.OrtalamaTokenSayisi:N0} token + sohbet şablonu payı).\n") +
                $"Model {model.ParametreMilyar:0.#} milyar parametre; işlem ≈ 6 × parametre × token.\n" +
                $"{gpu.Ad}: eğitimde ~{tahmin.GpuTflops:0} TFLOPS varsayıldı" + (ayar.QLoraKullan ? "; QLoRA ~%40 daha yavaş." : ".") + "\n" +
                "Gerçek süre; GPU'nun yoğunluğuna, kütüphane sürümüne ve ayarlara göre birkaç kat değişebilir.");
            satir.SuperTip = tip;
            satir.Cursor = Cursors.Help;
            return satir;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FormBoyutlandirma.Uygula(this, _yerlesim, MantiksalGenislik);
        }
    }
}
