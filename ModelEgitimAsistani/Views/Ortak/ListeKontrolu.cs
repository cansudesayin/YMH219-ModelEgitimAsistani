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
    /// Tüm liste ekranlarının ortak görünümü: başlık + kayıt sayısı, düğme çubuğu, arama kutusu (tablonun
    /// arama paneli) ve tablo. Boş listede yönlendirici mesaj gösterir.
    ///
    /// Bu bir BİLEŞEN (composition) olarak kullanılır: <see cref="CrudView{T}"/> içinde "has-a" ilişkisiyle bulunur.
    /// Kendisi hiçbir veritabanı kodu bilmez; yalnızca olay (event) yükseltir.
    /// </summary>
    public class ListeKontrolu : XtraUserControl
    {
        readonly PanelControl _baslikPaneli = new();
        readonly LabelControl _baslikEtiketi = new();
        readonly LabelControl _sayiEtiketi = new();
        readonly FlowLayoutPanel _dugmeCubugu = new();
        readonly PanelControl _tabloPaneli = new();

        public GridControl Tablo { get; } = new();
        public GridView Gorunum { get; } = new();

        public SimpleButton YeniDugmesi { get; }
        public SimpleButton DuzenleDugmesi { get; }
        public SimpleButton SilDugmesi { get; }
        public SimpleButton YenileDugmesi { get; }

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

            YeniDugmesi = DugmeOlustur("Yeni", "svgimages/icon builder/actions_add.svg", (_, _) => YeniIstendi?.Invoke(this, EventArgs.Empty));
            DuzenleDugmesi = DugmeOlustur("Düzenle", "svgimages/icon builder/actions_edit.svg", (_, _) => DuzenleIstendi?.Invoke(this, EventArgs.Empty));
            SilDugmesi = DugmeOlustur("Sil", "svgimages/icon builder/actions_delete.svg", (_, _) => SilIstendi?.Invoke(this, EventArgs.Empty));
            YenileDugmesi = DugmeOlustur("Yenile", "svgimages/icon builder/actions_refresh.svg", (_, _) => YenileIstendi?.Invoke(this, EventArgs.Empty));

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
            _tabloPaneli.Padding = new Padding(Ol(16), Ol(4), Ol(16), Ol(16));
            _tabloPaneli.Controls.Add(Tablo);

            _dugmeCubugu.Dock = DockStyle.Top;
            _dugmeCubugu.Height = Ol(48);
            _dugmeCubugu.Padding = new Padding(Ol(16), Ol(4), 0, Ol(4));
            _dugmeCubugu.WrapContents = false;
            _dugmeCubugu.Controls.AddRange([YeniDugmesi, DuzenleDugmesi, SilDugmesi, YenileDugmesi]);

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
            Controls.Add(_dugmeCubugu);
            Controls.Add(_baslikPaneli);
        }

        SimpleButton DugmeOlustur(string metin, string ikonYolu, EventHandler tiklama)
        {
            var dugme = new SimpleButton
            {
                Text = metin,
                Size = new Size(Ol(104), Ol(36)),
                Margin = new Padding(0, 0, Ol(8), 0),
            };
            dugme.ImageOptions.SvgImage = Simgeler.Al(ikonYolu);
            dugme.ImageOptions.SvgImageSize = new Size(Ol(18), Ol(18));
            dugme.Click += tiklama;
            return dugme;
        }

        /// <summary>Yalnızca bir satır seçiliyken çalışan ek düğmeler (Düzenle/Sil gibi açılıp kapanır).</summary>
        readonly List<SimpleButton> _secimGerektirenDugmeler = [];

        /// <summary>
        /// Üst çubuğa, ekrana özel ek bir düğme ekler (ör. "Analiz Et").
        /// <paramref name="secimGerekir"/> true ise düğme yalnızca bir satır seçiliyken etkin olur.
        /// Ek düğmeler salt okunur ekranda da çalışır (kaydı değiştirmeyen işlemler içindir veya yetkiyi servis denetler).
        /// </summary>
        public SimpleButton EkDugmeEkle(string metin, string ikonYolu, EventHandler tiklama, int genislik = 140, bool secimGerekir = false)
        {
            var dugme = DugmeOlustur(metin, ikonYolu, tiklama);
            dugme.Width = Ol(genislik);
            _dugmeCubugu.Controls.Add(dugme);
            if (secimGerekir) _secimGerektirenDugmeler.Add(dugme);
            DugmeDurumlariniGuncelle();
            return dugme;
        }

        /// <summary>Yeni / Düzenle / Sil düğmelerini gizler (kayıt değiştirmeyen ekranlar için, ör. Raporlar). Yenile kalır.</summary>
        public void CrudDugmeleriniGizle()
        {
            YeniDugmesi.Visible = DuzenleDugmesi.Visible = SilDugmesi.Visible = false;
        }

        /// <summary>
        /// Başlık ile tablo arasına bir bölüm ekler (ör. filtre çubuğu). <paramref name="dugmelerinAltina"/> false ise
        /// başlığın hemen altına, true ise düğme çubuğunun altına (tablonun hemen üstüne) yerleşir.
        /// (WinForms'ta Dock = Top kontrollerin sırası, koleksiyondaki sıralarına göre belirlenir: SetChildIndex.)
        /// </summary>
        public void UstBolumEkle(Control bolum, bool dugmelerinAltina = false)
        {
            if (bolum.Parent == this) return;   // zaten burada: yeniden eklemek sırayı bozardı
            bolum.Dock = DockStyle.Top;
            Controls.Add(bolum);                // başka bir listedeyse oradan kendiliğinden çıkar
            Controls.SetChildIndex(bolum, dugmelerinAltina
                ? Controls.GetChildIndex(_dugmeCubugu)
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

        void DugmeDurumlariniGuncelle()
        {
            // Düzenle ve Sil yalnızca bir satır seçiliyken çalışır.
            var secili = Gorunum.IsValidRowHandle(Gorunum.FocusedRowHandle) && Gorunum.RowCount > 0;
            DuzenleDugmesi.Enabled = secili && !SadeceOkunur;
            SilDugmesi.Enabled = secili && !SadeceOkunur;
            foreach (var dugme in _secimGerektirenDugmeler) dugme.Enabled = secili;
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

        /// <summary>Düğmeleri işlem sürerken kilitler / açar.</summary>
        public void Mesgul(bool mesgul)
        {
            YeniDugmesi.Enabled = !mesgul && !SadeceOkunur;
            YenileDugmesi.Enabled = !mesgul;
            if (mesgul)
            {
                DuzenleDugmesi.Enabled = false;
                SilDugmesi.Enabled = false;
                foreach (var dugme in _secimGerektirenDugmeler) dugme.Enabled = false;
            }
            else DugmeDurumlariniGuncelle();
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
        /// Genişlik verilmeyen sütun uzun metin içindir (ör. açıklama, dosya adı) ve en büyük payı alır.
        /// </summary>
        public GridColumn KolonEkle(string alan, string baslik, int? genislik = null, string? bicim = null, bool sayisal = false)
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
            return kolon;
        }
    }
}
