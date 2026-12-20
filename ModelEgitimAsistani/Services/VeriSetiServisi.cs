using ModelEgitimAsistani.Analiz;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Repositories;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Veri seti iş kuralları ve yetki:
    ///  - Yönetici tüm veri setlerini, diğer kullanıcılar yalnızca KENDİ projelerindeki veri setlerini görür/yönetir.
    ///  - Dosya diskte bulunmalı, okunabilmeli ve en fazla <see cref="EnBuyukDosyaMb"/> MB olmalı.
    ///  - Aynı dosya aynı projeye iki kez eklenemez.
    ///  - Analiz: dosya uzantısına göre <see cref="AnalyzerFactory"/> uygun analizciyi üretir, sonuç veri setine yazılır.
    /// Dosya işlemleri try/catch ile sarılır; kullanıcıya Türkçe mesaj döner.
    /// </summary>
    public class VeriSetiServisi(IRepository<VeriSeti> veriSetleri, IRepository<Proje> projeler, OturumBilgisi oturum,
                                 AnalyzerFactory analizciFabrikasi)
    {
        /// <summary>Simülasyon amaçlı masaüstü uygulaması için makul üst sınır.</summary>
        public const int EnBuyukDosyaMb = 50;

        Kullanici Aktif => oturum.AktifKullanici
            ?? throw new IsKuraliException("Oturum açık olmadığı için bu işlem yapılamaz.");

        public Task<List<VeriSeti>> ListeleAsync()
        {
            if (oturum.YoneticiMi) return veriSetleri.ListeleAsync();
            var benimId = Aktif.Id;
            return veriSetleri.ListeleAsync(v => v.Proje!.KullaniciId == benimId);
        }

        /// <summary>Formdaki "Proje" listesi: yöneticiye tüm projeler, diğerlerine kendi projeleri.</summary>
        public Task<List<Proje>> ProjeAdaylariniGetirAsync()
        {
            if (oturum.YoneticiMi) return projeler.ListeleAsync();
            var benimId = Aktif.Id;
            return projeler.ListeleAsync(p => p.KullaniciId == benimId);
        }

        public async Task<VeriSeti> EkleAsync(string ad, string dosyaYolu, int projeId)
        {
            var yeni = new VeriSeti(ad, dosyaYolu, projeId);   // önce domain doğrulaması (ad, uzantı, proje)
            await ProjeErisiminiDenetleAsync(projeId, "Yalnızca kendi projelerinize veri seti ekleyebilirsiniz.");
            await TekrariDenetleAsync(yeni.DosyaYolu, projeId, haricId: 0);
            DosyayiDenetle(yeni.DosyaYolu);
            return await veriSetleri.EkleAsync(yeni);
        }

        public async Task GuncelleAsync(int id, string ad, string dosyaYolu, int projeId)
        {
            var mevcut = await MevcutuGetirAsync(id);
            await ProjeErisiminiDenetleAsync(mevcut.ProjeId,        // şimdiki proje bana ait mi
                "Bu veri seti size ait bir projede olmadığı için değiştiremezsiniz.");
            if (projeId != mevcut.ProjeId)
                await ProjeErisiminiDenetleAsync(projeId,           // taşınacağı proje bana ait mi
                    "Veri setini yalnızca kendi projelerinize taşıyabilirsiniz.");

            var dosyaDegisti = !string.Equals(mevcut.DosyaYolu, dosyaYolu?.Trim(), StringComparison.OrdinalIgnoreCase);
            if (dosyaDegisti && !string.IsNullOrWhiteSpace(dosyaYolu))
                DosyayiDenetle(dosyaYolu.Trim());
            await TekrariDenetleAsync(dosyaYolu?.Trim() ?? "", projeId, haricId: id);

            await veriSetleri.GuncelleAsync(id, v => v.Guncelle(ad, dosyaYolu!, projeId));
        }

        /// <summary>Veri seti silinemiyorsa nedenini (Türkçe) döndürür; silinebiliyorsa null.</summary>
        public async Task<string?> SilmeEngeliniBulAsync(int id)
        {
            var mevcut = await MevcutuGetirAsync(id);
            return oturum.YoneticiMi || mevcut.Proje?.KullaniciId == Aktif.Id
                ? null
                : "Bu veri seti size ait bir projede olmadığı için silemezsiniz.";
        }

        public async Task SilAsync(int id)
        {
            var engel = await SilmeEngeliniBulAsync(id);
            if (engel is not null)
                throw new IsKuraliException(engel);
            await veriSetleri.SilAsync(id);
        }

        /// <summary>
        /// Veri setini analiz eder ve sonucu kaydeder. Dosya okuma iş parçacığında (Task.Run) yapılır ki
        /// büyük dosyada arayüz donmasın. Biçim hatası <see cref="AnalizException"/> olarak, Türkçe mesajla gelir.
        /// </summary>
        public async Task<AnalizSonucu> AnalizEtAsync(int id)
        {
            var mevcut = await MevcutuGetirAsync(id);
            await ProjeErisiminiDenetleAsync(mevcut.ProjeId,
                "Bu veri seti size ait bir projede olmadığı için analiz edemezsiniz.");

            // FACTORY + POLİMORFİZM: hangi analizcinin (CSV/JSON/TXT) çalışacağını uzantı belirler;
            // bu satırlar somut sınıfı bilmez, yalnızca soyut DatasetAnalyzer ile konuşur.
            DatasetAnalyzer analizci = analizciFabrikasi.Olustur(mevcut.DosyaYolu);
            AnalizSonucu sonuc;
            try
            {
                sonuc = await Task.Run(() => analizci.Analiz(mevcut.DosyaYolu));
            }
            catch (AnalizException) { throw; }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or OutOfMemoryException)
            {
                throw new AnalizException($"Dosya analiz edilemedi: {ex.Message}");
            }

            await veriSetleri.GuncelleAsync(id, v => v.AnalizSonucunuKaydet(
                sonuc.DosyaBoyutuBayt, sonuc.OrnekSayisi, sonuc.OrtalamaToken, sonuc.MaksimumToken,
                sonuc.Dil, sonuc.GorevTuru, sonuc.OzetMetni()));
            return sonuc;
        }

        /// <summary>
        /// Veri setinin ilk <paramref name="adet"/> örneğini okur (yalnızca görüntü için; hiçbir şey kaydedilmez).
        /// Dosya okunamazsa Türkçe <see cref="AnalizException"/> fırlatır (ör. dosya taşınmış).
        /// </summary>
        public async Task<OkumaSonucu> OnizlemeGetirAsync(VeriSeti veriSeti, int adet = 5)
        {
            DatasetAnalyzer analizci = analizciFabrikasi.Olustur(veriSeti.DosyaYolu);   // FACTORY: biçime uygun analizci
            try
            {
                return await Task.Run(() => analizci.Onizle(veriSeti.DosyaYolu, adet));
            }
            catch (AnalizException) { throw; }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or OutOfMemoryException)
            {
                throw new AnalizException($"Dosya okunamadı: {ex.Message}");
            }
        }

        // ------------------------------------------------------------ yardımcılar

        async Task<VeriSeti> MevcutuGetirAsync(int id) =>
            await veriSetleri.GetirAsync(id)
            ?? throw new VeriErisimException("Veri seti kaydı bulunamadı. Silinmiş olabilir; lütfen listeyi yenileyin.");

        async Task ProjeErisiminiDenetleAsync(int projeId, string yetkiYokMesaji)
        {
            var proje = await projeler.GetirAsync(projeId)
                ?? throw new DogrulamaException("Seçilen proje bulunamadı. Lütfen listeyi yenileyin.", "proje");
            if (!oturum.YoneticiMi && proje.KullaniciId != Aktif.Id)
                throw new IsKuraliException(yetkiYokMesaji);
        }

        /// <summary>Dosya var mı, okunabiliyor mu, boyutu uygun mu? (dosya işlemi → try/catch)</summary>
        static void DosyayiDenetle(string yol)
        {
            try
            {
                var bilgi = new FileInfo(yol);
                if (!bilgi.Exists)
                    throw new DogrulamaException("Dosya bulunamadı. Yolu kontrol edin veya \"...\" düğmesiyle dosyayı yeniden seçin.", "Dosya yolu");
                if (bilgi.Length == 0)
                    throw new DogrulamaException("Dosya boş. İçinde veri olan bir dosya seçin.", "Dosya yolu");
                if (bilgi.Length > EnBuyukDosyaMb * 1024L * 1024L)
                    throw new DogrulamaException($"Dosya çok büyük. En fazla {EnBuyukDosyaMb} MB olabilir.", "Dosya yolu");

                using var _ = bilgi.OpenRead();   // okuma izni var mı / başka programca kilitli mi
            }
            catch (UnauthorizedAccessException)
            {
                throw new DogrulamaException("Dosyayı okuma izniniz yok. Başka bir konuma kopyalayıp yeniden deneyin.", "Dosya yolu");
            }
            catch (IOException ex)
            {
                throw new DogrulamaException($"Dosya açılamadı (başka bir program kullanıyor olabilir): {ex.Message}", "Dosya yolu");
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
            {
                throw new DogrulamaException("Dosya yolu geçersiz karakterler içeriyor.", "Dosya yolu");
            }
        }

        async Task TekrariDenetleAsync(string yol, int projeId, int haricId)
        {
            // SQLite'ta yol karşılaştırması büyük/küçük harf duyarlıdır; Windows yolları duyarsız olduğundan bellekte karşılaştırılır.
            var ayniProjedekiler = await veriSetleri.ListeleAsync(v => v.ProjeId == projeId && v.Id != haricId);
            if (ayniProjedekiler.Any(v => string.Equals(v.DosyaYolu, yol, StringComparison.OrdinalIgnoreCase)))
                throw new IsKuraliException("Bu dosya bu projeye zaten eklenmiş.");
        }
    }
}
