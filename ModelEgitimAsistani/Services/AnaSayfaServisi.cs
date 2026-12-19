using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services.Kimlik;

namespace ModelEgitimAsistani.Services
{
    /// <summary>Son işlemler listesindeki işlemin türü (ekranda rozet ve hangi ekrana gidileceği buna göre).</summary>
    public enum SonIslemTuru { Proje, VeriSeti, Analiz, Oneri, EgitimOlusturuldu, EgitimBasladi, EgitimBitti, DisaAktarim }

    /// <summary>Ana sayfadaki "Son işlemler" listesinin bir satırı.</summary>
    public sealed record SonIslem(DateTime Zaman, SonIslemTuru Tur, string Aciklama);

    /// <summary>Grafiklerdeki bir dilim / çubuk.</summary>
    public sealed record GrafikDegeri(string Ad, int Sayi);

    /// <summary>Ana sayfanın tüm verisi tek seferde (değiştirilemez). Ekran yalnızca bunu gösterir, hesap yapmaz.</summary>
    public sealed record AnaSayfaOzeti(
        int ProjeSayisi,
        string? EnYeniProje,
        int VeriSetiSayisi,
        int AnalizEdilenVeriSeti,
        int OneriSayisi,
        int YapayZekaOnerisi,
        int BekleyenEgitim,
        int CalisanEgitim,
        int TamamlananEgitim,
        double? OrtalamaKayipDususu,           // biten eğitimlerde başlangıçtan sona loss düşüşü (%), yoksa null
        IReadOnlyList<GrafikDegeri> ModelDagilimi,
        IReadOnlyList<SonIslem> SonIslemler)
    {
        public int ToplamEgitim => BekleyenEgitim + CalisanEgitim + TamamlananEgitim;
        public bool HicVeriYok => ProjeSayisi == 0;
    }

