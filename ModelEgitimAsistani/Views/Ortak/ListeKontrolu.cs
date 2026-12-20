using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Tüm liste ekranlarının ortak görünümü: başlık + kayıt sayısı, arama kutusu (tablonun arama paneli) ve tablo.
    /// Boş listede yönlendirici mesaj gösterir.
    ///
    /// Eylemler (Yeni, Düzenle, Sil, Yenile, ekrana özel ek eylemler, Excel/PDF'e aktarma) ekranda düğme olarak DEĞİL,
    /// <see cref="EkranEylemi"/> nesneleri olarak tutulur; ana pencere onları şeritte (Ribbon) gösterir. Hangi eylemin ne zaman
    /// etkin olduğu (seçim, salt okunur, meşgul) yine burada, tek yerde belirlenir.
    ///
    /// Bu bir BİLEŞEN (composition) olarak kullanılır: <see cref="CrudView{T}"/> içinde "has-a" ilişkisiyle bulunur.
    /// Kendisi hiçbir veritabanı kodu bilmez; yalnızca olay (event) yükseltir.
    /// </summary>
    public class ListeKontrolu : XtraUserControl
    {
        readonly PanelControl _baslikPaneli = new();
        readonly LabelControl _baslikEtiketi = new();
        readonly LabelControl _sayiEtiketi = new();
        readonly PanelControl _tabloPaneli = new();

        public GridControl Tablo { get; } = new();
        public GridView Gorunum { get; } = new();

        public EkranEylemi YeniEylemi { get; }
        public EkranEylemi DuzenleEylemi { get; }
        public EkranEylemi SilEylemi { get; }
        public EkranEylemi YenileEylemi { get; }

        /// <summary>Şeritte gösterilecek tüm eylemler (sırasıyla). Ekran bunu <see cref="IEkranEylemleri"/> ile ana pencereye verir.</summary>
        public IReadOnlyList<EkranEylemi> Eylemler => _eylemler;
        readonly List<EkranEylemi> _eylemler = [];

        const string KayitGrubu = "Kayıt";

        /// <summary>Liste boşken gösterilen yönlendirici mesaj.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string BosListeMesaji { get; set; } = "Henüz kayıt yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Baslik { get => _baslikEtiketi.Text; set => _baslikEtiketi.Text = value; }

        public event EventHandler? YeniIstendi;
        public event EventHandler? DuzenleIstendi;
        public event EventHandler? SilIstendi;
        public event EventHandler? YenileIstendi;

        /// <summary>Tabloda şu an seçili satırın nesnesi (yoksa null).</summary>
        public object? SeciliSatir => Gorunum.GetFocusedRow();

        public ListeKontrolu()
        {
            Dock = DockStyle.Fill;

            Tablo.MainView = Gorunum;
            Tablo.ViewCollection.Add(Gorunum);
            Gorunum.GridControl = Tablo;
            Tablo.Dock = DockStyle.Fill;

            YeniEylemi = Ekle(new EkranEylemi("Yeni", "svgimages/icon builder/actions_add.svg",
                () => YeniIstendi?.Invoke(this, EventArgs.Empty), KayitGrubu, "Yeni kayıt ekle"));
            DuzenleEylemi = Ekle(new EkranEylemi("Düzenle", "svgimages/icon builder/actions_edit.svg",
                () => DuzenleIstendi?.Invoke(this, EventArgs.Empty), KayitGrubu, "Seçili kaydı düzenle (satıra çift tıklamak da olur)"));
            SilEylemi = Ekle(new EkranEylemi("Sil", "svgimages/icon builder/actions_delete.svg",
                () => SilIstendi?.Invoke(this, EventArgs.Empty), KayitGrubu, "Seçili kaydı sil"));
            YenileEylemi = Ekle(new EkranEylemi("Yenile", "svgimages/icon builder/actions_refresh.svg",
                () => YenileIstendi?.Invoke(this, EventArgs.Empty), KayitGrubu, "Listeyi veritabanından yeniden yükle"));

            YerlesimiKur();
            TabloyuYapilandir();
            DugmeDurumlariniGuncelle();
        }

        // ---------------------------------------------------------------- Düzen

        /// <summary>
        /// %100 ekran ölçeğindeki piksel değerini geçerli ölçeğe çevirir (%125'te 36 → 45).
        /// Koddan verilen sabit boyutlar kendiliğinden büyümez; bu yüzden hepsi buradan geçer.
        /// </summary>
        int Ol(int piksel) => LogicalToDeviceUnits(piksel);

        void YerlesimiKur()
        {
            // Dock sırası: önce Fill, sonra üstteki paneller (en son eklenen en üstte durur).
            _tabloPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            _tabloPaneli.Dock = DockStyle.Fill;
            // Tablo, Ana Sayfa'daki kartlarla aynı gölgeli yuvarlak kartın içinde (Stil). Kartın gölge payı kendi içindedir.
            _tabloPaneli.Padding = new Padding(Ol(12), 0, Ol(12), Ol(12));
            _tabloPaneli.Controls.Add(new KartPaneli(icerik: Tablo) { Dock = DockStyle.Fill });

            _baslikPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            _baslikPaneli.Dock = DockStyle.Top;
            _baslikPaneli.Height = Ol(56);
            _baslikPaneli.Padding = new Padding(Ol(16), Ol(12), Ol(16), 0);

            _baslikEtiketi.Dock = DockStyle.Left;
            _baslikEtiketi.AutoSizeMode = LabelAutoSizeMode.Horizontal;
            _baslikEtiketi.Appearance.Font = new Font(_baslikEtiketi.Appearance.Font.FontFamily, 16f, FontStyle.Bold);

            _sayiEtiketi.Dock = DockStyle.Right;
            _sayiEtiketi.AutoSizeMode = LabelAutoSizeMode.Horizontal;
            _sayiEtiketi.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
            _sayiEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;

            _baslikPaneli.Controls.Add(_sayiEtiketi);
            _baslikPaneli.Controls.Add(_baslikEtiketi);

            Controls.Add(_tabloPaneli);
            Controls.Add(_baslikPaneli);
        }

        EkranEylemi Ekle(EkranEylemi eylem)
        {
            _eylemler.Add(eylem);
            return eylem;
        }

        /// <summary>Yalnızca bir satır seçiliyken çalışan ek eylemler (Düzenle/Sil gibi açılıp kapanır).</summary>
        readonly List<EkranEylemi> _secimGerektirenler = [];

        /// <summary>Yalnızca tabloda satır varken çalışan eylemler (ör. Excel'e Aktar).</summary>
        readonly List<EkranEylemi> _satirGerektirenler = [];

        /// <summary>
        /// Ekrana özel ek bir eylem ekler (ör. "Analiz Et"); şeritte kendi grubunda görünür.
        /// <paramref name="secimGerekir"/> true ise eylem yalnızca bir satır seçiliyken etkin olur.
        /// Ek eylemler salt okunur ekranda da çalışır (kaydı değiştirmeyen işlemler içindir veya yetkiyi servis denetler).
        /// </summary>
        public EkranEylemi EkEylemEkle(string baslik, string ikonYolu, Func<Task> calistir, string grup,
            bool secimGerekir = false, bool satirGerekir = false, string? ipucu = null)
        {
            var eylem = Ekle(new EkranEylemi(baslik, ikonYolu, calistir, grup, ipucu));
            if (secimGerekir) _secimGerektirenler.Add(eylem);
            if (satirGerekir) _satirGerektirenler.Add(eylem);
            DugmeDurumlariniGuncelle();
            return eylem;
        }

        /// <summary>Senkron iş için kolaylık aşırı yüklemesi.</summary>
        public EkranEylemi EkEylemEkle(string baslik, string ikonYolu, Action calistir, string grup,
            bool secimGerekir = false, bool satirGerekir = false, string? ipucu = null) =>
            EkEylemEkle(baslik, ikonYolu, () => { calistir(); return Task.CompletedTask; }, grup, secimGerekir, satirGerekir, ipucu);

        /// <summary>
        /// Listeye "Excel'e Aktar" ve "PDF'e Aktar" eylemlerini ekler: tablo (arama ve sıralamasıyla) dosyaya yazılır.
        /// <paramref name="olusturan"/>: belgenin başlığına yazılacak kişi (oturumdaki kullanıcı).
        /// </summary>
        public void DisaAktarmaEylemleriniEkle(Func<string> olusturan)
        {
            const string grup = "Dışa Aktar";
            EkEylemEkle("Excel'e Aktar", "svgimages/export/exporttoxlsx.svg",
                () => ListeyiAktar(TabloAktarici.Bicim.Excel, olusturan()), grup, satirGerekir: true,
                ipucu: "Listeyi Excel dosyası (.xlsx) olarak kaydet");
            EkEylemEkle("PDF'e Aktar", "svgimages/export/exporttopdf.svg",
                () => ListeyiAktar(TabloAktarici.Bicim.Pdf, olusturan()), grup, satirGerekir: true,
                ipucu: "Listeyi PDF dosyası olarak kaydet");
        }

        void ListeyiAktar(TabloAktarici.Bicim bicim, string olusturan)
        {
            var bilgi = new BelgeBilgisi(
                Baslik,
                $"Oluşturan: {olusturan} · {DateTime.Now:dd.MM.yyyy HH:mm}" +
                    (string.IsNullOrWhiteSpace(Gorunum.FindFilterText) ? "" : $" · Arama: \"{Gorunum.FindFilterText}\""),
                $"Kayıt: {Gorunum.RowCount}",
                Baslik.ToLowerInvariant().Replace(' ', '-'));
            TabloAktarici.KaydetVeBildir(FindForm(), Tablo, bilgi, bicim, olusturan, null);
        }

        /// <summary>Yeni / Düzenle / Sil eylemlerini gizler (kayıt değiştirmeyen ekranlar için, ör. Raporlar). Yenile kalır.</summary>
        public void CrudDugmeleriniGizle()
        {
            YeniEylemi.Gorunur = DuzenleEylemi.Gorunur = SilEylemi.Gorunur = false;
        }

        /// <summary>
        /// Başlık ile tablo arasına bir bölüm ekler (ör. filtre çubuğu). <paramref name="tablonunUstune"/> false ise
        /// başlığın hemen altına, true ise tablonun hemen üstüne yerleşir.
        /// (WinForms'ta Dock = Top kontrollerin sırası, koleksiyondaki sıralarına göre belirlenir: SetChildIndex.)
        /// </summary>
        public void UstBolumEkle(Control bolum, bool tablonunUstune = false)
        {
            if (bolum.Parent == this) return;   // zaten burada: yeniden eklemek sırayı bozardı
            bolum.Dock = DockStyle.Top;
            Controls.Add(bolum);                // başka bir listedeyse oradan kendiliğinden çıkar
            Controls.SetChildIndex(bolum, tablonunUstune
                ? Controls.GetChildIndex(_tabloPaneli) + 1
                : Controls.GetChildIndex(_baslikPaneli));
        }

        // ---------------------------------------------------------------- Tablo

        void TabloyuYapilandir()
        {
            Gorunum.OptionsBehavior.Editable = false;
            Gorunum.OptionsBehavior.ReadOnly = true;
            Gorunum.OptionsView.ShowGroupPanel = false;
            Gorunum.OptionsView.ColumnAutoWidth = true;
            Gorunum.OptionsView.EnableAppearanceEvenRow = true;
            Gorunum.OptionsView.ShowIndicator = false;
            Gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            Gorunum.FocusRectStyle = DrawFocusRectStyle.RowFocus;
            Gorunum.RowHeight = Ol(34);
            Stil.TabloGorunumu(Gorunum);   // başlık satırı ve kenarlık her listede aynı

            // Arama kutusu: tablonun yerleşik arama paneli, her zaman görünür.
            Gorunum.OptionsFind.AlwaysVisible = true;
            Gorunum.OptionsFind.ShowCloseButton = false;
            Gorunum.OptionsFind.FindNullPrompt = "Kayıtlarda ara...";

            Gorunum.FocusedRowChanged += (_, _) => DugmeDurumlariniGuncelle();
            Gorunum.DataSourceChanged += (_, _) => Guncelle();
            Gorunum.ColumnFilterChanged += (_, _) => Guncelle();
            Gorunum.RowCountChanged += (_, _) => Guncelle();
            Gorunum.DoubleClick += SatirCiftTiklandi;

            // Enum ve bool değerleri her tabloda otomatik Türkçe görünsün.
            Gorunum.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Value is Enum enumDegeri) e.DisplayText = enumDegeri.GorunenAd();
                else if (e.Value is bool b) e.DisplayText = b ? "Evet" : "Hayır";
            };

            Gorunum.CustomDrawEmptyForeground += BosListeMesajiniCiz;
        }

        void SatirCiftTiklandi(object? sender, EventArgs e)
        {
            // Yalnızca bir SATIRA çift tıklanınca düzenle (başlığa veya boşluğa tıklanınca değil).
            var nokta = Tablo.PointToClient(Cursor.Position);
            var bilgi = Gorunum.CalcHitInfo(nokta);
            if (bilgi.InRow && bilgi.RowHandle >= 0 && !SadeceOkunur)
                DuzenleIstendi?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Liste boşken tablonun ortasına yönlendirici mesaj çizer.</summary>
        void BosListeMesajiniCiz(object sender, CustomDrawEventArgs e)
        {
            var aramaVar = !string.IsNullOrWhiteSpace(Gorunum.FindFilterText);
            var mesaj = aramaVar ? "Aramanıza uyan kayıt bulunamadı." : BosListeMesaji;

            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var firca = new SolidBrush(DXSkinColors.ForeColors.DisabledText);
            using var yaziTipi = new Font(Font.FontFamily, 11f);
            e.Graphics.DrawString(mesaj, yaziTipi, firca, e.Bounds, bicim);
            e.Handled = true;
        }

        // ---------------------------------------------------------------- Veri ve durum

        /// <summary>Tabloya veri verir; seçili satır mümkünse korunur.</summary>
        public void VeriKaynagiAta(object veri, int? seciliId = null)
        {
            Gorunum.BeginUpdate();
            try
            {
                Tablo.DataSource = veri;
                if (seciliId is not null)
                {
                    var satir = Gorunum.LocateByValue("Id", seciliId.Value);
                    if (satir != GridControl.InvalidRowHandle)
                        Gorunum.FocusedRowHandle = satir;
                }
            }
            finally { Gorunum.EndUpdate(); }
            Guncelle();
        }

        /// <summary>Sayaç ve düğme durumlarını yeniler.</summary>
        void Guncelle()
        {
            _sayiEtiketi.Text = SadeceOkunur
                ? $"{Gorunum.RowCount} kayıt · salt okunur (değişiklik yalnızca yöneticiye açık)"
                : $"{Gorunum.RowCount} kayıt";
            DugmeDurumlariniGuncelle();
        }

        bool _mesgul;

        void DugmeDurumlariniGuncelle()
        {
            // Düzenle ve Sil yalnızca bir satır seçiliyken çalışır; işlem sürerken (meşgul) hiçbiri çalışmaz.
            var secili = !_mesgul && Gorunum.IsValidRowHandle(Gorunum.FocusedRowHandle) && Gorunum.RowCount > 0;
            YeniEylemi.Etkin = !_mesgul && !SadeceOkunur;
            YenileEylemi.Etkin = !_mesgul;
            DuzenleEylemi.Etkin = secili && !SadeceOkunur;
            SilEylemi.Etkin = secili && !SadeceOkunur;
            foreach (var e in _secimGerektirenler) e.Etkin = secili;
            foreach (var e in _satirGerektirenler) e.Etkin = !_mesgul && Gorunum.RowCount > 0;
        }

        /// <summary>
        /// true ise liste yalnızca görüntülenir: Yeni / Düzenle / Sil kilitli kalır, çift tıklama düzenlemeyi açmaz.
        /// Arama ve Yenile çalışır. (Yetkisi olmayan kullanıcılar için.)
        /// </summary>
        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool SadeceOkunur
        {
            get => _sadeceOkunur;
            set { _sadeceOkunur = value; Mesgul(false); }
        }
        bool _sadeceOkunur;

        /// <summary>Eylemleri işlem sürerken kilitler / açar.</summary>
        public void Mesgul(bool mesgul)
        {
            _mesgul = mesgul;
            DugmeDurumlariniGuncelle();
        }

        // ---------------------------------------------------------------- Sütun yardımcıları

        /// <summary>Genişlik verilmeyen (metin) sütunun ağırlığı ve en dar hali (%100 ölçekte piksel).</summary>
        const int DolguSutunGenisligi = 220, DolguSutunEnAz = 100;

        /// <summary>
        /// Tabloya bir sütun ekler. <paramref name="alan"/> noktalı yol olabilir (ör. "Kullanici.AdSoyad").
        ///
        /// Sütunlar her zaman pencere genişliğine SIĞDIRILIR (yatay kaydırma çubuğu çıkmaz):
        /// <paramref name="genislik"/> sabit bir genişlik değil, sütunun PAYIDIR. Tablo daralınca bütün
        /// sütunlar bu paylara göre orantılı daralır (ColumnAutoWidth); sığmayan metnin sonu "…" ile kısalır,
        /// fare üzerine gelince tamamı ipucu olarak görünür. Her sütunun bir en dar hali (MinWidth) vardır;
        /// sütun okunmaz hale gelmesin diye payının yarısının altına inmez (rozet sütunları hiç daralmaz).
        /// Başlık HİÇ kesilmez: en dar hal, başlığın tamamından (tarih sütununda biçimli örnek tarihten de) dar olamaz.
        /// <paramref name="ornek"/> verilirse sütun bu örnek değerden de dar olmaz (kısa ama kesilmemesi gereken değerler, ör. "Simülasyon").
        /// Genişlik verilmeyen sütun uzun metin içindir (ör. açıklama, dosya adı) ve en büyük payı alır.
        /// </summary>
        public GridColumn KolonEkle(string alan, string baslik, int? genislik = null, string? bicim = null, bool sayisal = false,
            string? ornek = null)
        {
            var kolon = Gorunum.Columns.AddField(alan);
            kolon.Caption = baslik;
            kolon.Visible = true;
            kolon.VisibleIndex = Gorunum.VisibleColumns.Count;
            kolon.Width = Ol(genislik ?? DolguSutunGenisligi);
            kolon.MinWidth = Ol(genislik is null ? DolguSutunEnAz : genislik.Value / 2);
            if (bicim is not null)
            {
                kolon.DisplayFormat.FormatType = sayisal ? FormatType.Numeric : FormatType.DateTime;
                kolon.DisplayFormat.FormatString = bicim;
            }
            // Kesik başlık ("QLoRA VR…", "Ol…") ve kesik tarih ("20.12.202…") olmasın: en dar hal metnin tamamına göre.
            var enAzMetin = TextRenderer.MeasureText(baslik, AppearanceObject.DefaultFont).Width;
            if (bicim is not null && !sayisal)
                enAzMetin = Math.Max(enAzMetin, TextRenderer.MeasureText(
                    new DateTime(2000, 12, 28, 23, 59, 0).ToString(bicim, System.Globalization.CultureInfo.CurrentCulture),
                    AppearanceObject.DefaultFont).Width);
            if (ornek is not null)
                enAzMetin = Math.Max(enAzMetin, TextRenderer.MeasureText(ornek, AppearanceObject.DefaultFont).Width);
            kolon.MinWidth = Math.Max(kolon.MinWidth, enAzMetin + Ol(18));   // + hücre iç boşlukları
            kolon.Width = Math.Max(kolon.Width, kolon.MinWidth);
            return kolon;
        }
    }
}
