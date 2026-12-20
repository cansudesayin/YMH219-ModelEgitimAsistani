# Proje Tasarım Belgesi: Yapay Zekâ Destekli Model Eğitim Asistanı

Nesne Tabanlı Programlama (YMH 219) dersi dönem sonu projesi.
Bu belge uygulamanın kapsamını, mimarisini, veritabanını, sınıf yapısını ve tasarım kararlarını gerekçeleriyle açıklar.
Adım adım geliştirme notları ve karşılaşılan zorluklar için: [rapor-notlari.md](rapor-notlari.md).

## 1. Amaç ve kapsam

Uygulama, kullanıcının elindeki veri setini analiz eder ve bu veriyle ince ayar (fine-tuning) yapmak için uygun **Qwen** dil
modelini ve **LoRA** eğitim ayarlarını gerekçesiyle önerir; ardından eğitim süreçlerini kayıt altında yönetir.

**Kapsam içinde**
- Kullanıcı, proje, veri seti, model kataloğu, öneri ve eğitim işi kayıtları için ekleme, listeleme, güncelleme, silme, raporlama.
- CSV / JSON / JSONL / TXT veri setlerinin otomatik analizi (örnek sayısı, token uzunluğu, dil, görev türü, uyarılar).
- Yerel bir yapay zekâ modeli (Ollama + Qwen2.5 3B) ile öneri; ulaşılamazsa kural tabanlı öneri.
- Eğitimin **simülasyonu** (gerçeğe benzer loss eğrisi) ve gerçek eğitim için **Google Colab'a dışa aktarım**.
- Ana sayfa göstergeleri ve dört rapor (PDF / Excel / yazdırma).

**Kapsam dışında**
- Gerçek GPU eğitimi: uygulama bir eğitim çalıştırmaz. Gerçek eğitim, dışa aktarılan not defteriyle Colab'da yapılır.
- Model indirme veya Ollama yönetimi: Ollama kullanıcı tarafından WSL'de ayrıca çalıştırılır.

**Kullanıcı rolleri**

| Rol | Yetki |
|---|---|
| Yönetici | Tüm kayıtları görür; kullanıcıları ve model kataloğunu yönetir |
| Kullanıcı | Yalnızca kendi projelerini ve bunlara bağlı veri seti, öneri, eğitim işlerini görür; katalog salt okunur |

## 2. Gereksinimler

| Gereksinim | Karşılandığı yer |
|---|---|
| İlişkili tablolar ve CRUD (ekle, listele, güncelle, sil, raporla) | 6 tablo; `CrudView<T>` tabanlı 6 liste ekranı; Raporlar ekranı |
| Yapay zekâ kullanımı | `LlmRecommender` (Ollama); yöntem öneri kartında etiketle gösterilir |
| Yapay zekâ yoksa açık geri dönüş | `OneriServisi` kural tabanlıya geçer, nedeni `StratejiNotu` olarak kartta yazar |
| Tüm formlarda girdi doğrulama, Türkçe mesajlar | Domain doğrulaması (`Dogrula`), `ZorunluAlanKontrolu`, servislerde iş kuralları |
| Veritabanı ve dosya işlemlerinde hata yönetimi | Repository → `VeriErisimException`; analiz → `AnalizException`; ekranlarda Türkçe mesaj |
| Giriş ekranı, hash'li şifre | `GirisForm`, `SifreHasher` (PBKDF2-SHA256, 100.000 tekrar, rastgele tuz) |
| Türkçe arayüz | Tüm metinler Türkçe; DevExpress yazıları `TurkceYerellestirme` ile |

## 3. Teknoloji

