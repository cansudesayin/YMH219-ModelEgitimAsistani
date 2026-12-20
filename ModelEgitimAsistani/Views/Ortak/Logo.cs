using DevExpress.Utils.Svg;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Uygulamanın logosu: mavi zemin üzerinde beyaz YÜKSELEN EĞRİ ve DÜĞÜMLER (eğitimle gelişen model / sinir ağı).
    /// Logo SVG olarak projeye gömülüdür (<c>Resources/Images/logo.svg</c>); her boyutta net çizilir.
    /// <see cref="Beyaz"/> aynı tasarımın ters renklisidir (mavi panel üzerinde kullanılır, ör. giriş ekranı).
    /// Kenar çubuğu, başlık çubuğu, giriş ekranı ve uygulama simgesi hep bu sınıftan alır (tek kaynak).
    /// </summary>
    public static class Logo
    {
        /// <summary>Uygulamanın görünen adı (logonun yanında).</summary>
        public const string UygulamaAdi = "Model Eğitim Asistanı";

        /// <summary>Uzun ad (pencere başlığı, belgeler).</summary>
        public const string TamAd = "Yapay Zekâ Destekli Model Eğitim Asistanı";

        static readonly Lazy<SvgImage> _mavi = new(() => Yukle("Logo.svg"));
        static readonly Lazy<SvgImage> _beyaz = new(() => Yukle("LogoBeyaz.svg"));

        /// <summary>Mavi zeminli logo (varsayılan).</summary>
        public static SvgImage Svg => _mavi.Value;

        /// <summary>Beyaz zeminli logo (mavi bir yüzey üzerinde kullanmak için).</summary>
        public static SvgImage Beyaz => _beyaz.Value;

        static SvgImage Yukle(string ad)
        {
            using var akis = typeof(Logo).Assembly.GetManifestResourceStream(ad)
                ?? throw new InvalidOperationException($"Logo kaynağı bulunamadı: {ad}");
            return SvgImage.FromStream(akis);
        }

        static readonly Lazy<Icon> _simge = new(() =>
        {
            using var akis = typeof(Logo).Assembly.GetManifestResourceStream("Uygulama.ico")
                ?? throw new InvalidOperationException("Uygulama simgesi bulunamadı: Uygulama.ico");
            return new Icon(akis);
        });

        /// <summary>
        /// Uygulama simgesi (pencere başlığı ve görev çubuğu). Çok boyutlu .ico (16-256 px): Windows her yer için
        /// uygun boyutu kendisi seçer (görev çubuğu, Alt+Tab, %125 ölçek). Aynı dosya exe'nin simgesidir (ApplicationIcon).
        /// </summary>
        public static Icon Simge => _simge.Value;

        /// <summary>Logoyu istenen piksel boyutunda (kare) resme çizer (ör. pencere simgesi, başlık çubuğu).</summary>
        public static Bitmap Resim(int boyut, bool beyaz = false)
        {
            var svg = beyaz ? Beyaz : Svg;
            var olcek = boyut / svg.Width;
            using var cizim = SvgBitmap.Create(svg).Render(null, olcek);
            var sonuc = new Bitmap(boyut, boyut);
            using var g = Graphics.FromImage(sonuc);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(cizim, new Rectangle(0, 0, boyut, boyut));
            return sonuc;
        }
    }
}
