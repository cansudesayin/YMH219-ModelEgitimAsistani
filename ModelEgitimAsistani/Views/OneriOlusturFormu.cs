using System.Diagnostics;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.OneriMotoru;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Yeni öneri penceresi (<see cref="KayitDialogu"/>'ndan türer). Kullanıcı analiz edilmiş bir veri seti, hedef GPU ve
    /// yöntemi (yapay zekâ / kural tabanlı) seçer; "Öneri Oluştur" öneriyi üretip kaydeder.
    ///
    /// Yapay zekâ yavaş olabileceği için (CPU'da ~30-60 sn) beklerken:
    ///  - "Yapay zekâ düşünüyor… 12 sn · 87 token" gibi canlı bir durum yazısı ve hareketli ilerleme çubuğu gösterilir,
    ///  - İptal düğmesi (ve pencereyi kapatmak) işlemi durdurur; hiçbir şey kaydedilmez,
    ///  - süre dolarsa servis kendiliğinden kural tabanlı yönteme geçer (kartta not olarak görünür).
    /// Pencere açılınca yapay zekânın durumu (bellekte mi, yükleniyor mu, ulaşılamıyor mu) gösterilir.
    /// </summary>
    public class OneriOlusturFormu : KayitDialogu
    {
        readonly OneriServisi _servis;
        readonly OllamaIsitici _isitici;
        readonly IReadOnlyList<VeriSeti> _veriSetleri;

        readonly ImageComboBoxEdit _veriSeti = new();
        readonly LabelControl _ozet = new();
        readonly ImageComboBoxEdit _gpu = new();
        readonly ImageComboBoxEdit _yontem = new();
        readonly LabelControl _durum = new();
        readonly SimpleButton _iptal = new() { Text = "İptal", Enabled = false };
        readonly MarqueeProgressBarControl _ilerleme = new();
        readonly System.Windows.Forms.Timer _sayac = new() { Interval = 200 };

        // Çalışırken dolu olan alanlar
        CancellationTokenSource? _iptalKaynagi;
        readonly Stopwatch _kronometre = new();
        string _asama = "";
        int _token;
        int _servisZamanAsimi;

        public OneriOlusturFormu(OneriServisi servis, OllamaIsitici isitici, IReadOnlyList<VeriSeti> analizEdilmisVeriSetleri,
                                 int? varsayilanVeriSetiId)
            : base("Yeni Öneri", genislik: 600)
        {
            _servis = servis;
            _isitici = isitici;
            _veriSetleri = analizEdilmisVeriSetleri;
            KaydetDugmesiMetni = "Öneri Oluştur";

            _veriSeti.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var v in analizEdilmisVeriSetleri)
                _veriSeti.Properties.Items.Add(new ImageComboBoxItem($"{v.Ad}  ({v.Proje?.Ad})", (object)v.Id));   // (object): simge indeksi sanılmasın
            _veriSeti.EditValue = analizEdilmisVeriSetleri.Any(v => v.Id == varsayilanVeriSetiId)
                ? varsayilanVeriSetiId
                : analizEdilmisVeriSetleri.FirstOrDefault()?.Id;
            _veriSeti.EditValueChanged += (_, _) => OzetiGoster();

            HtmlEtiket(_ozet);
            HtmlEtiket(_durum);

            _gpu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var p in GpuProfili.Tumu)
                _gpu.Properties.Items.Add(new ImageComboBoxItem(p.Ad, (object)p.VramGb));
            _gpu.EditValue = GpuProfili.ColabT4.VramGb;

            _yontem.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            // Kısa adlar: ayrıntı (model adı, geri dönüş, süre) hemen alttaki "Yapay zekâ durumu"nda yazar.
            _yontem.Properties.Items.Add(new ImageComboBoxItem("Yapay zekâ (Ollama)", OneriTercihi.YapayZeka));
            _yontem.Properties.Items.Add(new ImageComboBoxItem("Kural tabanlı", OneriTercihi.KuralTabanli));
            _yontem.EditValue = OneriTercihi.YapayZeka;
            _yontem.EditValueChanged += (_, _) =>
            {
                if (Tercih == OneriTercihi.YapayZeka) _ = _isitici.IsitAsync();   // model bellekten çıktıysa yeniden yüklensin
                DurumuGoster();
            };

            _ilerleme.Properties.Stopped = true;   // yalnızca çalışırken hareket eder
            _iptal.ImageOptions.SvgImage = Simgeler.Al("svgimages/outlook inspired/close.svg");
            _iptal.ImageOptions.SvgImageSize = new Size(16, 16);
            _iptal.Click += (_, _) => _iptalKaynagi?.Cancel();
            _sayac.Tick += (_, _) => DurumuGoster();

            AlanEkle("Veri seti", _veriSeti, zorunlu: true);
            AlanEkle("Analiz özeti", _ozet, yukseklik: 66);   // başlık + iki satır
            var gpuOgesi = AlanEkle("Hedef GPU", _gpu, zorunlu: true);
            var yontemOgesi = AlanEkle("Yöntem", _yontem, zorunlu: true, yanina: gpuOgesi);
            yontemOgesi.SizeConstraintsType = SizeConstraintsType.Custom;   // seçenek adı kesilmesin
            yontemOgesi.MinSize = new Size(200, 0);
            yontemOgesi.MaxSize = new Size(200, 0);
            var durumOgesi = AlanEkle("Yapay zekâ durumu", _durum, yukseklik: 66);
            var iptalOgesi = AlanEkle(" ", _iptal, yukseklik: 66, yanina: durumOgesi);
            iptalOgesi.MinSize = iptalOgesi.MaxSize = new Size(120, 66);   // düğme dar, durum yazısı geniş
            AlanEkle("İlerleme", _ilerleme);

            OzetiGoster();
            DurumuGoster();
        }

        OneriTercihi Tercih => _yontem.EditValue is OneriTercihi t ? t : OneriTercihi.KuralTabanli;
        bool Calisiyor => _iptalKaynagi is not null;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Isıtıcı arka plan iş parçacığından haber verir; arayüz yalnızca kendi iş parçacığında güncellenir.
            _isitici.DurumDegisti += IsiticiDurumuDegisti;
            if (Tercih == OneriTercihi.YapayZeka)
                _ = _isitici.IsitAsync();
        }

        void IsiticiDurumuDegisti(object? sender, EventArgs e)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(DurumuGoster);
        }

        // ------------------------------------------------------------------ Görünüm

        static void HtmlEtiket(LabelControl etiket)
        {
            etiket.AllowHtmlString = true;
            etiket.AutoSizeMode = LabelAutoSizeMode.None;
            etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        }

        /// <summary>Seçilen veri setinin analiz sonucunu kısaca gösterir.</summary>
        void OzetiGoster()
        {
            var v = _veriSetleri.FirstOrDefault(x => Equals(x.Id, _veriSeti.EditValue));
            _ozet.Text = v is null
                ? $"<color={GriHtml}>Veri seti seçin.</color>"
                : $"<b>{v.OrnekSayisi:N0}</b> örnek · <b>{v.GorevTuru.GorunenAd()}</b> · {Html(v.Dil)} · " +
                  $"ortalama ~{v.OrtalamaTokenSayisi:N0}, en uzun ~{v.MaksimumTokenSayisi:N0} token<br>" +
                  $"<color={GriHtml}>{Html(v.DosyaAdi)} · analiz: {v.AnalizTarihi:g}</color>";
        }

        /// <summary>Durum yazısı: çalışırken canlı sayaç, beklerken yapay zekânın hazırlık durumu.</summary>
        void DurumuGoster()
        {
            if (IsDisposed) return;
            if (Calisiyor)
            {
                var sn = _kronometre.Elapsed.TotalSeconds;
                _durum.Text =
                    $"<b><color={RenkHtml(TemaRenkleri.Vurgu)}>{Html(_asama)}</color></b>  {sn:0} sn" +
                    (_token > 0 ? $" · {_token} token" : "") + "<br>" +
                    $"<color={GriHtml}>En fazla {_servisZamanAsimi} sn beklenir; süre dolarsa kural tabanlı yönteme geçilir.</color>";
                return;
            }

            if (Tercih == OneriTercihi.KuralTabanli)
            {
                _durum.Text = $"<color={GriHtml}>Kural tabanlı öneri anında hesaplanır; yapay zekâ kullanılmaz.</color>";
                return;
            }

            var (renk, ek) = _isitici.Durum switch
            {
                IsinmaDurumu.Hazir => (TemaRenkleri.Yesil, "Öneri birkaç on saniye sürebilir."),
                IsinmaDurumu.Kontrol or IsinmaDurumu.Yukleniyor or IsinmaDurumu.Baslamadi =>
                    (TemaRenkleri.Turuncu, "Şimdi başlatırsanız yükleme bitince düşünmeye başlar."),
                _ => (TemaRenkleri.Turuncu, "Öneri kural tabanlı yöntemle yapılacak."),
            };
            _durum.Text = $"<color={RenkHtml(renk)}>●</color> {Html(_isitici.Aciklama)}<br><color={GriHtml}>{ek}</color>";
        }

        // ------------------------------------------------------------------ Kaydet

        protected override async Task KaydetAsync()
        {
            var veriSetiId = _veriSeti.EditValue is int id ? id : 0;
            var gpu = GpuProfili.Bul(_gpu.EditValue is int gb ? gb : GpuProfili.ColabT4.VramGb);
            var tercih = Tercih;

            _iptalKaynagi = new CancellationTokenSource();
            _servisZamanAsimi = _servis.YapayZekaZamanAsimiSaniye;
            _asama = tercih == OneriTercihi.YapayZeka ? "Hazırlanıyor…" : "Hesaplanıyor…";
            _token = 0;
            _kronometre.Restart();
            ArayuzuKilitle(true);
            try
            {
                // Progress<T>: servis arka planda Report çağırsa da bu lambda arayüz iş parçacığında çalışır.
                var ilerleme = new Progress<OneriIlerlemesi>(i => { _asama = i.Asama; _token = i.UretilenToken; DurumuGoster(); });
                var oneri = await _servis.OlusturAsync(veriSetiId, gpu, tercih, ilerleme, _iptalKaynagi.Token);
                KaydedilenId = oneri.Id;
            }
            catch (OperationCanceledException)
            {
                throw new IsKuraliException("Öneri iptal edildi; kayıt yapılmadı. Yeniden denemek için \"Öneri Oluştur\"a tıklayın.");
            }
            finally
            {
                _kronometre.Stop();
                _iptalKaynagi.Dispose();
                _iptalKaynagi = null;
                if (!IsDisposed)
                {
                    ArayuzuKilitle(false);
                    DurumuGoster();
                }
            }
        }

        void ArayuzuKilitle(bool kilitli)
        {
            _veriSeti.Enabled = _gpu.Enabled = _yontem.Enabled = !kilitli;
            _iptal.Enabled = kilitli;
            _ilerleme.Properties.Stopped = !kilitli;
            if (kilitli) _sayac.Start(); else _sayac.Stop();
        }

        /// <summary>Çalışırken "Vazgeç" ya da X: pencere kapanmaz, işlem iptal edilir (kayıt yapılmaz).</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (Calisiyor && DialogResult != DialogResult.OK)
            {
                _iptalKaynagi!.Cancel();
                e.Cancel = true;
                DialogResult = DialogResult.None;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _isitici.DurumDegisti -= IsiticiDurumuDegisti;   // tek örnek ısıtıcı bu pencereyi bellekte tutmasın
                _sayac.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