| Alan | Seçim | Gerekçe |
|---|---|---|
| Platform | C#, .NET 10, Windows Forms | Ders kapsamı; masaüstü otomasyonu |
| Arayüz | DevExpress WinForms v26.1, WXI teması | Hazır şerit, menü, tablo, grafik ve yerleşim bileşenleri; tutarlı modern görünüm |
| Veritabanı | SQLite + EF Core | Kurulum gerektirmeyen tek dosya; ilk açılışta otomatik oluşturulur |
| DI ve ayarlar | Microsoft.Extensions.Hosting | Bağımlılıklar kurucudan verilir; Ollama ayarları `appsettings.json` → `IOptions` |
| Yapay zekâ | Ollama (WSL2) + `qwen2.5:3b` | Yerel, ücretsiz, internet gerektirmez; CPU'da çalışabilecek boyutta |

## 4. Mimari

### 4.1 Katmanlar

```
Ekranlar (Views)  →  Servisler (Services)  →  Repository'ler  →  EF Core / SQLite
       │                   │
       │                   ├── Analiz (DatasetAnalyzer hiyerarşisi)
       │                   ├── Öneri motoru (IModelRecommender stratejileri, Ollama istemcisi)
       │                   ├── Eğitim (simülatör, eğitim yöneticisi)
       │                   ├── Dışa aktarım (Colab)
       │                   └── Raporlar
       └── Ortak arayüz altyapısı (Views/Ortak)
```

- **Ekranlar** yalnızca gösterir ve kullanıcı girdisini servise iletir; iş kuralı içermez.
- **Servisler** iş kurallarını uygular (yetki, silme engelleri, durum geçişleri) ve ihlalde `IsKuraliException` fırlatır.
  Yetki tek yerdedir: ana sayfa ve raporlar da veriyi servislerin `ListeleAsync` metotlarından alır.
- **Repository'ler** veritabanı erişimini soyutlar (`IRepository<T>`); EF Core hatalarını Türkçe `VeriErisimException`'a çevirir.
- **Domain** varlıkları kendi doğrulamalarını yapar (kapsülleme: `private set`, doğrulamalı kurucu/metotlar).
- Analiz, öneri stratejileri, simülatör, dışa aktarıcılar ve raporlar **veritabanını ve arayüzü bilmez**: girdi alır, sonuç döner.

### 4.2 Bağımlılık enjeksiyonu
Tüm servisler, repository'ler, ekranlar ve stratejiler `Infrastructure/ServisKayitlari` içinde kaydedilir. Yeni bir dışa aktarma
biçimi ya da rapor eklemek, yeni alt sınıf + bir kayıt satırıdır; servisler `IEnumerable<DisaAktarici>` / `IEnumerable<Rapor>` alır.

### 4.3 Ana pencere (kabuk)
- `AccordionShellForm` (DevExpress `RibbonForm`): sol menü (`AccordionControl`), içerik (`NavigationFrame`), üst çubuk,
  eylem şeridi ve durum çubuğu. Kod, sorumluluğa göre `partial` dosyalara bölünmüştür (gezinme, kabuk, menü görünümü).
- Menü yapısı veridir (`Navigation/MenuTanimlari`): her öğe bir ekran türü (`GorunumTipi`) taşır; ekran DI'dan oluşturulur.
  Yalnızca yöneticiye açık öğeler diğer kullanıcılara hiç gösterilmez.
- **Ekran eylemleri:** her ekran `IEkranEylemleri` arayüzüyle kendi eylem listesini (`EkranEylemi`) verir; kabuk şeridi bu
  listeden kurar. Eylemin etkinliği değişince `Degisti` olayıyla şerit güncellenir (Observer).
- **Gezinme geçmişi:** `GezinmeGecmisi<T>` (iki yığın) ile Geri / İleri; klavye, fare yan tuşları ve dokunmatik yüzey desteklenir.

### 4.4 Arka plan işleri ve olaylar
- **Eğitim:** `EgitimYoneticisi` (tekil) simülasyonları arka planda çalıştırır; `Ilerledi` / `DurumDegisti` olaylarını yayınlar.
  Olaylar arka plan iş parçacığından gelir; abone ekranlar `BeginInvoke` ile arayüz iş parçacığına geçer ve kapanırken
  abonelikten çıkar. Durum değişiklikleri her zaman servis → `TrainingJob` üzerinden yapılır. Uygulama beklenmedik kapanırsa
  yarım kalan işler açılışta `Bekliyor`a döner.
