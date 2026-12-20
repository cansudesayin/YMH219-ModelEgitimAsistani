# Yapay Zekâ Destekli Model Eğitim Asistanı

> Nesne Tabanlı Programlama (YMH 219) dersi dönem sonu projesi

Kullanıcının veri setini analiz edip uygun **Qwen** dil modelini ve **LoRA** ince ayar
parametrelerini gerekçesiyle öneren, model eğitim süreçlerini yöneten bir Windows masaüstü uygulaması.

> ⚠️ Uygulama gerçek GPU eğitimi yapmaz. Eğitim simüle edilir ya da Google Colab'da çalıştırılmak
> üzere yapılandırma dosyası dışa aktarılır.

## Özellikler

- Kullanıcı girişi (şifreler hash'lenerek saklanır)
- Ana sayfa: özet kartları, eğitim durumu / öneri yöntemi / model grafikleri ve son işlemler (canlı güncellenir)
- Kullanıcı, proje, veri seti, model kataloğu, öneri ve eğitim işi kayıtları için ekleme, listeleme,
  güncelleme, silme ve raporlama (CRUD)
- CSV / JSON / TXT veri setlerinin otomatik analizi
- Model ve LoRA ayarı önerisi
  - **Yapay zekâ ile:** yerel olarak çalışan Qwen modeli (Ollama)
  - **Kural tabanlı:** Ollama erişilemezse kullanılır; kullanıcıya açıkça bildirilir
- Eğitim işi takibi (Bekliyor → Çalışıyor → Bitti), simülasyon ve Colab'a aktarım
- Raporlar: proje özeti, veri seti analizleri, model önerileri, eğitim işleri; tarih ve proje filtresi,
  alt toplamlar, PDF / Excel'e aktarma ve yazdırma
- Tüm listeler Excel'e / PDF'e aktarılabilir
- Sade masaüstü arayüzü: üstte ekrana özel eylem şeridi, altta yapay zekâ durumu, daraltılabilir sol menü

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil / Platform | C#, .NET 10, Windows Forms |
| Arayüz bileşenleri | DevExpress WinForms v26.1 (Ribbon, Accordion, Grid, Chart, Reports) |
| Veritabanı | SQLite + Entity Framework Core |
| Bağımlılık yönetimi | Microsoft.Extensions.Hosting (Dependency Injection) |
| Yapay zekâ | Ollama (WSL2 Ubuntu) + Qwen2.5 (3B) |

## Kurulum ve çalıştırma

### Gereksinimler
- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (veya .NET 10 destekli sürüm)
- DevExpress WinForms v26.1 (deneme veya lisanslı sürüm kurulu olmalı)
- [Ollama](https://ollama.com) ve `qwen2.5:3b` modeli (yapay zekâ önerileri için; aşağıya bakın)

### Adımlar
```bash
git clone https://github.com/cansudesayin/YMH219-ModelEgitimAsistani.git
cd YMH219-ModelEgitimAsistani
dotnet build YMH219-ModelEgitimAsistani.slnx
dotnet run --project ModelEgitimAsistani
```
Ya da `YMH219-ModelEgitimAsistani.slnx` dosyasını Visual Studio'da açıp **F5** tuşuna basın.

Veritabanı ilk açılışta otomatik oluşturulur (`bin\...\Veri\ModelEgitimAsistani.db`), 12 modellik
Qwen kataloğu ve varsayılan yönetici hesabı yüklenir.

> **Demo hesabı: `admin` / `admin123`** (ilk girişte değiştirilmesi önerilir)

### Yapay zekâ önerileri için Ollama
Geliştirme ortamında Ollama, **WSL2 (Ubuntu 24.04)** içinde çalışır. Windows'a ayrıca kurulmaz.
WSL'nin localhost yönlendirmesi sayesinde uygulama Ollama'ya Windows'tan `http://localhost:11434` adresiyle ulaşır.

```bash
# WSL Ubuntu terminalinde (bir kez):
ollama pull qwen2.5:3b
# Uygulamayı kullanmadan önce her seferinde:
ollama serve
```
Ollama çalışmıyorsa uygulama kural tabanlı öneriye geçer ve bunu ekranda belirtir.

Adres ve model adı koda gömülü değildir; programın yanındaki **`appsettings.json`** dosyasından okunur:

```json
{ "Ollama": { "Adres": "http://localhost:11434", "Model": "qwen2.5:3b",
              "ZamanAsimiSaniye": 120, "BaglantiZamanAsimiSaniye": 3, "KeepAlive": "60m" } }
```

Bekleme süresini kısaltan önlemler (model CPU'da çalıştığında bir yanıt 30–70 sn sürebilir):
- **Arka planda ısıtma:** girişten hemen sonra model belleğe yüklenir ve öneri isteminin sabit kısmı işlenip önbelleğe
  alınır. Durum şeridin **Yapay Zekâ** grubunda görünür (● Hazır / Model yükleniyor / Ollama'ya ulaşılamadı);
  **Yeniden Dene** ile tekrar kontrol edilir (ör. `ollama serve` sonradan başlatıldıysa).
- **`keep_alive` = 60 dk:** model her istekten sonra bellekte kalır.
- **Kısa istem ve yanıt:** yapay zekâya yalnızca asıl kararlar (model, rank, öğrenme oranı, epoch, QLoRA) ve kısa bir gerekçe
  sorulur; diğer ayarlar veri analizinden hesaplanır.
- **Bekleme ekranı:** "Yapay zekâ düşünüyor…", geçen süre, üretilen token sayısı ve **İptal** düğmesi.
- **Zaman aşımı (120 sn):** aşılırsa öneri kural tabanlı yöntemle yapılır; kartta turuncu bir notla açıkça yazılır.
- Demoda hız için diğer ağır programları (tarayıcı, oyun başlatıcısı vb.) kapatmak işe yarar: model RAM'de çalışır.

## Ana sayfa

Girişten sonra ilk açılan ekran. Kullanıcı yalnızca kendi projelerine ait kayıtları, yönetici hepsini görür.

- **Özet kartları:** Toplam Proje, Veri Seti (kaçı analiz edildi), Bekleyen Eğitim (kaçı çalışıyor), Tamamlanan Eğitim
  (loss ortalama ne kadar düştü). Karta tıklayınca ilgili ekran açılır.
- **Grafikler:** eğitim durumları (Bekliyor gri / Çalışıyor turuncu / Bitti yeşil), öneri yöntemleri
  (yapay zekâ / kural tabanlı), en çok önerilen modeller.
- **Son işlemler:** proje, veri seti, analiz, öneri, eğitim ve Colab aktarımları, "5 dk önce" gibi zamanlarla.
  Satıra çift tıklayınca ilgili ekran açılır.
- Eğitim sürerken kartlar ve grafikler kendiliğinden güncellenir.
- Pencere boyutuna uyar: dar pencerede kartlar 2x2, grafikler alt alta dizilir; sığmayan kısım için sayfa dikey kayar.

## Arayüz düzeni

- **Giriş ekranı:** iki parçalı; solda mavi tanıtım paneli (logo, uygulama adı, kısa slogan, temel özellikler), sağda giriş formu.
  Uygulamanın kendi simgesi pencerede, görev çubuğunda ve exe dosyasında görünür.

- **Üst çubuk:** solda Geri / İleri okları, sağda kullanıcının baş harfli avatarı, adı ve rolü. Avatara tıklayınca
  **Şifremi Değiştir** ve **Çıkış Yap**.
- **Eylem şeridi:** yalnızca açık ekranın işlemleri (ör. Yeni, Düzenle, Sil, Yenile, Analiz Et, Excel'e / PDF'e Aktar).
  Seçim gerektiren işlemler satır seçilince açılır; işlemi olmayan ekranda (Ana Sayfa) şerit görünmez.
- **Üst çubuğun ortası:** açık ekranın adı (görev çubuğunda "Projeler – Model Eğitim Asistanı").
- **Sol menü:** koyu lacivert; tepede logo ve uygulama adı, seçili ekran mavi zeminle vurgulanır. Logoya tıklayınca menü
  daralır (yalnızca simgeler; üzerine gelince ekranın adı ipucunda), yeniden tıklayınca aynı genişlikte açılır.
- **Durum çubuğu:** yapay zekâ modelinin durumu (● yeşil Hazır / turuncu Model yükleniyor / kırmızı Ulaşılamadı; ayrıntısı fareyle üzerine gelince)
  ve **Yeniden Dene**; sağda veritabanı dosyası (tam yolu ipucunda) ve uygulama sürümü.

### Gezinme (Geri / İleri)

Tarayıcıdaki gibi önceki ekrana dönülebilir: üst çubuktaki **Geri / İleri** okları, **Alt+Sol / Alt+Sağ ok**,
farenin yan (geri/ileri) tuşları ve dokunmatik yüzeyde **iki parmakla yatay kaydırma** (sağa → geri, sola → ileri).

## Örnek veri setleri

Denemek için [`ornek-veriler/`](ornek-veriler/) klasöründe küçük, Türkçe veri setleri vardır:
soru-cevap (CSV), duygu sınıflandırma (JSON), düz metin (TXT) ve hata mesajını göstermek için bilerek bozulmuş bir JSON.
**Veri Setleri → Yeni → "..."** ile seçin. Ayrıntılar klasördeki README'de.

### Veri seti analizi

Veri Setleri ekranında bir satır seçip **Analiz Et**'e tıklayın. Uygulama dosyanın uzantısına göre uygun
analizciyi seçer ve şunları hesaplar: örnek sayısı, örnek başına ortalama ve en yüksek (tahmini) token sayısı,
dil (Türkçe / İngilizce / karışık), görev türü tahmini ve gerekçesi (soru-cevap, sınıflandırma, sohbet/talimat,
özetleme, kod üretimi, metin üretimi), sınıflandırmada etiket dağılımı ve uyarılar (az örnek, dengesiz etiket,
eksik sütun, UTF-8 olmayan dosya vb.). Sonuç kaydedilir; **Analiz Sonucu** düğmesiyle tekrar açılabilir.

| Biçim | Bir örnek nedir? |
|---|---|
| CSV | Başlıktan sonraki her satır (ayırıcı `,` `;` veya sekme otomatik bulunur) |
| JSON | Dizideki her nesne; `{"data": [...]}` gibi sarmalanmış diziler de okunur |
| JSONL | Her satırdaki bir nesne |
| TXT | Boş satırla ayrılmış her paragraf (boş satır yoksa her satır) |

Bozuk dosyada (ör. `hatali-ornek.json`) analiz durur ve hatanın yerini söyleyen Türkçe bir mesaj gösterilir.

### Model ve LoRA önerisi

**Öneriler → Yeni** ile analiz edilmiş bir veri seti ve hedef GPU (varsayılan: ücretsiz Colab T4, 15 GB) seçilir.
Uygulama katalogdaki aktif Qwen modelleri arasından birini ve LoRA ayarlarını (rank, alpha, dropout, öğrenme oranı,
epoch, batch, gradyan birikimi, maksimum dizi uzunluğu, QLoRA) önerir; sonuç büyük bir **öneri kartında**, hangi
yöntemin ürettiğini gösteren etiketle ("Yapay Zekâ (Ollama · qwen2.5:3b)" + yanıt süresi / "Kural Tabanlı") ve
gerekçesiyle açılır. Önerilen ayarlar **Düzenle** ile değiştirilebilir (kartta "elle değiştirildi" notu çıkar).

**Yöntem** seçimi: *Yapay zekâ (Ollama)* (varsayılan) veya *Kural tabanlı* (anında). Yapay zekâ seçildiğinde model yalnızca
uygun adaylar arasından seçebilir (JSON şeması ile zorlanır) ve yanıtı uygulama denetler: aralık dışı değerler düzeltilir,
belleğe sığmayan modelde QLoRA açılır, gerekçenin altına "Uygulamanın denetimi" maddeleri eklenir. Ollama'ya ulaşılamazsa,
model indirilmemişse veya süre dolarsa öneri kural tabanlı yapılır ve kartta nedeni yazılır.

Kural tabanlı yöntemin başlıca kuralları:

| Karar | Kural |
|---|---|
| Model boyutu | Örnek sayısına göre basamak (< 200 → ~0,5B, < 2.000 → ~1,5B, < 20.000 → ~3B, daha fazlası → ~7B); üretken görevde bir basamak büyük, sınıflandırmada bir basamak küçük; Türkçe metin üretiminde en az ~1,5B |
| Model seçimi | Hedef boyuta en yakın, bağlamı yeten ve GPU belleğine sığan aktif model; kod görevinde Coder modelleri |
| LoRA / QLoRA | Tahmini 16-bit LoRA belleği GPU'yu aşıyorsa QLoRA (4-bit) |
| Dizi uzunluğu | En uzun örnek + şablon payı, 2'nin kuvvetine yuvarlanır (256–4.096) |
| Rank, epoch, batch | Az veride düşük rank ve yüksek dropout, daha çok epoch; batch dizi uzunluğu ve belleğe göre, gradyan birikimiyle tamamlanır |

### Eğitim işleri

**Eğitim İşleri → Yeni** ile bir öneri seçilir (iş adı öneriden doldurulur) ve yöntem belirlenir:
**Simülasyon** (eğitim bu bilgisayarda simüle edilir) veya **Colab'a Aktarım** (yapılandırma + notebook dışa aktarılır).
Listede durum renkli etiketle (Bekliyor gri, Çalışıyor turuncu, Bitti yeşil) ve ilerleme çubuğuyla görünür.

Durum geçişleri kontrollüdür: `Bekliyor → Çalışıyor → Bitti`; çalışan iş durdurulursa `Bekliyor`a döner ve baştan başlar.
Kural dışı geçiş (ör. bitmiş işi yeniden başlatmak) Türkçe hata verir. Yöntem yalnızca iş başlamadan önce değişir;
çalışan iş silinemez.

#### Eğitim ekranı (simülasyon)

Listede bir iş seçip **Eğitim Ekranı** düğmesine tıklayın (yeni bir simülasyon işi kaydedilince ekran kendiliğinden açılır)
ve **Başlat**'a basın. Ekranda canlı ilerleme çubuğu, epoch / adım / loss / süre kartları ve **epoch'a göre düşen loss grafiği**
vardır. Simülasyon 15–40 sn sürer (epoch sayısına göre).

- **Gerçek GPU eğitimi yapılmaz.** Loss eğrisi, önerideki ayarlardan (model büyüklüğü, öğrenme oranı, epoch, QLoRA) ve veri
  setinden (örnek sayısı, dil) gerçeğe benzer biçimde üretilir; aynı iş her seferinde aynı eğriyi verir.
- Pencereyi kapatsanız da eğitim arka planda sürer; liste canlı güncellenir. Birden çok eğitim aynı anda çalışabilir.
- **Durdur** işi `Bekliyor`a döndürür (LoRA eğitimi kaldığı yerden sürmez). Eğitim sürerken uygulama kapatılırsa onay sorulur;
  uygulama beklenmedik biçimde kapanırsa yarım kalan işler bir sonraki açılışta `Bekliyor`a döner.
- Colab'a aktarım için oluşturulan işler uygulamada simüle edilmez.

#### Google Colab'a aktarma (gerçek eğitim)

Listede bir iş seçip **Colab'a Aktar** düğmesine tıklayın ve bir klasör seçin. Seçilen klasörün içinde işe ait yeni bir
klasör açılır (öncekiler ezilmez):

| Dosya | İçerik |
|---|---|
| `colab_egitim.ipynb` | Google Colab not defteri: kurulum → veri → model + LoRA → eğitim → loss grafiği → deneme → adaptörü indirme |
| `egitim_yapilandirmasi.json` | Önerinin ayarları; düzenleyip notebook ile birlikte yüklerseniz bu değerler kullanılır |
| `egitim_yapilandirmasi.yaml` | Aynı ayarlar, YAML biçiminde |
| `BENIOKU.md` | Colab'da adım adım yapılacaklar |
| veri dosyası | Veri setinin kopyası |

Colab'da: **Dosya → Not defteri yükle** → `colab_egitim.ipynb`, **T4 GPU** seçin, **Tümünü çalıştır**; veri dosyası
istendiğinde klasördeki veri dosyasını seçin. Notebook veriyi uygulamadaki analizciyle aynı kurallarla okur ve sohbet
biçimine çevirir (ör. `soru` → `cevap`, `metin` → `etiket`; düz metinde her paragraf bir örnek). Ayarlar notebook'a da
gömülüdür; yalnızca notebook ve veri dosyası yüklense de çalışır.

## Raporlar

Menüde **Raporlar → Raporlar**. Üstten bir rapor seçin; isterseniz tarih aralığı ve proje ile filtreleyip **Uygula**'ya
tıklayın (**Temizle** filtreyi kaldırır). Arama kutusu tablodaki satırları ayrıca süzer.

| Rapor | İçerik | Tarih filtresi |
|---|---|---|
| Proje Özeti | Her projedeki veri seti, öneri (yapay zekâ ile kaç tanesi) ve eğitim işi sayıları | Projenin oluşturulma tarihi |
| Veri Seti Analizleri | Biçim, analiz durumu, örnek sayısı, görev türü, token uzunlukları (ortalama / en uzun), boyut | Eklenme tarihi |
| Model Önerileri | Model, öneren (yapay zekâ / kural tabanlı), LoRA ayarı, öğrenme oranı (LR), epoch, hedef VRAM | Önerinin tarihi |
| Eğitim İşleri | Durum, model, loss (ilk → son), loss düşüşü, süre | İşin oluşturulma tarihi |

Tablonun altında toplamlar, üstünde kısa özet (ör. "Yapay zekâ ile: 1 (%20)") bulunur. Normal kullanıcı yalnızca kendi
projelerinin verisini görür; yönetici hepsini görür.

- **PDF'e Aktar:** yatay A4; rapor adı, filtre, oluşturan kişi, tarih, özet ve "Sayfa x / y" ile.
- **Excel'e Aktar:** sayılar Excel'de sayı olarak kalır (hesaplanabilir); en üstte rapor adı, filtre ve özet satırları.
- **Yazdır:** Windows'un yazdırma penceresini açar.

Aktarılan çıktı ekrandaki tabloyla aynıdır (arama metni ve sıralama korunur). Dosya başka bir programda açıksa
uygulama bunu Türkçe bir mesajla bildirir.

## Proje yapısı ve OOP tasarımı

Ayrıntılı geliştirme notları için: [docs/rapor-notlari.md](docs/rapor-notlari.md)

- `DatasetAnalyzer` (soyut sınıf) → `CsvAnalyzer`, `JsonAnalyzer`, `TextAnalyzer`: kalıtım ve polimorfizm
- `IModelRecommender` (arayüz) → `RuleBasedRecommender`, `LlmRecommender`: Strategy deseni
- `AnalyzerFactory`: Factory deseni
- `QwenModel`, `TrainingJob`: kapsülleme ve durum takibi
- `EgitimYoneticisi`: Observer (olay) deseni ile arka planda süren eğitimlerin ekranlara bildirilmesi
- `DisaAktarici` (soyut sınıf) → `JsonDisaAktarici`, `YamlDisaAktarici`, `NotebookDisaAktarici`, `BeniokuDisaAktarici`: polimorfizm, Açık/Kapalı ilkesi
- `Rapor` (soyut sınıf, Template Method) → `Rapor<TSatir>` (generic ara sınıf) → `ProjeOzetiRaporu`, `VeriSetiRaporu`,
  `OneriRaporu`, `EgitimIsleriRaporu`: kalıtım, polimorfizm, generic sınıf

*Bu README proje ilerledikçe güncellenmektedir.*
