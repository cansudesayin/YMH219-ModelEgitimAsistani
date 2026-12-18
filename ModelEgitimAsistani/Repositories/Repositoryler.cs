using Microsoft.EntityFrameworkCore;
using ModelEgitimAsistani.Data;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Repositories
{
    // Her tablo için Repository<T>'den türeyen küçük sınıflar.
    // Yalnızca o tabloya özgü olan kısımları EZERLER (override): ilişkiler, sıralama, hata mesajları.
    // Ortak CRUD kodu taban sınıfta bir kez yazılmıştır (kod tekrarı yok).

    public class KullaniciRepository(IDbContextFactory<AppDbContext> f) : Repository<Kullanici>(f)
    {
        protected override string VarlikAdi => "Kullanıcı";

        protected override IQueryable<Kullanici> Sirala(IQueryable<Kullanici> sorgu) =>
            sorgu.OrderBy(k => k.AdSoyad);

        protected override string SilmeEngeliMesaji =>
            "Bu kullanıcının projeleri olduğu için silinemez.\nÖnce projelerini silin ya da kullanıcıyı pasif yapın.";

        protected override string TekrarKayitMesaji =>
            "Bu kullanıcı adı zaten kullanılıyor. Lütfen başka bir kullanıcı adı seçin.";
    }

    public class ProjeRepository(IDbContextFactory<AppDbContext> f) : Repository<Proje>(f)
    {
        protected override string VarlikAdi => "Proje";

        protected override IQueryable<Proje> IliskileriEkle(IQueryable<Proje> sorgu) =>
            sorgu.Include(p => p.Kullanici)
                 .Include(p => p.VeriSetleri);
    }

    public class VeriSetiRepository(IDbContextFactory<AppDbContext> f) : Repository<VeriSeti>(f)
    {
        protected override string VarlikAdi => "Veri seti";

        protected override IQueryable<VeriSeti> IliskileriEkle(IQueryable<VeriSeti> sorgu) =>
            sorgu.Include(v => v.Proje)
                 .Include(v => v.Oneriler);   // silme uyarısında bağlı öneri sayısı için

        protected override IQueryable<VeriSeti> Sirala(IQueryable<VeriSeti> sorgu) =>
            sorgu.OrderBy(v => v.Proje!.Ad).ThenBy(v => v.Ad);
    }

    public class QwenModelRepository(IDbContextFactory<AppDbContext> f) : Repository<QwenModel>(f)
    {
        protected override string VarlikAdi => "Model";

        // Katalog, aileye ve boyuta göre sıralı görünsün.
        protected override IQueryable<QwenModel> Sirala(IQueryable<QwenModel> sorgu) =>
            sorgu.OrderBy(m => m.Aile).ThenBy(m => m.ParametreMilyar);

        protected override string SilmeEngeliMesaji =>
            "Bu model için yapılmış öneriler olduğu için katalogdan silinemez.\nBunun yerine modeli pasif yapabilirsiniz.";

        protected override string TekrarKayitMesaji =>
            "Katalogda aynı ada sahip bir model zaten var.";
    }

    public class OneriRepository(IDbContextFactory<AppDbContext> f) : Repository<Oneri>(f)
    {
        protected override string VarlikAdi => "Öneri";

        protected override IQueryable<Oneri> IliskileriEkle(IQueryable<Oneri> sorgu) =>
            sorgu.Include(o => o.VeriSeti).ThenInclude(v => v!.Proje)   // listede proje adı ve yetki için
                 .Include(o => o.QwenModel)
                 .Include(o => o.EgitimIsleri);                          // silme uyarısında bağlı iş sayısı için

        // En yeni öneri en üstte.
        protected override IQueryable<Oneri> Sirala(IQueryable<Oneri> sorgu) =>
            sorgu.OrderByDescending(o => o.OlusturmaTarihi).ThenByDescending(o => o.Id);
    }

    public class EgitimIsiRepository(IDbContextFactory<AppDbContext> f) : Repository<TrainingJob>(f)
    {
        protected override string VarlikAdi => "Eğitim işi";

        protected override IQueryable<TrainingJob> IliskileriEkle(IQueryable<TrainingJob> sorgu) =>
            sorgu.Include(e => e.Oneri).ThenInclude(o => o!.QwenModel)
                 .Include(e => e.Oneri).ThenInclude(o => o!.VeriSeti).ThenInclude(v => v!.Proje);   // yetki ve listedeki proje adı için

        // En yeni iş en üstte.
        protected override IQueryable<TrainingJob> Sirala(IQueryable<TrainingJob> sorgu) =>
            sorgu.OrderByDescending(e => e.OlusturmaTarihi).ThenByDescending(e => e.Id);
    }
}
