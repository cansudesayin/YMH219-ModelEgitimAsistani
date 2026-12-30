# Yapay Zekâ Destekli Model Eğitim Asistanı

> Nesne Tabanlı Programlama (YMH 219) dersi dönem sonu projesi

Kullanıcının veri setini analiz edip uygun **Qwen** dil modelini ve **LoRA** ince ayar parametrelerini
**gerekçesiyle öneren**, model eğitim süreçlerini yöneten bir Windows masaüstü uygulaması.
Öneriler yerel olarak çalışan bir yapay zekâ modeliyle (Ollama + Qwen2.5) üretilir; yapay zekâya ulaşılamazsa
kural tabanlı öneriye geçilir ve bu kullanıcıya açıkça gösterilir.

> ⚠️ Uygulama **gerçek GPU eğitimi yapmaz.** Eğitim bilgisayarda simüle edilir ya da Google Colab'da
> çalıştırılmak üzere yapılandırma dosyaları ve hazır bir not defteri (notebook) dışa aktarılır.

## İçindekiler

- [Ekran görüntüleri](#ekran-görüntüleri)
- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Çalıştırılabilir sürüm](#çalıştırılabilir-sürüm)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Yapay zekâ için Ollama (WSL)](#yapay-zekâ-için-ollama-wsl)
- [Örnek veriler ve demo akışı](#örnek-veriler-ve-demo-akışı)
- [Ekranlar ayrıntılı](#ekranlar-ayrıntılı)
- [Proje yapısı ve OOP tasarımı](#proje-yapısı-ve-oop-tasarımı)
- [Belgeler](#belgeler)

## Ekran görüntüleri

Görüntüler [`docs/ekran-goruntuleri/`](docs/ekran-goruntuleri/) klasöründedir.

| Giriş | Ana sayfa |
|---|---|
| ![Giriş ekranı](docs/ekran-goruntuleri/01-giris.png) | ![Ana sayfa](docs/ekran-goruntuleri/02-ana-sayfa.png) |
| **Veri setleri** | **Analiz sonucu** |
| ![Veri setleri](docs/ekran-goruntuleri/03-veri-setleri.png) | ![Analiz sonucu](docs/ekran-goruntuleri/04-analiz-sonucu.png) |
| **Öneri kartı** | **Eğitim ekranı** |
| ![Öneri kartı](docs/ekran-goruntuleri/05-oneri-karti.png) | ![Eğitim ekranı](docs/ekran-goruntuleri/06-egitim-ekrani.png) |
| **Raporlar** | **Model kataloğu** |
| ![Raporlar](docs/ekran-goruntuleri/07-raporlar.png) | ![Model kataloğu](docs/ekran-goruntuleri/08-model-katalogu.png) |

## Özellikler

**Kayıt yönetimi (CRUD)**
- Kullanıcılar, projeler, veri setleri, Qwen model kataloğu, öneriler ve eğitim işleri: ekleme, listeleme, güncelleme, silme.
- Her listede arama, duruma göre renkli etiketler, boş listede yönlendirici mesaj, Excel'e / PDF'e aktarma.
- Tüm formlarda girdi doğrulama ve zorunlu alan uyarısı; Türkçe hata mesajları.
- Silinemeyecek kayıtlar (ör. bağlı kaydı olan proje, kendi hesabı) için onay sorulmadan nedeni açıklanır.

**Veri seti analizi**
- CSV / JSON / JSONL / TXT dosyaları uzantısına göre uygun analizciyle okunur.
- Örnek sayısı, tahmini token uzunlukları, dil, görev türü (soru-cevap, sınıflandırma, sohbet, özetleme, kod, metin üretimi)
  ve gerekçesi, etiket dağılımı, uyarılar (az örnek, dengesiz etiket, UTF-8 olmayan dosya…).
- Sonuç penceresinde veri setinin **ilk 5 örneğinin önizlemesi**.

**Model ve LoRA önerisi**
- **Yapay zekâ ile:** yerel Qwen2.5 modeli (Ollama) katalogdaki uygun modellerden birini seçer ve gerekçe yazar;
  yanıtı uygulama denetler (aralık dışı değerler düzeltilir, belleğe sığmayan modelde QLoRA açılır).
- **Kural tabanlı:** Ollama'ya ulaşılamazsa ya da kullanıcı seçerse; kartta hangi yöntemin kullanıldığı ve nedeni yazar.
- Büyük **öneri kartı:** model, yöntem etiketi, tahmini bellek, LoRA ayarları (her birinde **ⓘ** ile sade Türkçe açıklama),
  **hedef GPU'da tahmini eğitim süresi** ve gerekçe.

**Eğitim**
- Eğitim işi durum takibi: `Bekliyor → Çalışıyor → Bitti` (kural dışı geçişler engellenir).
- **Simülasyon:** canlı ilerleme çubuğu, epoch / adım / loss / süre kartları, epoch'a göre düşen **eğitim kaybı** ve
  simüle **doğrulama kaybı** grafiği (az veride ezberleme (overfitting) grafikte görünür ve sonuçta açıklanır).
- **Google Colab'a aktarım:** JSON + YAML yapılandırma, hazır Colab not defteri, adım adım BENİOKU ve veri dosyası.

**Ana sayfa ve raporlar**
- Özet kartları, eğitim durumu / öneri yöntemi / model grafikleri, son işlemler; eğitim sürerken canlı güncellenir.
- 4 rapor (proje özeti, veri seti analizleri, model önerileri, eğitim işleri); tarih ve proje filtresi, alt toplamlar,
  PDF / Excel'e aktarma ve yazdırma.

**Arayüz**
- İki parçalı giriş ekranı, uygulama simgesi (pencere, görev çubuğu, exe).
- Üst çubukta Geri / İleri, açık ekranın adı ve kullanıcı menüsü; yalnızca açık ekranın eylemlerini gösteren şerit;
  yapay zekâ durumunu gösteren durum çubuğu; daraltılabilir koyu lacivert sol menü.
- Pencere boyutuna uyan yerleşim; %125 ve üzeri ekran ölçeğinde test edildi.

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil / platform | C# 14, .NET 10 (`net10.0-windows`), Windows Forms |
| Arayüz bileşenleri | DevExpress WinForms v26.1 (aşağıdaki tablo), WXI teması |
| Veritabanı | SQLite + Entity Framework Core 10 (ilk açılışta otomatik oluşturulur) |
| Bağımlılık enjeksiyonu | Microsoft.Extensions.Hosting (Generic Host, DI, `IOptions` ayarları) |
| Yapay zekâ | Ollama (WSL2 Ubuntu 24.04) + `qwen2.5:3b`, HTTP API (`/api/chat`, JSON şeması ile yapılandırılmış çıktı) |
| Gerçek eğitim (dışa aktarım) | Google Colab, Hugging Face `transformers` + `peft` (LoRA / QLoRA) |

### DevExpress bileşenleri

| Bileşen | Nerede |
|---|---|
| `RibbonForm`, `RibbonControl`, `RibbonStatusBar`, `BarButtonItem`, `PopupMenu` | Ana pencere: üst çubuk, ekran eylemleri şeridi, durum çubuğu, kullanıcı menüsü |
| `AccordionControl` | Sol menü (daraltılabilir) |
| `NavigationFrame`, `NavigationPage` | Ekranlar arası geçiş |
| `GridControl`, `GridView` | Tüm listeler, raporlar, son işlemler, analiz önizlemesi |
| `ChartControl` (halka, çubuk, çizgi serileri) | Ana sayfa grafikleri, eğitim ekranının loss grafiği |
| `LayoutControl` | Tüm formlar (hizalı alanlar, ölçeğe göre boyutlanma) |
| `TextEdit`, `ButtonEdit`, `MemoEdit`, `CheckEdit`, `SpinEdit`, `DateEdit`, `ImageComboBoxEdit`, `ComboBoxEdit` | Form alanları ve rapor filtreleri |
| `ProgressBarControl`, `MarqueeProgressBarControl` | Eğitim ilerlemesi, yapay zekâ bekleme ekranı |
| `DXErrorProvider` | Zorunlu alan uyarı simgeleri |
| `XtraMessageBox`, `SuperToolTip`, `ToolTipController` | Mesajlar, açıklamalı ipuçları |
| `PrintableComponentLink`, `PrintingSystem` | PDF / Excel'e aktarma ve yazdırma |
| `GridLocalizer`, `Localizer`, `DialogsLocalizer` | DevExpress yazılarının Türkçeleştirilmesi |
| DevExpress SVG simge kütüphanesi | Menü, şerit ve düğme simgeleri |

Hangi parçaların özel çizildiği dahil ayrıntılı tablo: [docs/rapor-notlari.md](docs/rapor-notlari.md#devexpress-bileşenleri-ve-özel-çizim).

## Çalıştırılabilir sürüm

**[⬇ Model Eğitim Asistanı v1.0 kurulum programını indir (Releases)](https://github.com/cansudesayin/YMH219-ModelEgitimAsistani/releases/tag/v1.0)**
(`ModelEgitimAsistani-v1.0-Kurulum.exe`, ~171 MB)

Kurulum programı uygulamayı kendi çalışma ortamıyla birlikte kurar (self-contained): hedef bilgisayarda **.NET veya
DevExpress kurulu olması gerekmez.** Windows 10 / 11, 64 bit yeterlidir; yönetici izni istemez.

**Nasıl kurulur ve çalıştırılır**
1. Releases sayfasından `ModelEgitimAsistani-v1.0-Kurulum.exe` dosyasını indirip çalıştırın. Windows SmartScreen uyarı
   verirse **Ek bilgi → Yine de çalıştır** (kurulum programı imzalı değildir).
2. Türkçe kurulum sihirbazında **Sonraki → Kur → Bitti**. İsteğe bağlı olarak masaüstü simgesi oluşturulur.
3. Uygulamayı masaüstündeki veya Başlat menüsündeki **Model Eğitim Asistanı** kısayolundan açın. Açılışta
   "About DevExpress" penceresi çıkarsa kapatın (arayüz bileşenleri deneme sürümüdür).
4. `admin` / `admin123` ile giriş yapın. Örnek veri setleri: **Başlat menüsü → Model Eğitim Asistanı → Örnek Veriler**.

| Kurulumun yaptıkları | |
|---|---|
| Kurulum klasörü | `%LOCALAPPDATA%\Programs\ModelEgitimAsistani` (kullanıcı başına; veritabanı `Veri\` alt klasöründe oluşur) |
| Başlat menüsü | Model Eğitim Asistanı, Örnek Veriler, Nasıl Çalıştırılır, Kaldır |
| Masaüstü | Model Eğitim Asistanı kısayolu (isteğe bağlı) |
| Kaldırma | Ayarlar → Uygulamalar veya Başlat menüsündeki "Kaldır"; veritabanı da silinir |

Ollama kurulu değilse uygulama yine tam çalışır: öneriler **kural tabanlı** yapılır ve bu, öneri kartında ve durum
çubuğunda açıkça gösterilir. Yapay zekâ önerisi için [Ollama bölümüne](#yapay-zekâ-için-ollama-wsl) bakın.

Kurulum adımlarının ekran görüntüleri: [docs/rapor-gorselleri/kurulum/](docs/rapor-gorselleri/kurulum/).

**Kurulum programını yeniden üretmek** ([Inno Setup 6](https://jrsoftware.org/isinfo.php) gerekir; betik: [`kurulum/ModelEgitimAsistani.iss`](kurulum/ModelEgitimAsistani.iss)):
```bash
dotnet publish ModelEgitimAsistani/ModelEgitimAsistani.csproj -c Release -r win-x64 --self-contained true -o dagitim/yayin
"<Inno Setup klasörü>/ISCC.exe" kurulum/ModelEgitimAsistani.iss     # çıktı: dagitim/ModelEgitimAsistani-v1.0-Kurulum.exe
```

> Arayüz bileşenleri DevExpress'in deneme sürümüdür; deneme lisansı DevExpress kütüphanelerinin yeniden dağıtımını
> kısıtlar. Kurulum programı yalnızca ders değerlendirmesi amacıyla paylaşılmaktadır.

## Kurulum ve çalıştırma

### Gereksinimler
- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (veya .NET 10 destekli bir sürüm)
- **DevExpress WinForms v26.1** (deneme veya lisanslı sürüm kurulu olmalı; NuGet paketi `DevExpress.Win.Design`)
- Yapay zekâ önerileri için: WSL2 içinde Ollama ve `qwen2.5:3b` modeli ([aşağıya bakın](#yapay-zekâ-için-ollama-wsl)).
  Ollama olmadan da uygulama çalışır; öneriler kural tabanlı yapılır.

### Adımlar
```bash
git clone https://github.com/cansudesayin/YMH219-ModelEgitimAsistani.git
cd YMH219-ModelEgitimAsistani
dotnet build YMH219-ModelEgitimAsistani.slnx
dotnet run --project ModelEgitimAsistani
```
Ya da `YMH219-ModelEgitimAsistani.slnx` dosyasını Visual Studio'da açıp **F5** tuşuna basın.

İlk açılışta veritabanı programın yanında otomatik oluşturulur (`bin\Debug\net10.0-windows\Veri\ModelEgitimAsistani.db`);
12 modellik Qwen kataloğu ve varsayılan yönetici hesabı yüklenir. Veritabanını sıfırlamak için uygulama kapalıyken
`Veri` klasörünü silmek yeterlidir.

### Demo hesabı

| Kullanıcı adı | Şifre | Rol |
|---|---|---|
| `admin` | `admin123` | Yönetici |

İlk girişten sonra şifreyi avatar menüsündeki **Şifremi Değiştir** ile değiştirmeniz önerilir. Yönetici,
**Kullanıcılar** ekranından normal kullanıcı ekleyebilir; normal kullanıcı yalnızca kendi projelerini görür.

## Yapay zekâ için Ollama (WSL)

Ollama, Windows'a değil **WSL2 (Ubuntu 24.04)** içine kurulur. WSL'nin localhost yönlendirmesi sayesinde uygulama
Ollama'ya Windows'tan `http://localhost:11434` adresiyle ulaşır.

**Bir kez (kurulum):** WSL Ubuntu terminalinde
```bash
curl -fsSL https://ollama.com/install.sh | sh   # Ollama'yı kurar
ollama pull qwen2.5:3b                          # modeli indirir (~2 GB)
```

**Her kullanımda:** uygulamayı açmadan önce WSL Ubuntu terminalinde
```bash
ollama serve
```
Terminal açık kaldığı sürece Ollama çalışır. Uygulamanın alt durum çubuğunda **● Yapay zekâ: Hazır** (yeşil) görünmelidir;
turuncu "Model yükleniyor" ilk yüklemede normaldir. Kırmızı "Ulaşılamadı" görünürse `ollama serve`'ün çalıştığını kontrol edip
durum çubuğundaki **Yeniden Dene**'ye tıklayın.

Adres ve model adı koda gömülü değildir; programın yanındaki **`appsettings.json`** dosyasından okunur:

```json
{ "Ollama": { "Adres": "http://localhost:11434", "Model": "qwen2.5:3b",
              "ZamanAsimiSaniye": 120, "BaglantiZamanAsimiSaniye": 3, "KeepAlive": "60m" } }
```

Model CPU'da çalıştığında bir yanıt 30–70 sn sürebilir. Bekleme süresini kısaltan önlemler:
- **Arka planda ısıtma:** girişten hemen sonra model belleğe yüklenir ve öneri isteminin sabit kısmı önbelleğe alınır.
- **`keep_alive` = 60 dk:** model istekler arasında bellekte kalır.
- **Kısa istem ve yanıt:** yapay zekâya yalnızca asıl kararlar (model, rank, öğrenme oranı, epoch, QLoRA) ve kısa gerekçe
  sorulur; diğer ayarlar veri analizinden hesaplanır.
- **Bekleme ekranı:** "Yapay zekâ düşünüyor…", geçen süre, üretilen token sayısı ve **İptal** düğmesi.
- **Zaman aşımı (120 sn):** aşılırsa öneri kural tabanlı yapılır; kartta turuncu bir notla açıkça yazılır.

## Örnek veriler ve demo akışı

[`ornek-veriler/`](ornek-veriler/) klasöründe bu proje için yazılmış küçük, Türkçe veri setleri vardır:

| Dosya | Biçim | İçerik | Beklenen görev |
|---|---|---|---|
| `musteri-destek-sss.csv` | CSV (`soru,cevap`) | 45 e-ticaret sık sorulan soru–cevap çifti | Soru-Cevap |
| `urun-yorumlari-duygu.json` | JSON (`metin`, `etiket`) | 60 ürün yorumu (olumlu / olumsuz / nötr) | Sınıflandırma |
| `nasreddin-hoca-fikralari.txt` | Düz metin | 12 fıkra, boş satırla ayrılmış | Metin Üretimi |
| `hatali-ornek.json` | Bozuk JSON | Bilerek hatalı | Türkçe hata mesajını göstermek için |

**Beş adımda demo:**
1. `admin` / `admin123` ile giriş yapın. (Yapay zekâ için önce WSL'de `ollama serve`.)
2. **Projeler → Yeni:** bir proje oluşturun.
3. **Veri Setleri → Yeni:** `ornek-veriler/musteri-destek-sss.csv` dosyasını seçin, **Analiz Et**'e tıklayın;
   **Analiz Sonucu** ile özet kartlarını ve ilk 5 örneği görün. (`hatali-ornek.json` ile hata mesajını gösterebilirsiniz.)
4. **Öneriler → Yeni:** veri setini ve hedef GPU'yu seçin; öneri kartında modeli, yöntem etiketini, ⓘ açıklamalarını
   ve tahmini süreyi inceleyin.
5. **Eğitim İşleri → Yeni:** öneriyi seçip *Simülasyon* ile kaydedin, **Başlat**'a basın. Az veride turuncu doğrulama kaybı
   eğrisinin bir noktadan sonra yükseldiğini (ezberleme) görün. Ardından **Colab'a Aktar** ve **Raporlar**.

## Ekranlar ayrıntılı

### Ana sayfa
Girişten sonra ilk açılan ekran. Kullanıcı yalnızca kendi projelerine ait kayıtları, yönetici hepsini görür.

- **Özet kartları:** Toplam Proje, Veri Seti (kaçı analiz edildi), Bekleyen Eğitim (kaçı çalışıyor), Tamamlanan Eğitim.
  Karta tıklayınca ilgili ekran açılır.
- **Grafikler:** eğitim durumları (Bekliyor gri / Çalışıyor turuncu / Bitti yeşil), öneri yöntemleri, en çok önerilen modeller.
- **Son işlemler:** proje, veri seti, analiz, öneri, eğitim ve Colab aktarımları; satıra çift tıklayınca ilgili ekran açılır.
- Pencere boyutuna uyar: dar pencerede kartlar 2x2, grafikler alt alta dizilir; sığmayan kısım için sayfa dikey kayar.

### Arayüz düzeni
- **Giriş ekranı:** solda mavi tanıtım paneli (logo, ad, slogan, temel özellikler), sağda giriş formu.
- **Üst çubuk:** solda Geri / İleri, ortada açık ekranın adı, sağda kullanıcının baş harfli avatarı, adı ve rolü
  (tıklayınca **Şifremi Değiştir** / **Çıkış Yap**).
- **Eylem şeridi:** yalnızca açık ekranın işlemleri (ör. Yeni, Düzenle, Sil, Yenile, Analiz Et, Excel'e / PDF'e Aktar);
  seçim gerektiren işlemler satır seçilince açılır. İşlemi olmayan ekranda (Ana Sayfa) şerit görünmez.
- **Sol menü:** logoya tıklayınca daralır (yalnızca simgeler, ekran adı ipucunda), yeniden tıklayınca açılır.
- **Durum çubuğu:** yapay zekâ durumu (● yeşil / turuncu / kırmızı) ve **Yeniden Dene**; veritabanı dosyası ve sürüm.
- **Gezinme:** Geri / İleri okları, **Alt+Sol / Alt+Sağ**, farenin yan tuşları, dokunmatik yüzeyde iki parmakla yatay kaydırma.

### Veri seti analizi
Veri Setleri ekranında bir satır seçip **Analiz Et**'e tıklayın. Sonuç kaydedilir; **Analiz Sonucu** ile tekrar açılır
(özet kartları, görev tahmini, ilk 5 örnek, ayrıntılı özet).

| Biçim | Bir örnek nedir? |
|---|---|
| CSV | Başlıktan sonraki her satır (ayırıcı `,` `;` veya sekme otomatik bulunur) |
| JSON | Dizideki her nesne; `{"data": [...]}` gibi sarmalanmış diziler de okunur |
| JSONL | Her satırdaki bir nesne |
| TXT | Boş satırla ayrılmış her paragraf (boş satır yoksa her satır) |

Bozuk dosyada analiz durur ve hatanın yerini söyleyen Türkçe bir mesaj gösterilir.

### Model ve LoRA önerisi
**Öneriler → Yeni** ile analiz edilmiş bir veri seti ve hedef GPU (varsayılan: ücretsiz Colab T4, 15 GB) seçilir.
**Yöntem:** *Yapay zekâ (Ollama)* (varsayılan) veya *Kural tabanlı* (anında). Yapay zekâ yalnızca uygun adaylar arasından
seçebilir (JSON şemasıyla zorlanır); Ollama'ya ulaşılamazsa, model indirilmemişse veya süre dolarsa öneri kural tabanlı
yapılır ve kartta nedeni yazılır. Önerilen ayarlar **Düzenle** ile değiştirilebilir.

Öneri kartındaki **tahmini eğitim süresi** kaba bir hesaptır (örnek sayısı × token × epoch, model boyutu ve GPU hızından);
nasıl hesaplandığı satırın üzerine gelince görünür.

Kural tabanlı yöntemin başlıca kuralları:

| Karar | Kural |
|---|---|
| Model boyutu | Örnek sayısına göre basamak (< 200 → ~0,5B, < 2.000 → ~1,5B, < 20.000 → ~3B, daha fazlası → ~7B); üretken görevde bir basamak büyük, sınıflandırmada bir basamak küçük; Türkçe metin üretiminde en az ~1,5B |
| Model seçimi | Hedef boyuta en yakın, bağlamı yeten ve GPU belleğine sığan aktif model; kod görevinde Coder modelleri |
| LoRA / QLoRA | Tahmini 16-bit LoRA belleği GPU'yu aşıyorsa QLoRA (4-bit) |
| Dizi uzunluğu | En uzun örnek + şablon payı, 2'nin kuvvetine yuvarlanır (256–4.096) |
| Rank, epoch, batch | Az veride düşük rank ve yüksek dropout, daha çok epoch; batch dizi uzunluğu ve belleğe göre, gradyan birikimiyle tamamlanır |

### Eğitim işleri ve eğitim ekranı
**Eğitim İşleri → Yeni** ile bir öneri seçilir ve yöntem belirlenir: **Simülasyon** veya **Colab'a Aktarım**.
Durum geçişleri kontrollüdür (`Bekliyor → Çalışıyor → Bitti`; çalışan iş durdurulursa `Bekliyor`a döner).

**Eğitim Ekranı → Başlat:** simülasyon 15–40 sn sürer.
- Loss eğrisi önerideki ayarlardan ve veri setinden gerçeğe benzer biçimde üretilir; aynı iş her seferinde aynı eğriyi verir.
- Turuncu kesikli çizgi **simüle doğrulama kaybıdır**: az veride bir noktadan sonra yükselir (ezberleme). Eğitim bitince
  bu durumda hangi epoch'tan sonra yükseldiği ve ne yapılabileceği yazılır.
- Pencere kapatılsa da eğitim arka planda sürer; birden çok eğitim aynı anda çalışabilir.

### Google Colab'a aktarma (gerçek eğitim)
Listede bir iş seçip **Colab'a Aktar** ile bir klasör seçin; işe ait yeni bir klasör oluşturulur:

| Dosya | İçerik |
|---|---|
| `colab_egitim.ipynb` | Colab not defteri: kurulum → veri → model + LoRA → eğitim → loss grafiği → deneme → adaptörü indirme |
| `egitim_yapilandirmasi.json` / `.yaml` | Önerinin ayarları |
| `BENIOKU.md` | Colab'da adım adım yapılacaklar |
| veri dosyası | Veri setinin kopyası |

Colab'da: **Dosya → Not defteri yükle**, **T4 GPU** seçin, **Tümünü çalıştır**; veri dosyası istendiğinde klasördeki dosyayı seçin.

### Raporlar
Üstten rapor seçin; tarih aralığı ve projeyle filtreleyip **Uygula**'ya tıklayın.

| Rapor | İçerik | Tarih filtresi |
|---|---|---|
| Proje Özeti | Her projedeki veri seti, öneri ve eğitim işi sayıları | Projenin oluşturulma tarihi |
| Veri Seti Analizleri | Biçim, analiz durumu, örnek sayısı, görev türü, token uzunlukları, boyut | Eklenme tarihi |
| Model Önerileri | Model, öneren yöntem, LoRA ayarı, öğrenme oranı, epoch, hedef VRAM | Önerinin tarihi |
| Eğitim İşleri | Durum, model, loss (ilk → son), loss düşüşü, süre | İşin oluşturulma tarihi |

Tablonun altında toplamlar, üstünde kısa özet bulunur. **PDF'e Aktar** (yatay A4, başlık ve sayfa numarası),
**Excel'e Aktar** (sayılar hesaplanabilir kalır) ve **Yazdır**.

## Proje yapısı ve OOP tasarımı

```
ModelEgitimAsistani/
├── Domain/          Varlıklar (Kullanici, Proje, VeriSeti, QwenModel, Oneri, TrainingJob), LoraAyarlari, doğrulama, hatalar
├── Data/            EF Core DbContext, tablo yapılandırmaları, veritabanı başlatıcı, Qwen kataloğu
├── Repositories/    Generic repository (IRepository<T> → Repository<T>) ve varlığa özel repository'ler
├── Services/        İş kuralları (kimlik, proje, veri seti, öneri, eğitim, rapor, ana sayfa, Colab)
├── Analiz/          DatasetAnalyzer hiyerarşisi + AnalyzerFactory
├── OneriMotoru/     IModelRecommender stratejileri, Ollama istemcisi, GPU profilleri, süre tahmini
├── Egitim/          Eğitim simülatörü, eğitim yöneticisi, doğrulama kaybı
├── DisaAktarim/     Colab dışa aktarıcıları (JSON, YAML, notebook, BENİOKU)
├── Raporlar/        Rapor hiyerarşisi
├── Navigation/      Menü tanımları, gezinme geçmişi
├── Views/           Ekranlar ve formlar; Views/Ortak/ ortak arayüz altyapısı
└── Infrastructure/  DI kayıtları
```

| Sınıf / yapı | OOP kavramı |
|---|---|
| `DatasetAnalyzer` (soyut) → `CsvAnalyzer`, `JsonAnalyzer`, `TextAnalyzer` | Kalıtım, polimorfizm, Template Method |
| `AnalyzerFactory` | Factory deseni |
| `IModelRecommender` → `RuleBasedRecommender`, `LlmRecommender` | Arayüz, Strategy deseni |
| `QwenModel`, `LoraAyarlari`, `TrainingJob` | Kapsülleme (doğrulamalı özellikler), kontrollü durum geçişleri |
| `IRepository<T>` → `Repository<T>` | Generic sınıf, arayüz |
| `CrudView<T>` (soyut, generic) + `ListeKontrolu` | Template Method, kompozisyon |
| `EgitimYoneticisi` | Observer (olaylar) |
| `DisaAktarici` (soyut) → JSON / YAML / Notebook / BENİOKU | Polimorfizm, Açık/Kapalı ilkesi |
| `Rapor` → `Rapor<TSatir>` → 4 rapor | Kalıtım, generic ara sınıf, Template Method |
| `OzetKarti`, `KartPaneli`, `GirisVitrini` | Kalıtım ve `OnPaint` override (özel çizim) |

## Belgeler

- **Proje raporu:** [PDF](docs/YMH219-Proje-Raporu-Cansude-Sayin.pdf) · [Word](docs/YMH219-Proje-Raporu-Cansude-Sayin.docx)
- [docs/proje-tasarimi.md](docs/proje-tasarimi.md): kapsam, mimari, veritabanı, sınıf yapısı ve tasarım kararları
- [docs/rapor-notlari.md](docs/rapor-notlari.md): adım adım geliştirme notları, OOP kavramlarının yerleri, zorluklar,
  DevExpress bileşenleri ve özel çizim tablosu
- [ornek-veriler/README.md](ornek-veriler/README.md): örnek veri setleri ve beklenen analiz sonuçları
