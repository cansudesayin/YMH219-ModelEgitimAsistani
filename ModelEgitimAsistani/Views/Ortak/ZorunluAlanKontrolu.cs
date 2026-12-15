using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// Zorunlu alanları denetler: boş olanın yanında uyarı simgesi gösterir, ilk boş alana odaklanır.
    /// Giriş ekranı ve tüm ekle/düzenle pencereleri aynı sınıfı kullanır (kompozisyon; kod tekrarı yok).
    ///
    /// Not: DevExpress'in DXValidationProvider'ı doğrulamayı yapıyor ama bu projede uyarı simgesini çizmedi;
    /// bu yüzden simgeyi doğrudan çizen DXErrorProvider kullanılıyor.
    /// </summary>
    public sealed class ZorunluAlanKontrolu
    {
        readonly DXErrorProvider _saglayici;
        readonly List<(Control Kontrol, string Mesaj)> _alanlar = [];

        public ZorunluAlanKontrolu(ContainerControl kapsayici)
        {
            _saglayici = new DXErrorProvider { ContainerControl = kapsayici };
        }

        /// <summary>Zorunlu bir alan kaydeder. Kullanıcı yazmaya başlayınca uyarı kendiliğinden kalkar.</summary>
        public void Ekle(Control kontrol, string mesaj)
        {
            _alanlar.Add((kontrol, mesaj));
            if (kontrol is BaseEdit duzenleyici)
                duzenleyici.EditValueChanged += (_, _) => _saglayici.SetError(kontrol, string.Empty);
            else
                kontrol.TextChanged += (_, _) => _saglayici.SetError(kontrol, string.Empty);
        }

        /// <summary>Tüm zorunlu alanlar doluysa true. Boş olanlara uyarı simgesi koyar ve ilkine odaklanır.</summary>
        public bool Dogrula()
        {
            Control? ilkBos = null;
            foreach (var (kontrol, mesaj) in _alanlar)
            {
                if (Bos(kontrol))
                {
                    _saglayici.SetError(kontrol, mesaj, ErrorType.Warning);
                    ilkBos ??= kontrol;
                }
                else
                {
                    _saglayici.SetError(kontrol, string.Empty);
                }
            }
            ilkBos?.Focus();
            return ilkBos is null;
        }

        /// <summary>Belirli bir alanı (ör. sunucu tarafı doğrulama hatası sonrası) işaretler.</summary>
        public void HataGoster(Control kontrol, string mesaj) =>
            _saglayici.SetError(kontrol, mesaj, ErrorType.Warning);

        public void Temizle() => _saglayici.ClearErrors();

        static bool Bos(Control kontrol) => kontrol is BaseEdit duzenleyici
            ? duzenleyici.EditValue is null or DBNull || (duzenleyici.EditValue is string s && string.IsNullOrWhiteSpace(s))
            : string.IsNullOrWhiteSpace(kontrol.Text);
    }
}
