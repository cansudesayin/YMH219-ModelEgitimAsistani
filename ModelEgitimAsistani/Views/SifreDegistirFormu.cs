using DevExpress.XtraEditors;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services.Kimlik;
using ModelEgitimAsistani.Views.Ortak;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Oturum açan kullanıcının kendi şifresini değiştirdiği pencere (şeritteki "Şifremi Değiştir").
    /// Mevcut şifre doğrulanır; yeni şifre iki kez girilir.
    /// </summary>
    public class SifreDegistirFormu : KayitDialogu
    {
        readonly KullaniciServisi _servis;
        readonly OturumBilgisi _oturum;

        readonly TextEdit _mevcutSifre = new();
        readonly TextEdit _yeniSifre = new();
        readonly TextEdit _yeniSifreTekrar = new();

        public SifreDegistirFormu(KullaniciServisi servis, OturumBilgisi oturum) : base("Şifremi Değiştir", genislik: 440)
        {
            _servis = servis;
            _oturum = oturum;

            foreach (var kutu in new[] { _mevcutSifre, _yeniSifre, _yeniSifreTekrar })
            {
                kutu.Properties.UseSystemPasswordChar = true;
                kutu.Properties.MaxLength = 100;
            }

            AlanEkle("Mevcut şifre", _mevcutSifre, zorunlu: true);
            AlanEkle("Yeni şifre", _yeniSifre, zorunlu: true);
            AlanEkle("Yeni şifre (tekrar)", _yeniSifreTekrar, zorunlu: true);
            IpucuEkle("Yeni şifre en az 6 karakter olmalıdır.");

            // Kullanıcı sınıfı "Şifre" adıyla hata verir; formdaki alan "Yeni şifre" olduğu için elle eşlenir.
            HataAlaniEsle("Şifre", _yeniSifre);
        }

        protected override async Task KaydetAsync()
        {
            var kullanici = _oturum.AktifKullanici
                ?? throw new IsKuraliException("Oturum açık olmadığı için şifre değiştirilemez.");

            if (_yeniSifre.Text != _yeniSifreTekrar.Text)
                throw new DogrulamaException("Yeni şifre ile tekrarı aynı değil.", "Yeni şifre (tekrar)");

            await _servis.SifreDegistirAsync(kullanici.Id, _mevcutSifre.Text, _yeniSifre.Text);
        }
    }
}