- **Yapay zekâ ısıtma:** `OllamaIsitici` girişten sonra modeli belleğe yükler ve istemin sabit kısmını önbelleğe aldırır;
  `DurumDegisti` olayıyla durum çubuğundaki göstergeyi günceller.

## 5. Veritabanı

SQLite, tek dosya (`Veri/ModelEgitimAsistani.db`, programın yanında). İlk açılışta şema oluşturulur, 12 modellik Qwen kataloğu
ve varsayılan yönetici yüklenir. Sonradan eklenen sütunlar açılışta eksikse eklenir (kullanıcı verisi korunur).
Tüm varlıklar `Varlik` taban sınıfından `Id` ve `OlusturmaTarihi` alır.

### 5.1 Varlık–ilişki şeması

```mermaid
erDiagram
    Kullanicilar ||--o{ Projeler : "sahibi"
    Projeler ||--o{ VeriSetleri : "içerir"
    VeriSetleri ||--o{ Oneriler : "için"
    Modeller ||--o{ Oneriler : "önerilen"
    Oneriler ||--o{ EgitimIsleri : "uygular"
```

| İlişki | Silme davranışı | Gerekçe |
|---|---|---|
| Kullanıcı → Projeler | Kısıtlı (Restrict) | Projesi olan kullanıcı silinemez; önce projeler devredilir/silinir |
| Proje → Veri setleri | Zincirleme (Cascade) | Veri seti projeye aittir |
| Veri seti → Öneriler | Zincirleme | Öneri, veri setinin analizine dayanır |
| Model → Öneriler | Kısıtlı | Önerilmiş model katalogdan silinemez (pasifleştirilebilir) |
| Öneri → Eğitim işleri | Zincirleme | Eğitim işi, önerinin ayarlarını uygular |

Silme engelleri arayüzde onaydan **önce** denetlenir ve nedeni Türkçe gösterilir (ör. "çalışan eğitim işi silinemez").

### 5.2 Tablolar

| Tablo | Başlıca alanlar |
|---|---|
| **Kullanicilar** | KullaniciAdi (benzersiz, büyük/küçük harf duyarsız), AdSoyad, Eposta, Rol (Yönetici / Kullanıcı), AktifMi, SifreHash, SonGirisTarihi |
| **Projeler** | Ad, Aciklama, KullaniciId |
| **VeriSetleri** | Ad, DosyaYolu, Format (CSV / JSON / Metin), ProjeId; analiz sonucu: DosyaBoyutuBayt, OrnekSayisi, OrtalamaTokenSayisi, MaksimumTokenSayisi, Dil, GorevTuru, AnalizOzeti, AnalizTarihi |
| **Modeller** | Ad (benzersiz), Aile, ParametreMilyar, BaglamUzunlugu, Uzmanlik (Genel / Kod / Matematik), HuggingFaceId, OllamaEtiketi, Lisans, Aciklama, AktifMi. Tahmini LoRA / QLoRA belleği parametre sayısından hesaplanır (sütun değil) |
| **Oneriler** | VeriSetiId, QwenModelId, Strateji (Kural Tabanlı / Yapay Zekâ), StratejiNotu, YapayZekaModeli, YanitSuresiMs, HedefVramGb, Gerekce, AyarlarDuzenlenmeTarihi; LoRA ayarları aynı tabloda `Lora_*` sütunları |
| **EgitimIsleri** | Ad, OneriId, Mod (Simülasyon / Colab), Durum (Bekliyor / Çalışıyor / Bitti, indeksli), IlerlemeYuzdesi, MevcutEpoch, SonKayip, BaslangicTarihi, BitisTarihi, KayipGecmisi, DisaAktarmaTarihi |

