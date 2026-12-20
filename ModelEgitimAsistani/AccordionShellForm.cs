using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using ModelEgitimAsistani.OneriMotoru.Ollama;
using Microsoft.Extensions.DependencyInjection;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Navigation;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani
{
    /// <summary>
    /// Ana pencere (kabuk). Solda Accordion menü, sağda seçilen ekranı gösteren NavigationFrame bulunur.
    /// Menü öğeleri <see cref="MenuTanimlari"/> listesinden kodla oluşturulur.
    /// </summary>
    public partial class AccordionShellForm : DevExpress.XtraBars.Ribbon.RibbonForm, IEkranGezgini
    {
        // Tasarımcı (Visual Studio Designer) parametresiz yapıcıya ihtiyaç duyar.
        AccordionShellForm()
        {
            InitializeComponent();
        }

        public AccordionShellForm(IServiceProvider serviceProvider) : this()
        {
            Services = serviceProvider;

            MenuyuOlustur();
            KabuguHazirla();        // üst çubuk, eylem şeridi, durum çubuğu, sol menü başlığı (AccordionShellForm.Kabuk.cs)
            GezinmeyiHazirla();
            FormClosing += KapanirkenEgitimleriDurdur;
        }

        bool _egitimlerDurduruldu;

        /// <summary>
        /// Pencere kapanırken (X ya da Çıkış Yap) arka planda süren simülasyon varsa kullanıcıya sorulur; onaylarsa
        /// eğitimler durdurulur ("Bekliyor"a döner), sonra pencere kapanır.
        /// </summary>
        async void KapanirkenEgitimleriDurdur(object? sender, FormClosingEventArgs e)
        {
            if (_egitimlerDurduruldu || !Services.GetRequiredService<Egitim.EgitimYoneticisi>().HerhangiBiriCalisiyor)
                return;

            e.Cancel = true;   // önce sor; await'ten sonra kapanmayı kendimiz yeniden başlatırız
            if (await CalisanEgitimleriDurdurAsync())
                Close();
        }

        /// <summary>
        /// Çalışan eğitim yoksa hemen true. Varsa kullanıcıya sorar; onaylarsa hepsini durdurup true, vazgeçerse false döner.
        /// (Durdurma, oturum hâlâ açıkken yapılmalı: durum geçişi yetki denetiminden geçer.)
        /// </summary>
        async Task<bool> CalisanEgitimleriDurdurAsync()
        {
            var yonetici = Services.GetRequiredService<Egitim.EgitimYoneticisi>();
            if (_egitimlerDurduruldu || !yonetici.HerhangiBiriCalisiyor)
                return true;

            var cevap = XtraMessageBox.Show(this,
                $"{yonetici.CalisanSayisi} eğitim simülasyonu çalışıyor. Devam ederseniz durdurulur ve baştan başlatmanız gerekir.\n\n" +
                "Yine de devam edilsin mi?",
                "Çalışan eğitim var", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (cevap != DialogResult.Yes)
                return false;

            await yonetici.HepsiniDurdurAsync();
            _egitimlerDurduruldu = true;
            return true;
        }

        public IServiceProvider Services { get; private set; } = null!;

        /// <summary>Kullanıcının görebileceği menü öğeleri (yönetici olmayana yöneticilere ayrılmış öğeler gösterilmez).</summary>
        IReadOnlyList<MenuOgesi> _gorunenOgeler = [];

        /// <summary>
        /// Her menü öğesi için bir Accordion elemanı ve ona bağlı bir NavigationPage oluşturur.
        /// İkisinin Tag alanına aynı <see cref="MenuOgesi"/> nesnesi konur; seçimde eşleştirme bununla yapılır.
        /// </summary>
        void MenuyuOlustur()
        {
            var yoneticiMi = Services.GetRequiredService<OturumBilgisi>().YoneticiMi;
            _gorunenOgeler = MenuTanimlari.Tumu.Where(m => !m.YalnizcaYonetici || yoneticiMi).ToList();

            foreach (var oge in _gorunenOgeler)
                viewNavigationFrame.Pages.Add(new NavigationPage { Caption = oge.Baslik, Tag = oge });

            MenuElemanlariniKur(duz: false);
            MenudeSec(_gorunenOgeler[0]);
        }

        /// <summary>
        /// Menü elemanlarını kurar. Normalde öğeler başlıklı gruplar içindedir; menü DARALTILMIŞKEN (<paramref name="duz"/>)
        /// gruplar kaldırılır ve öğeler tek bir simge listesi olur (daraltılmış Accordion grubu simge değil dikey yazı gösterir).
        /// </summary>
        void MenuElemanlariniKur(bool duz)
        {
            navigationAccordion.BeginUpdate();
            try
            {
                navigationAccordion.Elements.Clear();
                foreach (var grup in _gorunenOgeler.GroupBy(m => m.Grup))
                {
                    var hedef = navigationAccordion.Elements;
                    if (!duz)
                    {
                        // Grup başlığı: küçük, gri, BÜYÜK HARF etiket (çizimi AccordionShellForm.Menu.cs'te).
                        var grupElemani = new AccordionControlElement(ElementStyle.Group)
                            { Text = grup.Key.ToUpper(new System.Globalization.CultureInfo("tr-TR")), Expanded = true };
                        navigationAccordion.Elements.Add(grupElemani);
                        hedef = grupElemani.Elements;
                    }
                    foreach (var oge in grup)
                    {
                        var eleman = new AccordionControlElement(ElementStyle.Item) { Text = oge.Baslik, Tag = oge, Hint = oge.Baslik };
                        eleman.ImageOptions.SvgImage = Simgeler.Al(oge.IkonYolu);
                        eleman.ImageOptions.SvgImageSize = new Size(20, 20);
                        hedef.Add(eleman);
                    }
                }
            }
            finally
            {
                navigationAccordion.EndUpdate();
            }
        }

        /// <summary>Menüde verilen öğeyi seçer (seçim değişince ekran da açılır).</summary>
        void MenudeSec(MenuOgesi oge)
        {
            var eleman = navigationAccordion.GetElements().FirstOrDefault(e => Equals(e.Tag, oge));
            if (eleman is not null) navigationAccordion.SelectElement(eleman);
        }

        void OnSelectedAccordionElementChanged(object sender, SelectedElementChangedEventArgs e)
        {
            if (e.Element?.Tag is not MenuOgesi oge)
                return;
            GecmiseEkle(oge);
            viewNavigationFrame.SelectedPage = (NavigationPage)viewNavigationFrame.Pages.First(p => Equals(p.Tag, oge));
            BasligiGuncelle(oge);
            EkranEylemleriniGoster(SeciliEkran);   // şerit, açılan ekranın eylemleriyle yeniden kurulur
        }

        /// <summary>
        /// <see cref="IEkranGezgini"/>: menüde ekranı seçer (ör. ana sayfadaki karta tıklanınca). Menü seçimi değişince
        /// sayfa da değişir; böylece menü ile ekran her zaman uyumlu kalır.
        /// </summary>
        public bool EkranaGit(Type gorunumTipi)
        {
            var eleman = navigationAccordion.GetElements()
                .FirstOrDefault(x => x.Tag is MenuOgesi m && m.GorunumTipi == gorunumTipi);
            if (eleman is null) return false;   // menüde yok (ör. yetki)
            navigationAccordion.SelectElement(eleman);
            return true;
        }

        /// <summary>
        /// Bir sayfa ilk kez açıldığında içeriği (ekran) burada üretilir (lazy loading).
        /// Ekran DI konteynerinden alınır; böylece ihtiyaç duyduğu servisler yapıcısına otomatik verilir.
        /// </summary>
        void OnNavigationFrameQueryControl(object sender, QueryControlEventArgs e)
        {
            if (((NavigationPage)e.Page).Tag is not MenuOgesi oge)
                return;
            e.Control = oge.GorunumTipi is null
                ? new YapimAsamasindaView(oge.Baslik)
                : (Control)Services.GetRequiredService(oge.GorunumTipi);
        }

        void SifreDegistirPenceresiAc()
        {
            using var pencere = new SifreDegistirFormu(
                Services.GetRequiredService<KullaniciServisi>(), Services.GetRequiredService<OturumBilgisi>());
            if (pencere.ShowDialog(this) == DialogResult.OK)
                XtraMessageBox.Show(this, "Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.",
                    "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Pencere ilk açıldığında: hâlâ varsayılan şifreyi (admin123) kullanan kullanıcıyı uyarır
        /// ve şifresini hemen değiştirmeyi önerir.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            var kullanici = Services.GetRequiredService<OturumBilgisi>().AktifKullanici;
            if (kullanici is null || !kullanici.SifreDogruMu(VeritabaniBaslatici.VarsayilanYoneticiSifresi))
                return;

            var cevap = XtraMessageBox.Show(this,
                $"Varsayılan şifreyi ({VeritabaniBaslatici.VarsayilanYoneticiSifresi}) kullanıyorsunuz. " +
                "Güvenliğiniz için şifrenizi değiştirmeniz önerilir.\n\nŞimdi değiştirmek ister misiniz?",
                "Güvenlik Uyarısı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (cevap == DialogResult.Yes && !IsDisposed)
                SifreDegistirPenceresiAc();
        }

        /// <summary>Oturumu kapatır ve pencereyi kapatır; Program.cs bunu görüp giriş ekranını yeniden açar.</summary>
        async void CikisYap()
        {
            var cevap = XtraMessageBox.Show(this, "Oturumu kapatmak istiyor musunuz?", "Çıkış",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;
            if (!await CalisanEgitimleriDurdurAsync()) return;   // oturum kapanmadan ÖNCE (yetki için)

            Services.GetRequiredService<OturumBilgisi>().OturumKapat();
            Close();
        }
    }
}
