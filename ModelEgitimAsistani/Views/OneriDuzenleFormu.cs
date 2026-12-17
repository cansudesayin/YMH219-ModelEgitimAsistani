using DevExpress.Utils;
using DevExpress.XtraEditors;
using ModelEgitimAsistani.Domain;
using ModelEgitimAsistani.Services;
using ModelEgitimAsistani.Views.Ortak;
using static ModelEgitimAsistani.Views.Ortak.KartYardimcisi;

namespace ModelEgitimAsistani.Views
{
    /// <summary>
    /// Önerilen LoRA ayarlarını elle değiştirme penceresi (<see cref="KayitDialogu"/>'ndan türer; CRUD: güncelle).
    /// Asıl doğrulama <see cref="LoraAyarlari"/> yapıcısındadır (aralıklar). Alan başlıkları domain'in hata mesajlarındaki
    /// alan adlarıyla AYNIDIR; böylece hatalı değer doğru kutuda işaretlenir.
    /// </summary>
    public class OneriDuzenleFormu : KayitDialogu
    {
        readonly OneriServisi _servis;
        readonly Oneri _oneri;

        readonly SpinEdit _rank = TamSayi(1, 256, 4);
        readonly SpinEdit _alpha = TamSayi(1, 512, 4);
        readonly SpinEdit _dropout = Ondalik(0, 0.5m, 0.05m, "0.##");
        readonly SpinEdit _ogrenmeOrani = Ondalik(0.000001m, 0.01m, 0.00005m, "0.######");
        readonly SpinEdit _batch = TamSayi(1, 128, 1);
        readonly SpinEdit _birikim = TamSayi(1, 64, 1);
        readonly SpinEdit _epoch = TamSayi(1, 20, 1);
        readonly SpinEdit _diziUzunlugu = TamSayi(128, 32_768, 256);
        readonly CheckEdit _qlora = new() { Text = "QLoRA (4-bit) kullan" };
        readonly TextEdit _moduller = new();

        public OneriDuzenleFormu(OneriServisi servis, Oneri oneri)
            : base("Öneri Ayarlarını Düzenle", genislik: 560)
        {
            _servis = servis;
            _oneri = oneri;
            _moduller.Properties.MaxLength = 200;

            var bilgi = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = $"<b>{Html(oneri.QwenModel?.Ad)}</b> · {Html(oneri.VeriSeti?.Ad)}<br>" +
                       $"<color={GriHtml}>{oneri.Strateji.GorunenAd()} öneri · {oneri.OlusturmaTarihi:g}</color>",
            };
            bilgi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            AlanEkle("Öneri", bilgi, yukseklik: 64);   // başlık + iki satır

            var a = oneri.Ayarlar;
            _rank.Value = a.Rank;
            _alpha.Value = a.Alpha;
            _dropout.Value = (decimal)a.Dropout;
            _ogrenmeOrani.Value = (decimal)a.OgrenmeOrani;
            _batch.Value = a.BatchBoyutu;
            _birikim.Value = a.GradyanBirikimi;
            _epoch.Value = a.EpochSayisi;
            _diziUzunlugu.Value = a.MaksimumDiziUzunlugu;
            _qlora.Checked = a.QLoraKullan;
            _moduller.Text = a.HedefModuller;

            // Başlıklar domain'deki alan adlarıyla aynı (ör. "LoRA rank (r)").
            var rankOgesi = AlanEkle("LoRA rank (r)", _rank, zorunlu: true);
            AlanEkle("LoRA alpha", _alpha, zorunlu: true, yanina: rankOgesi);
            var lrOgesi = AlanEkle("Öğrenme oranı", _ogrenmeOrani, zorunlu: true);
            AlanEkle("LoRA dropout", _dropout, zorunlu: true, yanina: lrOgesi);
            var batchOgesi = AlanEkle("Batch boyutu", _batch, zorunlu: true);
            AlanEkle("Gradyan birikimi", _birikim, zorunlu: true, yanina: batchOgesi);
            var epochOgesi = AlanEkle("Epoch sayısı", _epoch, zorunlu: true);
            AlanEkle("Maksimum dizi uzunluğu", _diziUzunlugu, zorunlu: true, yanina: epochOgesi);
            AlanEkle("Yöntem", _qlora);
            AlanEkle("Hedef modüller", _moduller, zorunlu: true);
            IpucuEkle("Virgülle ayrılmış katman adları, ör. q_proj,k_proj,v_proj,o_proj. Kayıttan sonra öneri kartında \"elle değiştirildi\" notu görünür.");

            HataAlaniEsle("QLoRA", _qlora);   // servis "QLoRA gerekli" hatasını bu adla verir
        }

        protected override Task KaydetAsync()
        {
            // Yeni değer nesnesi oluşturulur; aralık dışı değerde yapıcı DogrulamaException fırlatır.
            var yeni = new LoraAyarlari(
                (int)_rank.Value, (int)_alpha.Value, (double)_dropout.Value, (double)_ogrenmeOrani.Value,
                (int)_batch.Value, (int)_birikim.Value, (int)_epoch.Value, (int)_diziUzunlugu.Value,
                _qlora.Checked, _moduller.Text);
            return _servis.AyarlariGuncelleAsync(_oneri.Id, yeni);
        }

        static SpinEdit TamSayi(int enAz, int enFazla, int artis)
        {
            var s = new SpinEdit();
            s.Properties.IsFloatValue = false;
            s.Properties.MinValue = enAz;
            s.Properties.MaxValue = enFazla;
            s.Properties.Increment = artis;
            return s;
        }

        static SpinEdit Ondalik(decimal enAz, decimal enFazla, decimal artis, string bicim)
        {
            var s = new SpinEdit();
            s.Properties.IsFloatValue = true;
            s.Properties.MinValue = enAz;
            s.Properties.MaxValue = enFazla;
            s.Properties.Increment = artis;
            s.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            s.Properties.DisplayFormat.FormatString = bicim;
            s.Properties.EditFormat.FormatType = FormatType.Numeric;
            s.Properties.EditFormat.FormatString = bicim;
            return s;
        }
    }
}