**LoRA ayarları** (`LoraAyarlari`) bir **değer nesnesidir**: kendi kimliği yoktur, önerinin parçasıdır (kompozisyon) ve EF Core'da
"owned type" olarak önerinin satırında saklanır: Rank, Alpha, Dropout, OgrenmeOrani, BatchBoyutu, GradyanBirikimi, EpochSayisi,
MaksimumDiziUzunlugu, QLoraKullan, HedefModuller. Değerler yalnızca kurucuda, aralık doğrulamasıyla atanır.

**Loss geçmişi** `KayipGecmisi` sütununda `epoch;loss|epoch;loss` metni olarak tutulur (`KayipNoktasi` çözer/ekler); ayrı tablo
gerektirmez ve eğitim ekranı pencere yeniden açıldığında eğriyi bundan çizer.

## 6. Sınıf yapısı

### 6.1 Veri seti analizi (`Analiz/`)

```mermaid
classDiagram
    class DatasetAnalyzer {
        <<abstract>>
        +Analiz(dosyaYolu) AnalizSonucu
        +Onizle(dosyaYolu, adet) OkumaSonucu
        #OrnekleriOku(icerik, yol)* OkumaSonucu
        #GorevTuruTahminEt(okuma) (GorevTuru, string)
    }
    DatasetAnalyzer <|-- CsvAnalyzer
    DatasetAnalyzer <|-- JsonAnalyzer
    DatasetAnalyzer <|-- TextAnalyzer
    AnalyzerFactory ..> DatasetAnalyzer : üretir
```

- **Template Method:** `Analiz` akışı sabittir (dosyayı oku → örnekleri ayrıştır → token/dil → görev türü → sonuç);
  biçime özgü adım `OrnekleriOku` soyut, görev tahmini sanaldır (`TextAnalyzer` alan adı olmadığı için ezer).
- **Factory:** `AnalyzerFactory` uzantıdan analizciyi üretir; servis yalnızca soyut türü bilir.
- Sonuç değiştirilemez `record` (`AnalizSonucu`); biçim hataları satır numaralı Türkçe `AnalizException`.

### 6.2 Öneri motoru (`OneriMotoru/`)

```mermaid
classDiagram
    class IModelRecommender {
        <<interface>>
        +OnerAsync(OneriGirdisi) OneriTaslagi
    }
    IModelRecommender <|.. RuleBasedRecommender
    IModelRecommender <|.. LlmRecommender
    LlmRecommender --> OllamaIstemcisi
    OneriServisi --> IModelRecommender
```

- **Strategy:** iki strateji aynı arayüzü uygular; `OneriServisi` seçilen stratejiyi çalıştırır, yapay zekâ başarısız olursa
  (`OllamaException`, zaman aşımı, model yok) kural tabanlıya geçer ve nedeni kaydeder.
- Stratejiler veritabanı bilmez: `OneriGirdisi` alır, `OneriTaslagi` döner; kaydı servis yapar.
- Yapay zekâ yalnızca `RuleBasedRecommender.UygunModeller` listesinden seçebilir (JSON şemasıyla zorlanır); yanıt denetlenir.
- `GpuProfili` (record) hedef bellek; `EgitimSuresiTahmini` (saf record) öneri kartındaki kaba süre tahmini.

### 6.3 Eğitim (`Egitim/`, `Domain/TrainingJob`)

```mermaid
stateDiagram-v2
    [*] --> Bekliyor
    Bekliyor --> Calisiyor : Başlat
    Calisiyor --> Bitti : tamamlandı
    Calisiyor --> Bekliyor : Durdur / yarım kaldı
    Bitti --> [*]
```

- `TrainingJob` geçişleri kendisi denetler; kural dışı geçiş `DurumGecisiException`.
- `EgitimSimulatoru` saf ve deterministiktir (tohum = iş Id): `EgitimPlani` alır, loss noktaları üretir.
- `DogrulamaKaybi` (saf): eğitim kaybından simüle doğrulama kaybı türetir; az veride ezberlemeyi gösterir, kaydedilmez.
- `EgitimYoneticisi`: arka planda çalıştırma, olaylar, durdurma.