    /// <summary>
    /// Ana sayfa özetini hazırlar. Kendi sorgusu yoktur: diğer servislerin <c>ListeleAsync</c> metotlarını kullanır
    /// (BİLEŞİM / composition). Böylece yetki kuralı tek yerde kalır: yönetici her şeyi, kullanıcı yalnızca kendi
    /// projelerindeki kayıtları görür.
    /// </summary>
    public class AnaSayfaServisi(
        ProjeServisi projeler, VeriSetiServisi veriSetleri, OneriServisi oneriler, EgitimServisi egitimler, OturumBilgisi oturum)
    {
        const int SonIslemSayisi = 12;

        public Kullanici? AktifKullanici => oturum.AktifKullanici;

        public async Task<AnaSayfaOzeti> OzetGetirAsync()
        {
            var p = await projeler.ListeleAsync();
            var v = await veriSetleri.ListeleAsync();
            var o = await oneriler.ListeleAsync();
            var e = await egitimler.ListeleAsync();

            var biten = e.Where(x => x.Durum == EgitimDurumu.Bitti).ToList();
            var dususler = biten.Select(x => x.KayipNoktalari)
                                .Where(n => n.Count > 1 && n[0].Kayip > 0)
                                .Select(n => 100 * (n[0].Kayip - n[^1].Kayip) / n[0].Kayip)
                                .ToList();

            return new AnaSayfaOzeti(
                ProjeSayisi: p.Count,
                EnYeniProje: p.MaxBy(x => x.OlusturmaTarihi)?.Ad,
                VeriSetiSayisi: v.Count,
                AnalizEdilenVeriSeti: v.Count(x => x.AnalizTarihi is not null),
                OneriSayisi: o.Count,
                YapayZekaOnerisi: o.Count(x => x.Strateji == OneriStratejisi.YapayZeka),
                BekleyenEgitim: e.Count(x => x.Durum == EgitimDurumu.Bekliyor),
                CalisanEgitim: e.Count(x => x.Durum == EgitimDurumu.Calisiyor),
                TamamlananEgitim: biten.Count,
                OrtalamaKayipDususu: dususler.Count > 0 ? dususler.Average() : null,
                ModelDagilimi: o.Where(x => x.QwenModel is not null)
                                .GroupBy(x => x.QwenModel!.Ad)
                                .Select(g => new GrafikDegeri(g.Key, g.Count()))
                                .OrderByDescending(g => g.Sayi).ThenBy(g => g.Ad)
                                .Take(5)
                                .ToList(),
                SonIslemler: SonIslemleriTopla(p, v, o, e));
        }

        /// <summary>Kayıtların tarih alanlarından bir zaman çizelgesi çıkarır (ayrı bir "günlük" tablosu gerekmez).</summary>
        static List<SonIslem> SonIslemleriTopla(List<Proje> p, List<VeriSeti> v, List<Oneri> o, List<TrainingJob> e)
        {
            var liste = new List<SonIslem>();
            liste.AddRange(p.Select(x => new SonIslem(x.OlusturmaTarihi, SonIslemTuru.Proje, $"\"{x.Ad}\" projesi oluşturuldu")));
            foreach (var x in v)
            {
                liste.Add(new SonIslem(x.OlusturmaTarihi, SonIslemTuru.VeriSeti, $"\"{x.Ad}\" veri seti eklendi ({x.Format.GorunenAd()})"));
                if (x.AnalizTarihi is DateTime t)
                    liste.Add(new SonIslem(t, SonIslemTuru.Analiz,
                        $"\"{x.Ad}\" analiz edildi: {x.OrnekSayisi} örnek, {x.GorevTuru.GorunenAd()}, {x.Dil}"));
            }
            liste.AddRange(o.Select(x => new SonIslem(x.OlusturmaTarihi, SonIslemTuru.Oneri,
                $"\"{x.VeriSeti?.Ad}\" için {x.QwenModel?.Ad} önerildi ({x.StratejiEtiketi})")));
            foreach (var x in e)
            {
                liste.Add(new SonIslem(x.OlusturmaTarihi, SonIslemTuru.EgitimOlusturuldu, $"\"{x.Ad}\" eğitim işi oluşturuldu ({x.ModAdi})"));
                if (x.Durum == EgitimDurumu.Calisiyor && x.BaslangicTarihi is DateTime b)
                    liste.Add(new SonIslem(b, SonIslemTuru.EgitimBasladi, $"\"{x.Ad}\" eğitimi sürüyor (%{x.IlerlemeYuzdesiTam})"));
                if (x.Durum == EgitimDurumu.Bitti && x.BitisTarihi is DateTime bt)
                {
                    var n = x.KayipNoktalari;
                    liste.Add(new SonIslem(bt, SonIslemTuru.EgitimBitti,
                        $"\"{x.Ad}\" eğitimi tamamlandı" + (n.Count > 1 ? $": loss {n[0].Kayip:0.00} → {n[^1].Kayip:0.00}" : "")));
                }
                if (x.DisaAktarmaTarihi is DateTime d)
                    liste.Add(new SonIslem(d, SonIslemTuru.DisaAktarim, $"\"{x.Ad}\" Google Colab için dışa aktarıldı"));
            }
            return liste.OrderByDescending(x => x.Zaman).Take(SonIslemSayisi).ToList();
        }

        /// <summary>"az önce", "5 dk önce", "dün 14:20" gibi göreli zaman metni.</summary>
        public static string GoreceZaman(DateTime zaman, DateTime? simdi = null)
        {
            var su = simdi ?? DateTime.Now;
            var fark = su - zaman;
            if (fark < TimeSpan.FromMinutes(1)) return "az önce";
            if (fark < TimeSpan.FromHours(1)) return $"{(int)fark.TotalMinutes} dk önce";
            if (zaman.Date == su.Date) return $"{(int)fark.TotalHours} sa önce";
            if (zaman.Date == su.Date.AddDays(-1)) return $"dün {zaman:HH:mm}";
            return zaman.ToString("dd.MM.yyyy HH:mm");
        }
    }
}
