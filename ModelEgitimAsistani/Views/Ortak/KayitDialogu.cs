using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Ekle / düzenle pencerelerinin SOYUT taban sınıfı. Ortak işi burada bir kez yazılır:
    ///  - alanların LayoutControl ile hizalanması,
    ///  - zorunlu alanlarda uyarı simgesi,
    ///  - Kaydet / Vazgeç düğmeleri ve hata mesajı alanı,
    ///  - kayıt sırasında hata yönetimi (try/catch).
    ///
    /// TEMPLATE METHOD deseni: kayıt akışının iskeleti burada sabittir; yalnızca "ne kaydedilecek"
    /// adımı (<see cref="KaydetAsync"/>) alt sınıfa bırakılır.
    /// Alt sınıf: yapıcıda <see cref="AlanEkle"/> ile alanları ekler, <see cref="KaydetAsync"/>'i yazar.
    /// </summary>
    public abstract class KayitDialogu : XtraForm
    {
        readonly LayoutControl _yerlesim = new();
        readonly LabelControl _hataEtiketi = new();
        readonly SimpleButton _kaydetDugmesi = new();
        readonly SimpleButton _vazgecDugmesi = new();
        readonly ZorunluAlanKontrolu _zorunlu;
        readonly int _mantiksalGenislik;

        /// <summary>Alan adı (başlık) → kontrol. Doğrulama hatasında doğru kutuyu işaretlemek için.</summary>
        readonly Dictionary<string, Control> _alanlar = new();

        /// <summary>
        /// Yeni kayıt eklendiyse veritabanının verdiği Id. Alt sınıf <see cref="KaydetAsync"/> içinde atar;
        /// liste ekranı yenilenince bu kayıt seçili gelir. (Hidden: form tasarımcısı bu değeri koda yazmasın.)
        /// </summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int? KaydedilenId { get; protected set; }

        /// <summary>Kaydet düğmesinin metni (ör. "Öneri Oluştur"). Varsayılan: "Kaydet".</summary>
        protected string KaydetDugmesiMetni { get; set; } = "Kaydet";

        /// <param name="genislik">%100 ekran ölçeğindeki genişlik; geçerli ölçeğe göre büyütülür. Yükseklik içeriğe göre hesaplanır.</param>
        protected KayitDialogu(string baslik, int genislik = 480)
        {
            _mantiksalGenislik = genislik;
            _zorunlu = new ZorunluAlanKontrolu(this);
            Text = baslik;
            ClientSize = new Size(LogicalToDeviceUnits(genislik), LogicalToDeviceUnits(400));   // OnLoad'da içeriğe göre düzeltilir
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AcceptButton = _kaydetDugmesi;
            CancelButton = _vazgecDugmesi;

            _yerlesim.Dock = DockStyle.Fill;
            _yerlesim.AutoScroll = false;   // kaydırma çubuğu çıkmasın; pencere içeriğe göre boyutlanır
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = Stil.FormKenari;
            Controls.Add(_yerlesim);
        }

        /// <summary>
        /// Tek bir alt sınıf adımı: formdaki verileri nesneye aktarıp repository ile kaydeder.
        /// Doğrulama hatasında <see cref="DogrulamaException"/> fırlatılması yeterlidir; taban sınıf yakalayıp gösterir.
        /// </summary>
        protected abstract Task KaydetAsync();

        /// <summary>
        /// Forma etiketli bir alan ekler. <paramref name="alanAdi"/> etiket olarak görünür ve
        /// <see cref="DogrulamaException.AlanAdi"/> ile eşleşirse hata bu kutuda işaretlenir.
        /// <paramref name="zorunlu"/> ise boş bırakılınca uyarı simgesi gösterilir.
        /// </summary>
        /// <param name="yanina">Verilirse alan, o alanın SAĞINA (aynı satıra) eklenir; uzun formları kısaltır.</param>
        protected LayoutControlItem AlanEkle(string alanAdi, Control kontrol, bool zorunlu = false, int? yukseklik = null,
                                             LayoutControlItem? yanina = null)
        {
            var baslik = zorunlu ? $"{alanAdi} *" : alanAdi;
            LayoutControlItem oge;
            if (yanina is null)
            {
                oge = _yerlesim.AddItem(baslik, kontrol);
            }
            else
            {
                oge = new LayoutControlItem { Control = kontrol, Text = baslik };
                _yerlesim.Root.AddItem(oge, yanina, DevExpress.XtraLayout.Utils.InsertType.Right);
            }
            oge.TextLocation = Locations.Top;
            oge.TextVisible = true;   // DevExpress onay kutularının etiketini kendiliğinden gizler; her zaman göster
            if (yukseklik is not null)
            {
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(40, yukseklik.Value);
                oge.MaxSize = new Size(0, yukseklik.Value);
            }
            _alanlar[alanAdi] = kontrol;

            if (zorunlu)
                _zorunlu.Ekle(kontrol, $"{alanAdi} boş bırakılamaz.");
            return oge;
        }

        /// <summary>
        /// <see cref="DogrulamaException.AlanAdi"/> ile formdaki başlık farklıysa (ör. servis "Şifre" der,
        /// formda "Yeni şifre" yazar) hatanın hangi kutuda işaretleneceğini elle eşler.
        /// </summary>
        protected void HataAlaniEsle(string alanAdi, Control kontrol) => _alanlar[alanAdi] = kontrol;

        /// <summary>Alanın altına küçük gri bir ipucu yazısı ekler.</summary>
        protected void IpucuEkle(string metin)
        {
            var etiket = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
            etiket.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
            etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            var oge = _yerlesim.AddItem(string.Empty, etiket);
            oge.TextVisible = false;
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(40, 34);
            oge.MaxSize = new Size(0, 34);
        }

        // Alt sınıf alanlarını yapıcıda ekler; altbilgi (hata etiketi + düğmeler) pencere açılırken sona eklenir.
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.None;
            _hataEtiketi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            _hataEtiketi.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
            var hataOgesi = _yerlesim.AddItem(string.Empty, _hataEtiketi);
            hataOgesi.TextVisible = false;
            hataOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            hataOgesi.MinSize = new Size(40, 44);
            hataOgesi.MaxSize = new Size(0, 44);

            _kaydetDugmesi.Text = KaydetDugmesiMetni;
            _kaydetDugmesi.ImageOptions.SvgImage = Simgeler.Al("svgimages/outlook inspired/save.svg");
            _kaydetDugmesi.ImageOptions.SvgImageSize = new Size(18, 18);
            _kaydetDugmesi.Click += KaydetDugmesi_Click;
            Stil.BirincilDugme(_kaydetDugmesi);   // asıl eylem vurgu renginde

            _vazgecDugmesi.Text = "Vazgeç";
            _vazgecDugmesi.DialogResult = DialogResult.Cancel;

            var kaydetOgesi = _yerlesim.AddItem(string.Empty, _kaydetDugmesi);
            kaydetOgesi.TextVisible = false;
            kaydetOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            kaydetOgesi.MinSize = new Size(40, 36);
            kaydetOgesi.MaxSize = new Size(0, 36);
            var vazgecOgesi = new LayoutControlItem { Control = _vazgecDugmesi, TextVisible = false };
            _yerlesim.Root.AddItem(vazgecOgesi, kaydetOgesi, DevExpress.XtraLayout.Utils.InsertType.Right);
            vazgecOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            vazgecOgesi.MinSize = new Size(40, 36);
            vazgecOgesi.MaxSize = new Size(0, 36);

            // Tüm alanlar ve altbilgi eklendi: pencereyi içeriğin istediği boyuta getir.
            FormBoyutlandirma.Uygula(this, _yerlesim, _mantiksalGenislik);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Yerleşim ilk çizimden sonra kesinleşir; gerekirse bir kez daha düzelt ve ortala.
            if (FormBoyutlandirma.Uygula(this, _yerlesim, _mantiksalGenislik) && Owner is not null)
                CenterToParent();
        }

        async void KaydetDugmesi_Click(object? sender, EventArgs e)
        {
            HataTemizle();
            if (!_zorunlu.Dogrula())
            {
                HataGoster("Lütfen * ile işaretli zorunlu alanları doldurun.");
                return;   // boş alanların yanında uyarı simgesi görünüyor
            }

            Mesgul(true);
            try
            {
                await KaydetAsync();
                DialogResult = DialogResult.OK;
            }
            catch (DogrulamaException ex)
            {
                // Hatalı alanın yanında simge göster, imleci oraya götür.
                if (ex.AlanAdi is not null && _alanlar.TryGetValue(ex.AlanAdi, out var kontrol))
                {
                    _zorunlu.HataGoster(kontrol, ex.Message);
                    kontrol.Focus();
                }
                HataGoster(ex.Message);
            }
            catch (Exception ex) when (ex is VeriErisimException or DurumGecisiException or IsKuraliException)
            {
                HataGoster(ex.Message);
            }
            catch (OperationCanceledException)
            {
                HataGoster("İşlem iptal edildi; kayıt yapılmadı.");
            }
            catch (Exception ex)
            {
                HataGoster($"Beklenmeyen bir hata oluştu: {ex.Message}");
            }
            finally
            {
                if (!IsDisposed)
                    Mesgul(false);
            }
        }

        void HataGoster(string mesaj)
        {
            if (!IsDisposed)   // uzun süren kayıt sırasında pencere kapatılmış olabilir
                _hataEtiketi.Text = mesaj;
        }

        void HataTemizle()
        {
            _hataEtiketi.Text = string.Empty;
            _zorunlu.Temizle();
        }

        void Mesgul(bool mesgul)
        {
            _kaydetDugmesi.Enabled = !mesgul;   // çift tıklamayla iki kez kayıt olmasın
            UseWaitCursor = mesgul;
        }
    }
}