### 6.4 Colab'a dışa aktarım (`DisaAktarim/`)
Soyut `DisaAktarici` → `JsonDisaAktarici`, `YamlDisaAktarici`, `NotebookDisaAktarici`, `BeniokuDisaAktarici`.
Hepsi aynı `EgitimYapilandirmasi`'ndan (tek kaynak) üretir ve diske yazmaz; dosyaları `ColabDisaAktarmaServisi` yazar.
Yeni biçim = yeni alt sınıf + DI satırı (Açık/Kapalı ilkesi).

### 6.5 Raporlar (`Raporlar/`)
Soyut `Rapor` (Template Method `Olustur`: filtrele → satırlar → özet) → generic `Rapor<TSatir>` → `ProjeOzetiRaporu`,
`VeriSetiRaporu`, `OneriRaporu`, `EgitimIsleriRaporu`. Rapor arayüzü bilmez; sütunlarını `RaporKolonu` (alan, başlık, pay, biçim,
alt toplam, rozet türü) ile tanımlar ve ekran tabloyu bu tanımdan kurar. `RaporFiltresi` kurucuda doğrulanır.

### 6.6 Ortak arayüz altyapısı (`Views/Ortak/`)

| Sınıf | Görev |
|---|---|
| `CrudView<T>` (soyut, generic) | Liste ekranlarının ortak akışı (Template Method): veri getir, sütun tanımla, ekle/düzenle/sil, silme engeli |
| `ListeKontrolu` | Arama kutusu + tablo + boş liste mesajı + aktarma; `CrudView` bunu içerir (kompozisyon) |
| `KayitDialogu` | Ekle/düzenle formlarının tabanı (LayoutControl, Kaydet/Vazgeç, doğrulama) |
| `ZorunluAlanKontrolu` | Zorunlu alan uyarı simgeleri (`DXErrorProvider`) |
| `RozetCizici` | Tablo hücresinde renkli durum etiketi |
| `Stil`, `TemaRenkleri` | Ortak ölçüler, kart çizimi, renkler (tek kaynak) |
| `OzetKarti`, `KartPaneli`, `GirisVitrini` | Kendi çizilen kartlar ve giriş paneli |
| `TabloAktarici` | PDF / Excel / yazdırma (ekrandaki tablo neyse o) |
| `FormBoyutlandirma` | Pencereyi yerleşimin istediği boyuta göre ayarlar (ekran ölçeğinden bağımsız) |

## 7. Tasarım kararları

| Karar | Gerekçe |
|---|---|
| Gerçek eğitim yerine simülasyon + Colab dışa aktarımı | Hedef kitlede GPU yok; simülasyon süreci öğretir, Colab gerçek eğitimi ücretsiz sağlar |
| Yerel yapay zekâ (Ollama, WSL2) | İnternet ve API anahtarı gerektirmez, veri bilgisayardan çıkmaz |
| Yapay zekâya kural tabanlı geri dönüş | Ollama kapalıyken de uygulama tam çalışır; kullanıcı hangi yöntemin kullanıldığını her zaman görür |
| Yapay zekâ yanıtının denetlenmesi | Küçük model aralık dışı değer üretebilir; uygulama düzeltir ve gerekçeye "denetim" maddesi ekler |
| Kısa istem, sabit başlangıç, ısıtma, `keep_alive` | Model CPU'da yavaş (~2–3 token/sn); bekleme süresini azaltmak için |
| Generic repository ve generic `CrudView<T>` | Altı varlık için tekrar eden kod tek yerde; yeni ekran az kodla eklenir |
| CRUD ekranlarının tasarımcı yerine koddan kurulması | WinForms tasarımcısı generic taban sınıfları açamaz |
| LoRA ayarlarının değer nesnesi olması | Kimliği olmayan, öneriye ait değişmez ayar grubu; tek tabloda saklanır |
| Loss geçmişinin metin sütununda tutulması | Yalnızca grafik için okunur; ayrı tablo gereksiz karmaşıklık olurdu |
| Saf (pure) hesap sınıfları (analiz, strateji, simülatör, süre, doğrulama kaybı) | Veritabanı ve arayüzden bağımsız, deterministik, birim testi kolay |
| Ekran eylemlerinin yalnızca şeritte olması | Tek bir eylem yeri; ekranlar sade kalır |
| Tek tema ve tek vurgu rengi (WXI mavisi) | Tutarlı görünüm; istisnalar bilinçli: lacivert menü, ana sayfa kart renkleri, durum renkleri |
| Ekran ölçeğine duyarlı yerleşim | Sabit piksel yerine mantıksal ölçü; pencere boyutu içerikten hesaplanır (%125 ve üzerinde kesilme olmaz) |
| Kendi çizilen kartların opak olması | Saydam kontroller kaydırmada ana zemini tekrar tekrar çizdiriyordu (adım ~74 ms → ~11 ms) |

