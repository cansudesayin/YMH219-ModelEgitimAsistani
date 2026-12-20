using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Bir tablonun liste + ekle + düzenle + sil + yenile ekranının SOYUT taban sınıfı.
    /// Üç CRUD ekranı (Kullanıcılar, Model Kataloğu, Projeler) aynı akışı paylaşır; bu akış burada bir kez yazılır.
    ///
    /// TEMPLATE METHOD: akış sabit (yükle → listele → yeni/düzenle → kaydet → yenile; sil → onay → yenile).
    /// Alt sınıf yalnızca değişen adımları yazar: sütunlar, ekle/düzenle penceresi, başlık ve mesajlar.
    /// KOMPOZİSYON: ekranın içinde bir <see cref="ListeKontrolu"/> bulunur (has-a).
    /// GENERIC: <c>T : Varlik</c> — repository'nin türü derleme zamanında bellidir, dönüştürme (cast) gerekmez.
    /// ARAYÜZ: <see cref="IEkranEylemleri"/> — eylemler (Yeni, Düzenle, Sil, Yenile, ek eylemler, Excel/PDF) ana pencerenin
    /// şeridinde gösterilir; ekranda düğme çubuğu yoktur.
    /// </summary>
    public abstract class CrudView<T> : XtraUserControl, IEkranEylemleri where T : Varlik
    {
        protected IRepository<T> Repository { get; }
        protected ListeKontrolu Liste { get; } = new();

        /// <summary>Oturumdaki kullanıcı (dışa aktarılan belgede "Oluşturan" olarak yazılır).</summary>
        protected OturumBilgisi Oturum { get; }

        protected CrudView(IRepository<T> repository, OturumBilgisi oturum)
        {
            Repository = repository;
            Oturum = oturum;
            Dock = DockStyle.Fill;
            Controls.Add(Liste);

            Liste.YeniIstendi += async (_, _) => await YeniAsync();
            Liste.DuzenleIstendi += async (_, _) => await DuzenleAsync();
            Liste.SilIstendi += async (_, _) => await SilAsync();
            Liste.YenileIstendi += async (_, _) => await YenileAsync();
        }

        /// <summary>
        /// <see cref="IEkranEylemleri"/>: şeritte gösterilecek eylemler. Excel/PDF eylemleri ilk istendiğinde EN SONA eklenir;
        /// böylece alt sınıfın kendi eylemleri (yapıcıda eklenenler) önce gelir.
        /// </summary>
        public IReadOnlyList<EkranEylemi> Eylemler
        {
            get
            {
                if (!_disaAktarmaEklendi)
                {
                    _disaAktarmaEklendi = true;
                    Liste.DisaAktarmaEylemleriniEkle(() => Oturum.AktifKullanici?.AdSoyad ?? "-");
                }
                return Liste.Eylemler;
            }
        }
        bool _disaAktarmaEklendi;

        // ------------------------------------------------ Alt sınıfın doldurduğu adımlar

        /// <summary>Ekran başlığı, ör. "Kullanıcılar".</summary>
        protected abstract string Baslik { get; }

        /// <summary>Tablo sütunlarını tanımlar (<see cref="ListeKontrolu.KolonEkle"/> ile).</summary>
        protected abstract void SutunlariTanimla();

        /// <summary>Boş "Yeni" penceresi.</summary>
        protected abstract KayitDialogu YeniDialogOlustur();

        /// <summary>Var olan kaydı düzenleme penceresi.</summary>
        protected abstract KayitDialogu DuzenleDialogOlustur(T kayit);

        /// <summary>Silme onayında gösterilen kaydın adı.</summary>
        protected abstract string KayitAdi(T kayit);

        /// <summary>Liste boşken gösterilen yönlendirici mesaj. Alt sınıf özelleştirebilir.</summary>
        protected virtual string BosListeMesaji =>
            $"Henüz {Baslik.ToLower()} kaydı yok. Eklemek için \"Yeni\" düğmesine tıklayın.";

        /// <summary>Silmeden önce sorulan soru. Alt sınıf (ör. bağlı kayıtları uyarmak için) ezebilir.</summary>
        protected virtual string SilmeSorusu(T kayit) =>
            $"\"{KayitAdi(kayit)}\" kaydını silmek istediğinize emin misiniz?\nBu işlem geri alınamaz.";

        /// <summary>
        /// null değilse ekran kullanılamaz: liste boş kalır, düğmeler kilitlenir ve bu mesaj gösterilir
        /// (ör. yönetici olmayan kullanıcı için). Alt sınıf yetki kuralını burada tanımlar.
        /// </summary>
        protected virtual string? ErisimEngeli => null;

        /// <summary>
        /// Yeni kayıt şu an eklenemiyorsa nedenini döndürür (ör. "önce bir proje oluşturun"); form hiç açılmaz,
        /// kullanıcı yönlendirici bir uyarı görür. Varsayılan: engel yok.
        /// </summary>
        protected virtual string? YeniKayitEngeli => null;

        /// <summary>
        /// false ise ekran salt okunur olur: kayıtlar listelenir ama Yeni/Düzenle/Sil kilitlidir
        /// (ör. yönetici olmayan kullanıcı için model kataloğu). Varsayılan: herkes değiştirebilir.
        /// </summary>
        protected virtual bool DegisiklikYapilabilir => true;

        /// <summary>
        /// Kayıt SİLİNEMEZSE nedenini açıklayan Türkçe mesajı döndürür; silinebiliyorsa null.
        /// Bu kontrol onay sorusundan ÖNCE yapılır: silinemeyecek bir kayıt için kullanıcıya
        /// "emin misiniz?" diye sorulmaz, doğrudan nedeni söylenir. Tüm ekranlarda aynı kural geçerlidir.
        /// Varsayılan: engel yok. Bağlı kaydı veya iş kuralı olan ekranlar bunu ezer.
        /// </summary>
        protected virtual Task<string?> SilmeEngeliniBulAsync(T kayit) => Task.FromResult<string?>(null);

        /// <summary>
        /// Silme adımı. Varsayılan: doğrudan repository. Silmeden önce iş kuralı gerekiyorsa
        /// (ör. kullanıcı kendini silemez) alt sınıf bunu ezip servisi çağırır.
        /// </summary>
        protected virtual Task KayitSilAsync(T kayit) => Repository.SilAsync(kayit.Id);

        /// <summary>Verileri repository'den alır. Alt sınıf filtre/sıralama için ezebilir.</summary>
        protected virtual Task<List<T>> VeriGetirAsync() => Repository.ListeleAsync();

        // ------------------------------------------------ Ortak akış

        bool _baslatildi;

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_baslatildi) return;
            _baslatildi = true;

            Liste.Baslik = Baslik;
            Liste.BosListeMesaji = BosListeMesaji;
            SutunlariTanimla();

            Liste.SadeceOkunur = !DegisiklikYapilabilir;

            if (ErisimEngeli is { } engel)
            {
                Liste.BosListeMesaji = engel;
                Liste.VeriKaynagiAta(new List<T>());
                Liste.Mesgul(true);   // tüm düğmeler kilitli kalır
                return;
            }
            await YenileAsync();
        }

        protected T? SeciliKayit => Liste.SeciliSatir as T;

        protected async Task YenileAsync(int? seciliId = null)
        {
            Liste.Mesgul(true);
            try
            {
                seciliId ??= SeciliKayit?.Id;
                var veri = await VeriGetirAsync();
                Liste.VeriKaynagiAta(veri, seciliId);
            }
            catch (VeriErisimException ex)
            {
                Liste.VeriKaynagiAta(new List<T>());
                Hata("Liste yüklenemedi", ex.Message);
            }
            catch (Exception ex)
            {
                Liste.VeriKaynagiAta(new List<T>());
                Hata("Liste yüklenemedi", $"Beklenmeyen bir hata oluştu: {ex.Message}");
            }
            finally
            {
                Liste.Mesgul(false);
            }
        }

        async Task YeniAsync()
        {
            if (YeniKayitEngeli is { } engel)
            {
                Uyari(engel);
                return;
            }
            using var dialog = YeniDialogOlustur();
            if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            {
                await YenileAsync(dialog.KaydedilenId);   // yeni kayıt (Id biliniyorsa) seçili gelsin
                await YeniKayitEklendiAsync(dialog);
            }
        }

        /// <summary>
        /// Yeni kayıt eklenip liste yenilendikten sonra çalışır. Varsayılan: hiçbir şey yapmaz.
        /// Alt sınıf ek bir adım isterse ezer (ör. Öneriler ekranı yeni önerinin kartını açar).
        /// </summary>
        protected virtual Task YeniKayitEklendiAsync(KayitDialogu dialog) => Task.CompletedTask;

        async Task DuzenleAsync()
        {
            var secili = SeciliKayit;
            if (secili is null) return;

            // Listedeki nesne eski olabilir; düzenlemeden önce veritabanından taze halini al.
            T? taze;
            try { taze = await Repository.GetirAsync(secili.Id); }
            catch (VeriErisimException ex) { Hata("Kayıt açılamadı", ex.Message); return; }

            if (taze is null)
            {
                Uyari("Bu kayıt artık yok. Başka bir yerden silinmiş olabilir; liste yenileniyor.");
                await YenileAsync();
                return;
            }

            using var dialog = DuzenleDialogOlustur(taze);
            if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
                await YenileAsync(secili.Id);
        }

        async Task SilAsync()
        {
            var secili = SeciliKayit;
            if (secili is null) return;

            // 1) Önce silinebilir mi diye bak. Silinemiyorsa onay sorma, nedenini söyle.
            try
            {
                var engel = await SilmeEngeliniBulAsync(secili);
                if (engel is not null)
                {
                    Uyari(engel);
                    return;
                }
            }
            catch (Exception ex) when (ex is VeriErisimException or IsKuraliException)
            {
                Uyari(ex.Message);
                return;
            }
            catch (Exception ex)
            {
                Hata("Silme kontrolü yapılamadı", $"Beklenmeyen bir hata oluştu: {ex.Message}");
                return;
            }

            // 2) Silinebiliyorsa kullanıcıdan onay al.
            var cevap = XtraMessageBox.Show(FindForm(), SilmeSorusu(secili), "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (cevap != DialogResult.Yes) return;

            try
            {
                await KayitSilAsync(secili);
            }
            catch (Exception ex) when (ex is VeriErisimException or IsKuraliException)
            {
                // Normalde engel onaydan önce yakalanır; buraya yalnızca onay beklerken araya giren değişiklikler düşer
                // (ör. kayıt başka yerden silindi, bağlı kayıt eklendi).
                Uyari(ex.Message);
                return;
            }
            catch (Exception ex)
            {
                Hata("Silinemedi", $"Beklenmeyen bir hata oluştu: {ex.Message}");
                return;
            }
            await YenileAsync();
        }

        // ------------------------------------------------ Mesaj yardımcıları

        protected void Uyari(string mesaj) =>
            XtraMessageBox.Show(FindForm(), mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        protected void Hata(string baslik, string mesaj) =>
            XtraMessageBox.Show(FindForm(), mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);

        protected void Bilgi(string mesaj) =>
            XtraMessageBox.Show(FindForm(), mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
