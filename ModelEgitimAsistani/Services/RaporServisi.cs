using ModelEgitimAsistani.Raporlar;

namespace ModelEgitimAsistani.Services
{
    /// <summary>
    /// Raporların verisini hazırlar. Kendi sorgusu yoktur: diğer servislerin <c>ListeleAsync</c> metotlarını kullanır
    /// (BİLEŞİM); böylece yetki kuralı (kullanıcı yalnızca kendi projelerini, yönetici hepsini görür) tek yerde kalır.
    /// Rapor listesi DI'dan gelir (<c>IEnumerable&lt;Rapor&gt;</c>): yeni rapor = yeni alt sınıf + DI satırı.
    /// </summary>
    public class RaporServisi(
        ProjeServisi projeler, VeriSetiServisi veriSetleri, OneriServisi oneriler, EgitimServisi egitimler, IEnumerable<Rapor> raporlar)
    {
        /// <summary>Ekrandaki "Rapor" listesi (DI'a kayıt sırasıyla).</summary>
        public IReadOnlyList<Rapor> Raporlar { get; } = raporlar.ToList();

        /// <summary>Tüm raporların kullandığı veriyi tek seferde yükler (filtre değişince yeniden yüklemeye gerek yok).</summary>
        public async Task<RaporKaynagi> KaynakGetirAsync() => new(
            await projeler.ListeleAsync(),
            await veriSetleri.ListeleAsync(),
            await oneriler.ListeleAsync(),
            await egitimler.ListeleAsync());
    }
}