## 8. Arayüz tasarım ilkeleri

- WXI teması, tek vurgu rengi; menü ve şeritte DevExpress SVG simgeleri.
- Listeler: arama kutusu, renkli durum etiketleri (Bekliyor gri, Çalışıyor turuncu, Bitti yeşil), boş listede yönlendirici mesaj,
  sütunlar pencereye sığar (yatay kaydırma yok), başlıklar kesilmez.
- Formlar: LayoutControl ile hizalı alanlar, zorunlu alanlarda uyarı simgesi, Türkçe hata mesajları.
- Sonuç pencereleri (analiz, öneri kartı, eğitim ekranı) ortak kart görünümünü kullanır.
- Terimler kullanıcıya açıklanır: öneri kartında ⓘ ipuçları, tahmini sürenin nasıl hesaplandığı, simülasyon olduğunun belirtilmesi.

## 9. Hata yönetimi ve doğrulama

| Katman | Hata türü | Kullanıcıya |
|---|---|---|
| Domain | `DogrulamaException` (aralık, zorunlu alan) | Formda Türkçe mesaj |
| Servis | `IsKuraliException`, `DurumGecisiException` | Uyarı kutusu (ör. "Bu dosya bu projeye zaten eklenmiş.") |
| Repository | `VeriErisimException` | "Kayıt açılamadı" vb. hata kutusu |
| Analiz / dosya | `AnalizException` (satır numaralı) | Analiz durur, hatanın yeri gösterilir |
| Yapay zekâ | `OllamaException`, zaman aşımı, iptal | Kural tabanlı öneriye geçilir, kartta turuncu not |
| Dışa aktarma | Dosya kilitli / izin yok | Türkçe mesaj, işlem iptal |

## 10. Bilinen sınırlamalar

- Token sayıları tahminidir (karakter tabanlı; Türkçe ~3, İngilizce ~4 karakter = 1 token).
- Eğitim süresi tahmini ve doğrulama kaybı simülasyondur; gerçek eğitimde değerler farklı olur (arayüzde belirtilir).
- Yapay zekâ önerisi CPU'da 30–70 sn sürebilir.
- Uygulama yalnızca Windows'ta çalışır (Windows Forms, DevExpress WinForms).

## 11. Geliştirme süreci

Her adım ayrı commit olarak geliştirilmiş ve kullanıcı kontrolünden sonra ilerlenmiştir:

1. Şablon temizliği, Türkçe kabuk ve menü
2. Domain + EF Core / SQLite + Qwen kataloğu
3. Generic repository katmanı
4. CRUD ekranları ve giriş ekranı (ortak altyapı, Kullanıcılar, Model Kataloğu, Projeler)
5. Veri setleri ve analizci hiyerarşisi
6. Öneri motoru (kural tabanlı, yapay zekâ + Ollama)
7. Eğitim işleri: durum makinesi, simülatör ve canlı eğitim ekranı, Colab dışa aktarımı
8. Ana sayfa ve raporlar
9. Arayüz cilalama (kabuk, giriş ekranı ve simge, akıcılık, analiz önizlemesi, ayar açıklamaları, süre tahmini, doğrulama kaybı)
