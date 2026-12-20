namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Bir ekranın kullanıcıya sunduğu bir EYLEM (ör. "Yeni", "Sil", "Excel'e Aktar").
    /// Eylem nerede gösterileceğini bilmez: ekran eylemi tanımlar, ana pencere onu şeritte (Ribbon) düğme olarak gösterir.
    /// Böylece "ne yapılır" (ekran) ile "nasıl gösterilir" (kabuk) birbirinden ayrılır.
    /// <para>
    /// KAPSÜLLEME: <see cref="Etkin"/> ve <see cref="Gorunur"/> değişince <see cref="Degisti"/> olayı yükselir; düğmeyi gösteren
    /// kim olursa olsun (şerit) kendini günceller (Gözlemci deseni). İş yalnızca <see cref="CalistirAsync"/> ile, etkinken yapılır.
    /// </para>
    /// </summary>
    public sealed class EkranEylemi
    {
        readonly Func<Task> _is;
        bool _etkin = true, _gorunur = true;

        /// <param name="baslik">Düğme yazısı (kısa, ör. "Yeni").</param>
        /// <param name="ikonYolu">DevExpress SVG simge yolu (<see cref="Simgeler.Al"/> ile yüklenir).</param>
        /// <param name="calistir">Tıklanınca yapılacak iş.</param>
        /// <param name="grup">Şeritteki grup adı (ör. "Kayıt", "Dışa Aktar"); aynı gruptakiler yan yana durur.</param>
        /// <param name="ipucu">Fareyle üzerine gelince görünen açıklama.</param>
        public EkranEylemi(string baslik, string ikonYolu, Func<Task> calistir, string grup = "İşlemler", string? ipucu = null)
        {
            Baslik = baslik;
            IkonYolu = ikonYolu;
            Grup = grup;
            Ipucu = ipucu;
            _is = calistir ?? throw new ArgumentNullException(nameof(calistir));
        }

        /// <summary>Senkron iş için kolaylık kurucusu.</summary>
        public EkranEylemi(string baslik, string ikonYolu, Action calistir, string grup = "İşlemler", string? ipucu = null)
            : this(baslik, ikonYolu, () => { calistir(); return Task.CompletedTask; }, grup, ipucu) { }

        public string Baslik { get; }
        public string IkonYolu { get; }
        public string Grup { get; }
        public string? Ipucu { get; }

        /// <summary>Şu an çalıştırılabilir mi (ör. "Sil" yalnızca bir satır seçiliyken).</summary>
        public bool Etkin
        {
            get => _etkin;
            set { if (_etkin == value) return; _etkin = value; Degisti?.Invoke(this, EventArgs.Empty); }
        }

        /// <summary>Gösterilsin mi (ör. Raporlar ekranında Yeni/Düzenle/Sil hiç gösterilmez).</summary>
        public bool Gorunur
        {
            get => _gorunur;
            set { if (_gorunur == value) return; _gorunur = value; Degisti?.Invoke(this, EventArgs.Empty); }
        }

        /// <summary><see cref="Etkin"/> ya da <see cref="Gorunur"/> değişti.</summary>
        public event EventHandler? Degisti;

        /// <summary>Eylemi çalıştırır; etkin değilse hiçbir şey yapmaz (kısayol vb. ile çağrılsa bile).</summary>
        public Task CalistirAsync() => Etkin && Gorunur ? _is() : Task.CompletedTask;
    }

    /// <summary>
    /// Şeritte (Ribbon) kendine özel eylemler gösteren ekranların ARAYÜZÜ. Ana pencere ekranın türünü bilmez; yalnızca bu arayüze
    /// bakar (POLİMORFİZM): ekran bu arayüzü uyguluyorsa eylemleri şeride konur, uygulamıyorsa (ör. Ana Sayfa) şerit gizlenir.
    /// </summary>
    public interface IEkranEylemleri
    {
        /// <summary>Şeritte gösterilecek eylemler (sırası korunur; gruplar ilk görüldükleri sırayla dizilir).</summary>
        IReadOnlyList<EkranEylemi> Eylemler { get; }
    }
}
