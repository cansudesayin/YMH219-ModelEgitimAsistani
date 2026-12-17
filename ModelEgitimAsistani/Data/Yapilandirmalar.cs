using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModelEgitimAsistani.Domain;

namespace ModelEgitimAsistani.Data
{
    // Her sınıf IEntityTypeConfiguration<T> ARAYÜZÜNÜ uygular (interface implementation).
    // AppDbContext bunları otomatik bulur. Tablo adları Türkçe, ilişkiler ve silme kuralları burada.
    //
    // Silme kuralları:
    //  - Restrict: bağlı kayıt varken silinemez (kullanıcıya uyarı gösterilir).
    //  - Cascade : üst kayıt silinince bağlı kayıtlar da silinir.

    public class KullaniciYapilandirmasi : IEntityTypeConfiguration<Kullanici>
    {
        public void Configure(EntityTypeBuilder<Kullanici> b)
        {
            b.ToTable("Kullanicilar");
            // NOCASE: "Admin" ile "admin" aynı kullanıcı adı sayılır (giriş ve benzersizlik kontrolünde).
            b.Property(k => k.KullaniciAdi).IsRequired().HasMaxLength(50).UseCollation("NOCASE");
            b.HasIndex(k => k.KullaniciAdi).IsUnique();
            b.Property(k => k.AdSoyad).IsRequired().HasMaxLength(100);
            b.Property(k => k.Eposta).HasMaxLength(150);
            b.Property(k => k.SifreHash).IsRequired().HasMaxLength(200);

            // Projesi olan kullanıcı silinemez.
            b.HasMany(k => k.Projeler)
             .WithOne(p => p.Kullanici)
             .HasForeignKey(p => p.KullaniciId)
             .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ProjeYapilandirmasi : IEntityTypeConfiguration<Proje>
    {
        public void Configure(EntityTypeBuilder<Proje> b)
        {
            b.ToTable("Projeler");
            b.Property(p => p.Ad).IsRequired().HasMaxLength(100);
            b.Property(p => p.Aciklama).HasMaxLength(500);

            // Proje silinince veri setleri de silinir.
            b.HasMany(p => p.VeriSetleri)
             .WithOne(v => v.Proje)
             .HasForeignKey(v => v.ProjeId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class VeriSetiYapilandirmasi : IEntityTypeConfiguration<VeriSeti>
    {
        public void Configure(EntityTypeBuilder<VeriSeti> b)
        {
            b.ToTable("VeriSetleri");
            b.Property(v => v.Ad).IsRequired().HasMaxLength(100);
            b.Property(v => v.DosyaYolu).IsRequired().HasMaxLength(500);
            b.Property(v => v.Dil).HasMaxLength(30);
            b.Property(v => v.AnalizOzeti).HasMaxLength(2000);

            b.HasMany(v => v.Oneriler)
             .WithOne(o => o.VeriSeti)
             .HasForeignKey(o => o.VeriSetiId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class QwenModelYapilandirmasi : IEntityTypeConfiguration<QwenModel>
    {
        public void Configure(EntityTypeBuilder<QwenModel> b)
        {
            b.ToTable("Modeller");
            b.Property(m => m.Ad).IsRequired().HasMaxLength(100).UseCollation("NOCASE");
            b.HasIndex(m => m.Ad).IsUnique();
            b.Property(m => m.Aile).IsRequired().HasMaxLength(50);
            b.Property(m => m.HuggingFaceId).IsRequired().HasMaxLength(150);
            b.Property(m => m.OllamaEtiketi).HasMaxLength(100);
            b.Property(m => m.Lisans).IsRequired().HasMaxLength(50);
            b.Property(m => m.Aciklama).HasMaxLength(500);

            // Bir model hakkında öneri varsa model katalogdan silinemez (pasif yapılabilir).
            b.HasMany(m => m.Oneriler)
             .WithOne(o => o.QwenModel)
             .HasForeignKey(o => o.QwenModelId)
             .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class OneriYapilandirmasi : IEntityTypeConfiguration<Oneri>
    {
        public void Configure(EntityTypeBuilder<Oneri> b)
        {
            b.ToTable("Oneriler");
            b.Property(o => o.Gerekce).IsRequired().HasMaxLength(4000);
            b.Property(o => o.StratejiNotu).HasMaxLength(500);
            b.Property(o => o.YapayZekaModeli).HasMaxLength(100);

            // LoraAyarlari ayrı tablo DEĞİL; Oneriler tablosunda Lora_* sütunları olarak saklanır.
            b.OwnsOne(o => o.Ayarlar, lora =>
            {
                lora.Property(l => l.Rank).HasColumnName("Lora_Rank");
                lora.Property(l => l.Alpha).HasColumnName("Lora_Alpha");
                lora.Property(l => l.Dropout).HasColumnName("Lora_Dropout");
                lora.Property(l => l.OgrenmeOrani).HasColumnName("Lora_OgrenmeOrani");
                lora.Property(l => l.BatchBoyutu).HasColumnName("Lora_BatchBoyutu");
                lora.Property(l => l.GradyanBirikimi).HasColumnName("Lora_GradyanBirikimi");
                lora.Property(l => l.EpochSayisi).HasColumnName("Lora_EpochSayisi");
                lora.Property(l => l.MaksimumDiziUzunlugu).HasColumnName("Lora_MaksDiziUzunlugu");
                lora.Property(l => l.QLoraKullan).HasColumnName("Lora_QLora");
                lora.Property(l => l.HedefModuller).HasColumnName("Lora_HedefModuller").HasMaxLength(200);
                lora.Ignore(l => l.EtkinBatchBoyutu);
            });
            b.Navigation(o => o.Ayarlar).IsRequired();

            b.HasMany(o => o.EgitimIsleri)
             .WithOne(e => e.Oneri)
             .HasForeignKey(e => e.OneriId)
             .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class TrainingJobYapilandirmasi : IEntityTypeConfiguration<TrainingJob>
    {
        public void Configure(EntityTypeBuilder<TrainingJob> b)
        {
            b.ToTable("EgitimIsleri");
            b.Property(e => e.Ad).IsRequired().HasMaxLength(100);
            b.HasIndex(e => e.Durum);
        }
    }
}
