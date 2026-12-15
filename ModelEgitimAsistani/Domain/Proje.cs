using System.ComponentModel.DataAnnotations.Schema;

namespace ModelEgitimAsistani.Domain
{
    /// <summary>
    /// Bir kullanıcının ince ayar (fine-tuning) projesi (Projeler tablosu).
    /// İlişkiler: Kullanici (N-1), VeriSetleri (1-N).
    /// </summary>
    public class Proje : Varlik
    {
        private Proje() { }

        public Proje(string ad, string? aciklama, int kullaniciId)
        {
            Guncelle(ad, aciklama, kullaniciId);
        }

        public string Ad { get; private set; } = string.Empty;
        public string? Aciklama { get; private set; }

        /// <summary>Yabancı anahtar: projenin sahibi.</summary>
        public int KullaniciId { get; private set; }
        public Kullanici? Kullanici { get; private set; }

        public ICollection<VeriSeti> VeriSetleri { get; private set; } = new List<VeriSeti>();

        /// <summary>Projeye bağlı veri seti sayısı (hesaplanan; sütunu yoktur). Liste ve silme uyarısında kullanılır.</summary>
        [NotMapped]
        public int VeriSetiSayisi => VeriSetleri.Count;

        public void Guncelle(string ad, string? aciklama, int kullaniciId)
        {
            Ad = Dogrula.ZorunluMetin(ad, "Proje adı", enAz: 3, enFazla: 100);
            Aciklama = Dogrula.SecimliMetin(aciklama, "Açıklama", 500);
            KullaniciId = Dogrula.Secilmis(kullaniciId, "kullanıcı");
        }

        public override string ToString() => Ad;
    }
}
