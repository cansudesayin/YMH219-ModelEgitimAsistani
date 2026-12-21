# Rapor Notları

Her geliştirme adımının sonunda eklenen kısa notlar. Proje raporu, ER şeması ve UML sınıf
diyagramı hazırlanırken malzeme olarak kullanılacak.

---

## Adım 1 — Şablon temizliği, Türkçe kabuk ve menü

**Eklenen / değişen sınıflar**

| Sınıf | Tür | Görev |
|---|---|---|
| `AccordionShellForm` | `RibbonForm`'dan türetilmiş form | Ana pencere; menüyü kurar, seçilen ekranı gösterir |
| `MenuOgesi` | `record` | Bir menü öğesinin verisi: grup, başlık, ikon, ekran tipi |
| `MenuTanimlari` | `static class` | Tüm menü öğelerinin tek kaynağı |
| `YapimAsamasindaView` | `XtraUserControl`'dan türetilmiş | Henüz yazılmamış ekranlar için geçici sayfa |
| `Program` | `static class` | Giriş noktası; DI konteynerini kurar, kültürü tr-TR yapar |

Silinenler: şablonun örnek `Customer`, `Order`, `OrderItem`, `Product`, `PersonPrefix` modelleri,
`DataService` ve üç örnek ekran (`DataGridView`, `EditFormView`, `BarChartView`).

**OOP kavramları**
- **Kalıtım:** `AccordionShellForm : RibbonForm`, `YapimAsamasindaView : XtraUserControl`.
- **Kapsülleme:** `Services { get; private set; }`, dışarıdan okunur, yalnızca sınıf içinden atanır.
- **Yapıcı aşırı yükleme:** parametresiz yapıcı tasarımcı için; parametreli yapıcı `: this()` ile zincirlenir.
- **Değiştirilemez veri nesnesi:** `MenuOgesi` bir `record`; değer eşitliği ile karşılaştırılır.
- **Bağımlılık enjeksiyonu / gevşek bağlılık:** ekranlar `IServiceProvider` üzerinden üretilir, kabuk
  form somut ekran sınıflarını tanımaz, yalnızca `Type` bilgisini bilir.
- **Lazy loading:** sayfa içeriği yalnızca ilk açıldığında oluşturulur (`QueryControl` olayı).

**UML için**
- `AccordionShellForm` ──uses──▶ `MenuTanimlari` ──contains 1..*──▶ `MenuOgesi`
- `AccordionShellForm` ──creates──▶ `YapimAsamasindaView` (ekran tipi tanımsızsa)

**Karşılaşılan zorluklar**
- Şablon menüsü tasarımcıda sabit tanımlıydı ve her ekran için ayrı bir `NavigationPage` gerekiyordu.
  8 ekran için bunu tasarımcıda elle çoğaltmak yerine menü listeden kodla üretildi.
- Şablondaki `PersonPrefix`, WPF'ye özgü `pack://` resim yolları kullanıyordu; WinForms'ta işe yaramadığı için silindi.
- DevExpress ikon adları, kurulu `DevExpress.Images` kütüphanesindeki listeden doğrulandı.

---

## Adım 2 — Domain katmanı, EF Core + SQLite, Qwen kataloğu

**Eklenen sınıflar**

| Sınıf | Klasör | Tür / Görev |
|---|---|---|
| `Varlik` | Domain | **Soyut** taban sınıf: `Id`, `OlusturmaTarihi` |
| `Kullanici`, `Proje`, `VeriSeti`, `QwenModel`, `Oneri`, `TrainingJob` | Domain | `Varlik`'tan türeyen varlıklar (6 tablo) |
| `LoraAyarlari` | Domain | Değer nesnesi; `Oneri`'nin parçası (owned type) |
| `DogrulamaException`, `DurumGecisiException` | Domain | Özel istisnalar (`Exception` / `InvalidOperationException`'dan türetilmiş) |
| `Dogrula` | Domain | Ortak doğrulama metotları (Türkçe mesajlar); generic `Aralik<T>` |
| `SifreHasher` | Domain | PBKDF2-SHA256 + tuz ile şifre hash'leme |
| `EnumUzantilari` | Domain | `GorunenAd()` uzantı metodu (`[Display]` adını okur) |
| Enum'lar | Domain | `KullaniciRolu`, `VeriFormati`, `GorevTuru`, `ModelUzmanligi`, `OneriStratejisi`, `EgitimDurumu`, `EgitimModu` |
| `AppDbContext` | Data | EF Core bağlamı; 6 `DbSet` |
| `...Yapilandirmasi` (6 adet) | Data | `IEntityTypeConfiguration<T>` uygulamaları: tablo adları, uzunluklar, ilişkiler |
| `QwenKatalogu` | Data | 12 Qwen modelinden oluşan başlangıç verisi |
| `VeritabaniBaslatici` | Data | DB oluşturma + seed (katalog, `admin` / `admin123`) |

**OOP kavramları ve yerleri**
- **Soyutlama + kalıtım:** `abstract class Varlik` → 6 varlık sınıfı. Ortak alanlar tek yerde.
- **Kapsülleme:** tüm varlık özellikleri `private set`. Değişiklik yalnızca doğrulama yapan
  `Guncelle(...)`, `SifreDegistir(...)`, `Baslat()` gibi metotlarla olur. Nesne hiçbir zaman geçersiz durumda olamaz.
  - `Kullanici`: şifre dışarıya hiç açılmaz; yalnızca `SifreDogruMu(sifre)` sorulabilir.
  - `QwenModel`: VRAM tahmini formülü sınıfın içinde (`TahminiLoraVramGb`, `TahminiQLoraVramGb`).
- **Durum makinesi (state):** `TrainingJob` → `Bekliyor → Çalışıyor → Bitti`; kural dışı geçişte `DurumGecisiException`.
- **Kompozisyon ("has-a"):** `Oneri` bir `LoraAyarlari` içerir; ayrı tablo yok, `Lora_*` sütunları.
- **Arayüz uygulama:** `IEntityTypeConfiguration<T>` (6 sınıf).
- **Özel istisna sınıfları (kalıtım):** `DogrulamaException : Exception`, `DurumGecisiException : InvalidOperationException`.
- **Generic metot ve kısıt:** `Dogrula.Aralik<T>(...) where T : IComparable<T>`.
- **Uzantı metodu:** `Enum.GorunenAd()`.
- **Yapıcı aşırı yükleme / gizleme:** her varlıkta EF için `private` parametresiz yapıcı + doğrulayan `public` yapıcı.
- **Primary constructor (C# 12):** `AppDbContext(DbContextOptions options)`, `VeritabaniBaslatici(IDbContextFactory ...)`.

**ER şeması**

```mermaid
erDiagram
    Kullanicilar ||--o{ Projeler : "sahibi (RESTRICT)"
    Projeler ||--o{ VeriSetleri : "içerir (CASCADE)"
    VeriSetleri ||--o{ Oneriler : "için (CASCADE)"
    Modeller ||--o{ Oneriler : "önerilen (RESTRICT)"
    Oneriler ||--o{ EgitimIsleri : "dayanır (CASCADE)"

    Kullanicilar { int Id PK
        string KullaniciAdi UK
        string AdSoyad
        string Eposta
        string Rol
        bool AktifMi
        string SifreHash
        datetime SonGirisTarihi }
    Projeler { int Id PK
        string Ad
        string Aciklama
        int KullaniciId FK }
    VeriSetleri { int Id PK
        string Ad
        string DosyaYolu
        string Format
        int ProjeId FK
        int OrnekSayisi
        int OrtalamaTokenSayisi
        int MaksimumTokenSayisi
        string Dil
        string GorevTuru
        datetime AnalizTarihi }
    Modeller { int Id PK
        string Ad UK
        string Aile
        real ParametreMilyar
        int BaglamUzunlugu
        string Uzmanlik
        string HuggingFaceId
        string OllamaEtiketi
        string Lisans
        bool AktifMi }
    Oneriler { int Id PK
        int VeriSetiId FK
        int QwenModelId FK
        string Strateji
        string StratejiNotu
        int Lora_Rank
        int Lora_Alpha
        real Lora_OgrenmeOrani
        int Lora_EpochSayisi
        bool Lora_QLora
        string Gerekce }
    EgitimIsleri { int Id PK
        int OneriId FK
        string Ad
        string Mod
        string Durum
        real IlerlemeYuzdesi
        real SonKayip
        datetime BaslangicTarihi
        datetime BitisTarihi }
```

**Karşılaşılan zorluklar**
- `Microsoft.EntityFrameworkCore.Sqlite` en güncel sürümü (11.x) .NET 11 istiyordu; proje .NET 10 olduğu için
  EF Core ve Hosting paketleri **10.0.16**'ya sabitlendi.
- WinForms projelerinde `System.IO` örtük `using` listesinde yok; csproj'a `<Using Include="System.IO" />` eklendi.
- SQLite `decimal` türünü sorgularda karşılaştıramıyor; parametre sayısı `double` olarak tutuldu.
- EF Core'un `private set` özelliklere ve `private` yapıcılara erişebilmesi sayesinde kapsülleme bozulmadan ORM kullanıldı.
- Enum'lar veritabanında sayı yerine metin (`"Bekliyor"`) olarak saklanıyor; DB dosyası dışarıdan okunabilir.
- Şema `EnsureCreated()` ile oluşturuluyor (migration yok). Geliştirme sırasında şema değişirse
  `bin\...\Veri` klasörünü silmek yeterli.

---

## Adım 3 — Generic repository katmanı

**Eklenen sınıflar**

| Sınıf | Tür / Görev |
|---|---|
| `IRepository<T> where T : Varlik` | Generic arayüz: `ListeleAsync`, `GetirAsync`, `BulAsync`, `SayAsync`, `EkleAsync`, `GuncelleAsync`, `SilAsync` |
| `Repository<T>` | Soyut generic taban sınıf; tüm CRUD kodu ve hata çevirisi burada |
| `KullaniciRepository`, `ProjeRepository`, `VeriSetiRepository`, `QwenModelRepository`, `OneriRepository`, `EgitimIsiRepository` | `Repository<T>`'den türeyen, tabloya özgü kısımları ezen sınıflar |
| `VeriErisimException` | Kullanıcıya gösterilebilir Türkçe mesajlı veritabanı istisnası |
| `ServisKayitlari` | `AddVeriKatmani()` DI uzantı metodu |

**OOP kavramları ve yerleri**
- **Generic arayüz + kısıt:** `IRepository<T> where T : Varlik`. Tek arayüz 6 tablonun hepsine hizmet eder.
- **Soyut sınıf:** `Repository<T>` doğrudan kullanılamaz; `abstract string VarlikAdi` alt sınıfta yazılmak zorundadır.
- **Polimorfizm (virtual/override):** alt sınıflar yalnızca farklı olan kısmı ezer:
  - `IliskileriEkle`: `ProjeRepository` → `Include(Kullanici)`; `EgitimIsiRepository` → `Oneri.QwenModel`, `Oneri.VeriSeti`
  - `Sirala`: `QwenModelRepository` → aile ve boyuta göre; `KullaniciRepository` → ada göre
  - `SilmeEngeliMesaji` / `TekrarKayitMesaji`: her tabloya özgü Türkçe mesaj
- **Template Method deseni:** `ListeleAsync` algoritmanın iskeletini sabit tutar, adımları (`IliskileriEkle`, `Sirala`) alt sınıflara bırakır.
- **Bağımlılığın tersine çevrilmesi (DIP):** ekranlar `IRepository<Proje>` ister, DI `ProjeRepository` verir.
- **Kapsülleme korunuyor:** `GuncelleAsync(id, p => p.Guncelle(...))`. Repository özelliklere doğrudan yazmaz,
  varlığın kendi doğrulayan metodunu çağırır.
- **Hata yönetimi:** tüm işlemler tek bir `CalistirAsync` metodundan geçer (try/catch tek yerde).
  `DbUpdateException` / `SqliteException`, `VeriErisimException`'a çevrilir.
  `DogrulamaException` ve `DurumGecisiException` olduğu gibi formlara ulaşır.

**UML için**
```
«interface» IRepository<T>  ◁┄┄  «abstract» Repository<T>  ◁──  KullaniciRepository, ProjeRepository, ...
Repository<T> ──uses──▶ IDbContextFactory<AppDbContext> ──creates──▶ AppDbContext
Repository<T> ──throws──▶ VeriErisimException
```

**Doğrulanan senaryolar** (geçici konsol programıyla, gerçek SQLite dosyası üzerinde)
- "ADMIN" ile arama "admin" kullanıcısını buluyor (NOCASE); şifre doğrulama doğru/yanlış şifrede çalışıyor.
- Aynı kullanıcı adı → "Bu kullanıcı adı zaten kullanılıyor."
- Geçersiz e-posta → `DogrulamaException` ("E-posta adresi geçerli biçimde değil").
- Projesi olan kullanıcıyı silme → "Bu kullanıcının projeleri olduğu için silinemez."
- Olmayan kaydı silme → "Proje kaydı bulunamadı..."
- Bekleyen işi tamamlama → `DurumGecisiException`.

**Karşılaşılan zorluklar**
- SQLite, `ON DELETE RESTRICT` ihlalini beklenen 787 (FOREIGNKEY) yerine **1811 (CONSTRAINT_TRIGGER)**
  koduyla bildiriyor. İlk denemede genel hata mesajı çıktı; iki kod da yakalanacak şekilde düzeltildi.
- WinForms'ta uzun ömürlü `DbContext` eski veri gösterme ve bellek sorunlarına yol açar. Bu yüzden her işlem için
  `IDbContextFactory` ile yeni bağlam açılıyor. Güncelleme de kaydı taze bağlamda okuyup değiştiriyor.
- SQLite metin karşılaştırması büyük/küçük harfe duyarlı. Kullanıcı adı ve model adı sütunlarına `NOCASE` eklendi.

---

## Adım 4a — Giriş ekranı ve oturum yönetimi

**Eklenen sınıflar**

| Sınıf | Tür / Görev |
|---|---|
| `IKimlikDogrulamaServisi` | Giriş işlemini tanımlayan arayüz |
| `KimlikDogrulamaServisi` | Arayüzün uygulaması: kullanıcıyı bulur, şifreyi hash ile doğrular, son girişi kaydeder |
| `KimlikDogrulamaException` | Özel istisna (`Exception`'dan türetilmiş) |
| `OturumBilgisi` | Singleton; aktif kullanıcıyı tutar (`AktifKullanici`, `YoneticiMi`) |
| `GirisForm` | `XtraForm`'dan türetilmiş giriş penceresi (LayoutControl + DXValidationProvider) |

**OOP kavramları ve yerleri**
- **Arayüz + bağımlılığın tersine çevrilmesi:** `GirisForm`, `IKimlikDogrulamaServisi`'ne bağımlıdır; somut sınıfı DI verir.
  Doğrulama yöntemi değişse form değişmez.
- **Sorumlulukların ayrılması (SRP):** form yalnızca arayüzle ilgilenir; şifre kontrolü serviste, kayıt erişimi repository'dedir.
- **Kapsülleme:** `OturumBilgisi.AktifKullanici` dışarıdan atanamaz; yalnızca `OturumAc` / `OturumKapat` değiştirir.
- **Singleton (DI ömrü):** tek `OturumBilgisi` örneği tüm ekranlarca paylaşılır.
- **Özel istisna ve katmanlı hata yönetimi:** servis `DogrulamaException` / `KimlikDogrulamaException` fırlatır,
  repository `VeriErisimException` fırlatır; form hepsini yakalayıp Türkçe mesaj gösterir. Beklenmeyen hata için son bir `catch` vardır.

**Güvenlik kararları**
- Şifre hiçbir yerde düz metin tutulmaz; PBKDF2 hash ile karşılaştırılır.
- "Kullanıcı yok" ve "şifre yanlış" aynı mesajı verir (kullanıcı adı tahmin edilemesin).
- Kullanıcı yoksa bile sahte bir hash doğrulaması yapılır (yanıt süresinden kullanıcı varlığı anlaşılmasın).
- Pasif hesap uyarısı yalnızca doğru şifre girildikten sonra gösterilir.

**Arayüz:** LayoutControl ile hizalı alanlar, boş alanda uyarı simgesi, Enter ile giriş / Esc ile çıkış, işlem sırasında
düğmeler kilitlenir (çift tıklama engeli), şifreyi göster onay kutusu. Giriş yapılmadan ana pencere açılmaz.

**Doğrulanan senaryolar** (geçici konsol programı): doğru giriş, büyük harfle giriş (`ADMIN`), yanlış şifre,
olmayan kullanıcı, boş alanlar, pasif hesap (doğru ve yanlış şifreyle), son giriş tarihinin kaydı.

**Karşılaşılan zorluklar**
- DevExpress `LabelControl` içindeki `<br>` etiketi satır atlatmadı; başlık ve alt başlık ayrı etiketlere bölündü.
- Hata mesajı alanı gizlenip gösterilince yerleşim kayıyordu; alan sabit yükseklikle her zaman yer ayırıyor.
- Giriş formu `Application.Run` yerine `ShowDialog` ile açıldı; böylece "Çıkış" ya da pencereyi kapatmak ana formu hiç açmaz.

---

## Adım 4b — Ortak liste/form altyapısı, tema sadeleştirme, Çıkış Yap

**Eklenen sınıflar** (`Views/Ortak/`)

| Sınıf | Tür / Görev |
|---|---|
| `CrudView<T>` | **Soyut + generic** CRUD ekranı: yükle, listele, yeni, düzenle, sil, yenile akışı |
| `ListeKontrolu` | Başlık + kayıt sayısı, düğme çubuğu, arama kutusu, tablo, boş liste mesajı |
| `KayitDialogu` | **Soyut** ekle/düzenle penceresi: LayoutControl, zorunlu alan simgesi, hata yönetimi |
| `RozetCizici` | Tablo hücrelerinde renkli, yuvarlak köşeli etiket (uzantı metodu) |
| `TemaRenkleri` + `Rozet` (record) | Tüm renklerin tek kaynağı; Bekliyor gri, Çalışıyor turuncu, Bitti yeşil |
| `Simgeler` | SVG simge yükleme yardımcısı |
| `TurkceYerellestirme` | DevExpress'in İngilizce yazılarını Türkçeleştiren `Localizer` türevleri |

Kabuk formunda tema/vurgu rengi seçicileri kaldırıldı; yerine **Oturum** grubu (kullanıcı adı, rol, Çıkış Yap) eklendi.
`Program.cs` artık giriş → ana pencere döngüsü çalıştırır: "Çıkış Yap" oturumu kapatıp giriş ekranına döner.

**OOP kavramları ve yerleri**
- **Template Method (iki yerde):**
  - `CrudView<T>`: akış sabit; alt sınıf yalnızca `Baslik`, `SutunlariTanimla()`, `YeniDialogOlustur()`,
    `DuzenleDialogOlustur(T)`, `KayitAdi(T)` adımlarını yazar. Üç CRUD ekranı bu sayede kısa kalır.
  - `KayitDialogu`: kayıt akışı (doğrula → kaydet → hata yakala) sabit; alt sınıf yalnızca `KaydetAsync()` yazar.
- **Soyut sınıf + `abstract` / `virtual` üyeler:** `Baslik`, `SutunlariTanimla` zorunlu (abstract);
  `BosListeMesaji`, `SilmeSorusu`, `VeriGetirAsync` isteğe bağlı özelleştirme (virtual).
- **Generic sınıf ve kısıt:** `CrudView<T> where T : Varlik`; repository türü derleme zamanında bellidir.
- **Kompozisyon:** `CrudView<T>` bir `ListeKontrolu` içerir (has-a); liste kontrolü veritabanını bilmez, yalnızca olay yükseltir.
- **Olay (event) tabanlı iletişim:** `YeniIstendi`, `DuzenleIstendi`, `SilIstendi`, `YenileIstendi`.
- **Strategy benzeri kullanım:** `RozetKolonuYap(kolon, değer → Rozet)` fonksiyonu dışarıdan verilir; çizici hangi değerin hangi renk olduğunu bilmez.
- **Uzantı metodu:** `GridView.RozetKolonuYap(...)`.
- **record:** `Rozet(Metin, Renk)`.
- **Kalıtım (kütüphane sınıfından):** `TurkceGridYerellestirici : GridLocalizer`, `TurkceEditorYerellestirici : Localizer`.

**Tasarım kurallarının karşılanması**
- Listelerde arama kutusu (tablonun yerleşik arama paneli), boş listede yönlendirici mesaj, aramada sonuç yoksa ayrı mesaj.
- Formlarda LayoutControl, zorunlu alanlarda `*` ve uyarı simgesi; sunucu tarafı doğrulama hatası ilgili kutunun yanında işaretlenir.
- Düğmelerde DevExpress SVG simgeleri; Düzenle/Sil yalnızca satır seçiliyken etkin.

**Karşılaşılan zorluklar**
- **SVG simgeleri görünmüyordu (1. adımdan beri):** DevExpress yoldaki boşlukları `%20` bekliyor; `"svgimages/business objects/..."`
  yazılınca `GetSvgImage` hata vermeden `null` dönüyor. `Simgeler.Al()` ile tek noktadan çözüldü, menü simgeleri de düzeldi.
- **`<br>` satır atlatmıyor** (HTML etiketli `LabelControl`): "yapım aşamasında" ekranında da aynı sorun vardı; iki ayrı etikete bölündü.
- **.NET 10 WinForms uyarısı WFO1000 (hata olarak):** `Control`'den türeyen sınıftaki herkese açık özellikler için
  `[DesignerSerializationVisibility(Hidden)]` gerekiyor.
- Windows'ta `Dock` sırası: önce `Fill`, sonra üstteki paneller eklenmeli (en son eklenen en dışta durur).
- Tablo hücresini özel çizdirirken (`CustomDrawCell`) önce arka plan boyanmalı, yoksa seçili satır rengi kaybolur.
- Görsel doğrulama: ekranlar geçici bir programda `DrawToBitmap` ile görüntüye çevrilip incelendi.

---

## Adım 4b düzeltmesi — Ekran ölçeklendirmesi ve uyarı simgeleri

Kullanıcı testinde giriş ekranında iki sorun bulundu: (1) boş alan uyarısı ve "Kullanıcı adı veya şifre hatalı." mesajı görünmüyordu,
(2) pencere küçük kalıyor, kaydırma çubuğu çıkıyor, düğmeler görünmüyordu.

**Kök nedenler**
- **Ölçeklendirme:** Windows %125 ölçekte. DevExpress yerleşim öğelerini büyütüyor (ölçüm: 40→50, 44→55, 36→45 piksel),
  ama koddan verilen pencere boyutu (420×360) büyümüyordu. İçerik 421 piksel istiyor, pencere 360 veriyordu → kaydırma çubuğu;
  hata mesajı alanı tam kesik bölgede kaldığı için hiç görünmüyordu. Önceki testler ölçeklendirmesiz çalıştığı için sorun yakalanmamıştı.
- **Uyarı simgesi:** `DXValidationProvider.Validate()` doğru çalışıyor (false dönüyor) ama bu projede simgeyi hiç çizmiyor.
  Yalnızca `ConditionValidationRule` yolu denenmemişti; ayrı bir deneyle `DXErrorProvider.SetError` yönteminin çizdiği doğrulandı.

**Çözüm**
- `FormBoyutlandirma`: pencere yüksekliği `LayoutControl.Root.MinSize`'dan (zaten DPI'a göre ölçeklenmiş) hesaplanır; genişlik `LogicalToDeviceUnits`
  ile büyütülür. `OnLoad` ve `OnShown`'da uygulanır; `AutoScroll = false`.
- `ZorunluAlanKontrolu`: `DXErrorProvider` ile boş zorunlu alanların yanında uyarı simgesi; yazmaya başlayınca kalkar. Giriş formu ve `KayitDialogu` ortak kullanır.
- Giriş formu boş alanda ayrıca "Lütfen kullanıcı adınızı ve şifrenizi girin." mesajını gösterir.
- `ListeKontrolu`: tüm sabit pikseller `LogicalToDeviceUnits` ile ölçeklenir (aynı sorun liste ekranlarında da çıkacaktı).
- `KayitDialogu` yapıcısından yükseklik parametresi kaldırıldı; yükseklik içerikten hesaplanır.

**OOP:** kompozisyon (`ZorunluAlanKontrolu` ve `FormBoyutlandirma` iki farklı form tarafından paylaşılıyor); kod tekrarı yerine tek sınıf.

**Ders:** görsel testler yüksek DPI modunda (`PerMonitorV2`) ve gerçek ekran ölçeğinde yapılmalı; sabit piksel boyutu yazılmamalı.

---

## Adım 4c — Kullanıcılar ekranı, şifre değiştirme, iş kuralları

**Eklenen / değişen sınıflar**

| Sınıf | Tür / Görev |
|---|---|
| `KullanicilarView : CrudView<Kullanici>` | Kullanıcılar listesi; yalnızca sütunlar, pencereler ve yetki kuralı yazıldı |
| `KullaniciFormu : KayitDialogu` | Ekle/düzenle penceresi; yalnızca alanlar ve `KaydetAsync()` |
| `SifreDegistirFormu : KayitDialogu` | Oturum açan kullanıcının kendi şifresini değiştirmesi (şeritte "Şifremi Değiştir") |
| `KullaniciServisi` | **İş kuralları** servisi: ekle, güncelle, sil, şifre değiştir |
| `IsKuraliException` | Veri geçerli ama kural gereği izin verilmeyen işlem için özel istisna |
| `EnumKutusu` | Generic metot: her enum için Türkçe adlı açılır kutu (Rol, ileride Uzmanlık/Format) |

`CrudView<T>`'e iki yeni genişleme noktası eklendi: `ErisimEngeli` (yetki) ve `KayitSilAsync` (silmeden önce iş kuralı).
`KayitDialogu`'na yan yana alan (`yanina`) ve `HataAlaniEsle` eklendi.

**İş kuralları (KullaniciServisi)**
- Oturum açan kullanıcı kendi hesabını silemez, pasif yapamaz, yönetici yetkisini kaldıramaz.
- Sistemde her zaman en az bir **aktif yönetici** kalır (son yönetici silinemez / pasif yapılamaz / yetkisi alınamaz).
- Projesi olan kullanıcı silinemez (repository'nin FK mesajı).
- Kullanıcı adı benzersiz (büyük/küçük harf duyarsız), boşluk içeremez; şifre en az 6 karakter.
- Düzenlerken şifre alanı boşsa şifre değişmez. Şifre değiştirirken mevcut şifre doğrulanır, yeni şifre eskisiyle aynı olamaz.
- Yetki: Kullanıcılar ekranı yalnızca **yöneticilere** açıktır; diğerleri "yalnızca yöneticilere açıktır" mesajı görür, düğmeler kilitlidir.
- Varsayılan şifre (`admin123`) kullanılıyorsa ana pencere açılırken güvenlik uyarısı çıkar ve şifre değiştirme önerilir.

**OOP kavramları ve yerleri**
- **Kalıtım + Template Method:** `KullanicilarView`, `CrudView<T>`'ten; `KullaniciFormu` ve `SifreDegistirFormu`, `KayitDialogu`'ndan türer.
  Üç sınıf da kısa: ortak akış taban sınıflarda.
- **Polimorfizm (override):** `ErisimEngeli`, `BosListeMesaji`, `KayitSilAsync`, `SutunlariTanimla`, `YeniDialogOlustur`, `KaydetAsync`.
- **Katmanlı mimari / sorumlulukların ayrılması:** ekran → `KullaniciServisi` (kurallar) → `IRepository<Kullanici>` (veri). Ekran kural bilmez, repository yetki bilmez.
- **Bağımlılık enjeksiyonu:** `KullanicilarView` yapıcısı (primary constructor) servis, repository ve oturumu DI'dan alır.
- **Generic metot:** `EnumKutusu.Olustur<T>() where T : struct, Enum`.
- **Kapsülleme:** şifre hiçbir ekrana taşınmaz; yalnızca `SifreDegistir` / `SifreDogruMu` kullanılır.
- **Özel istisna hiyerarşisi:** `DogrulamaException` (girdi hatası), `IsKuraliException` (kural ihlali), `VeriErisimException` (veritabanı) — her biri ekranda farklı şekilde ele alınır.

**Doğrulanan senaryolar** (gerçek SQLite, geçici program): 20 servis senaryosu (kendini silme/pasif yapma/yetki kaldırma, son yönetici koruması,
aynı kullanıcı adı, kısa şifre, boşluklu ad, projesi olan kullanıcıyı silme, şifre değiştirme hataları) ve %125 ölçekte 6 ekran/hata durumu
(liste, yönetici olmayan erişimi, boş zorunlu alan, şifre tekrarı uyuşmuyor, kendi hesabı düzenleme, yanlış mevcut şifre).

**Karşılaşılan zorluklar**
- Uzun form (7 alan) %125'te çok yükseliyordu; Rol/Durum ve Şifre/Şifre tekrarı **yan yana** yerleştirilerek kısaltıldı.
- DevExpress, `CheckEdit` içeren yerleşim öğesinin etiketini kendiliğinden gizliyor; `TextVisible = true` ile zorlandı.
- Domain sınıfı hata alanını "Şifre" diye adlandırıyor, şifre değiştirme formunda alan "Yeni şifre"; hatanın doğru kutuda işaretlenmesi için `HataAlaniEsle` eklendi.
- Generic metotta `T?` parametresi tür çıkarımını bozdu; tür argümanı açıkça verildi.
- Silme kuralı için ayrı servis gerekti: `CrudView<T>` doğrudan repository'yi çağırıyordu; `KayitSilAsync` genişleme noktası eklendi.

### Adım 4c düzeltmeleri
- **Silme onayı sırası:** `CrudView<T>.SilmeEngeliniBulAsync` (virtual, varsayılan null) onaydan ÖNCE çağrılır; engel varsa yalnızca uyarı gösterilir.
  Kural `KullaniciServisi.SilmeEngeliniBulAsync` içinde tek yerde durur, `SilAsync` aynı kuralı güvenlik ağı olarak tekrar uygular (Template Method + tek sorumluluk).
  Artık bağlı kaydı olan her ekran (Proje, Veri Seti...) aynı davranışı bu genişleme noktasıyla alır.
- **Menü yetkisi:** `MenuOgesi` record'una `YalnizcaYonetici` eklendi; kabuk menüyü kurarken oturumdaki role göre süzer.

---

## Adım 4d — Model Kataloğu ekranı

**Eklenen sınıflar**

| Sınıf | Tür / Görev |
|---|---|
| `ModelKatalogView : CrudView<QwenModel>` | Katalog listesi: model, aile, parametre, bağlam, uzmanlık, tahmini LoRA/QLoRA VRAM, Ollama, durum rozeti |
| `ModelFormu : KayitDialogu` | Ekle/düzenle; `SpinEdit` ile sayı girişi, `EnumKutusu` ile uzmanlık, `MemoEdit` ile açıklama |
| `ModelKatalogServisi` | Ekle/güncelle/sil + `SilmeEngeliniBulAsync` (önerisi olan model silinemez) |

`ListeKontrolu.KolonEkle`'ye `sayisal` seçeneği eklendi (sayı biçimi: `0.0##`, `N0`).

**OOP kavramları**
- **Kapsülleme:** tüm doğrulama `QwenModel` içinde (private set + `Guncelle`); form/servis kuralı tekrar yazmaz. Hesaplanan özellikler (`TahminiLoraVramGb`, `BoyutSinifi`) sınıfta saklı, listede doğrudan sütun olarak gösterilir.
- **Kalıtım + Template Method + Polimorfizm:** `ModelKatalogView` ve `ModelFormu` taban sınıflardan türer; 4c'de eklenen `SilmeEngeliniBulAsync` bu ekranda da kullanıldı (ek kod yok, yalnızca override).
- **Generic:** `EnumKutusu.Olustur<ModelUzmanligi>()`, `CrudView<QwenModel>`.
- **Katmanlı mimari:** ekran → `ModelKatalogServisi` → `IRepository<QwenModel>` / `IRepository<Oneri>`.

**Kurallar:** model adı benzersiz (büyük/küçük harf duyarsız); Hugging Face kimliği `kurum/model` biçiminde; parametre 0,1–1000 milyar; bağlam 512–1.048.576; önerilerde kullanılmış model silinemez, pasif yapılabilir (pasif modeller öneri motorunda dikkate alınmaz).

**Doğrulananlar:** 12 modelin seed ile yüklenmesi, kopya ad, hatalı HF kimliği, geçersiz bağlam, önerili modeli silme engeli (gerçek SQLite); %125'te liste, boş form, domain hatasının doğru kutuda gösterimi.

**Zorluklar:** `KolonEkle` biçim verilince sütunu hep tarih yapıyordu → `sayisal` seçeneği. Domain'in hata alan adı ile form başlığı aynı olduğundan `HataAlaniEsle` yalnızca Hugging Face alanında gerekti.

### Adım 4d düzeltmesi — Model Kataloğu yetkisi
Katalog herkese görünür ama ekleme/düzenleme/silme yalnızca yöneticiye açık. `CrudView<T>`'e `DegisiklikYapilabilir` (virtual) kancası,
`ListeKontrolu`'na `SadeceOkunur` özelliği eklendi: Yeni/Düzenle/Sil kilitli, çift tıklama düzenlemeyi açmaz, arama ve Yenile çalışır,
kayıt sayısı etiketi "salt okunur" uyarısını gösterir. `ModelKatalogView` yalnızca `oturum.YoneticiMi` döndüren tek satırlık override yazdı (polimorfizm).

---

## Adım 4e — Projeler ekranı

**Eklenen sınıflar**

| Sınıf | Tür / Görev |
|---|---|
| `ProjelerView : CrudView<Proje>` | Proje listesi (proje, sahip, veri seti sayısı, açıklama, tarih) |
| `ProjeFormu : KayitDialogu` | Ekle/düzenle; sahip seçimi, açıklama (`MemoEdit`) |
| `ProjeServisi` | Yetki + iş kuralları: kimin hangi projeyi görüp değiştirebileceği |
| `Proje.VeriSetiSayisi` | `[NotMapped]` hesaplanan özellik (liste ve silme uyarısı için) |

**Kurallar:** Yönetici tüm projeleri görür ve sahibi seçer; normal kullanıcı yalnızca kendi projelerini görür, proje kendi adına oluşur
(sahip kutusu kilitli). Sahip aktif kullanıcı olmalı. Başkasının projesi değiştirilemez/silinemez. Yetki **serviste** denetlenir, ekranın gizlemesine güvenilmez.
Proje silinince veri setleri (ve onlara bağlı öneri/eğitim) **CASCADE** ile silinir; onay sorusu bunu veri seti sayısıyla açıkça söyler.
Kullanıcılar ekranındaki "projesi olan kullanıcı silinemez" kuralı artık uygulamada da görülebilir.

**OOP kavramları**
- **Kalıtım/Template Method/polimorfizm:** `SilmeSorusu`, `VeriGetirAsync`, `SilmeEngeliniBulAsync`, `KayitSilAsync` override'ları (ekran yalnızca farkı yazar).
- **Katmanlı mimari ve yetki:** ekran → `ProjeServisi` (yetki) → repository. `ProjeServisi` `OturumBilgisi`'ni DI ile alır.
- **Kapsülleme:** `Proje.Guncelle` doğrulaması; `VeriSetiSayisi` sınıf içinde hesaplanır.
- **İlişkili tablolar:** Proje–Kullanıcı (N–1, RESTRICT), Proje–VeriSeti (1–N, CASCADE); listede `Kullanici.AdSoyad` ilişkili alan olarak gösterilir.

**Doğrulananlar (gerçek SQLite):** 3 rollü senaryo (başkası adına ekleme, başkasının projesini düzenleme/silme, pasif sahip, kısa ad, olmayan proje),
liste filtreleme, sahip adayları, cascade (2 veri seti projeyle silindi); %125'te yönetici/normal kullanıcı formu ve listeleri.

**Zorluklar:** `ImageComboBoxItem(string, int)` aşırı yüklemesi sayıyı simge indeksi sandığı için sahip kutusu boş görünüyordu; değer `object` olarak verildi.
Form yapıcısı eşzamanlı olduğundan sahip adayları liste yüklenirken (`VeriGetirAsync`) önceden alınıp ekranda saklanıyor.

---

## Adım 5a — Veri Setleri ekranı ve örnek veriler

**Eklenen sınıflar / dosyalar**

| Sınıf | Görev |
|---|---|
| `VeriSetleriView : CrudView<VeriSeti>` | Veri seti listesi (ad, proje, biçim, dosya, örnek, görev, analiz durumu rozeti) |
| `VeriSetiFormu : KayitDialogu` | Dosya seçme (`ButtonEdit` + `OpenFileDialog`), biçimin anında gösterimi, proje seçimi |
| `VeriSetiServisi` | Yetki (yalnızca kendi projeleri), dosya denetimi, tekrar kontrolü |
| `VeriSeti.DosyaAdi` | `[NotMapped]` kısa dosya adı |
| `TemaRenkleri.AnalizRozeti` | "Analiz edildi" yeşil / "Analiz bekliyor" gri |
| `ornek-veriler/` | 45 satır soru-cevap CSV, 60 kayıtlık duygu JSON, 12 fıkralık TXT, bilerek bozuk JSON |

`CrudView<T>`'e `YeniKayitEngeli` kancası eklendi: proje yokken "Yeni"ye basılınca form açılmaz, "önce proje oluşturun" uyarısı çıkar.

**Kurallar**
- Biçim dosya uzantısından otomatik belirlenir (.csv, .json, .jsonl, .txt); desteklenmeyen uzantı reddedilir (domain doğrulaması).
- Dosya var olmalı, boş olmamalı, en fazla 50 MB olmalı ve okunabilmeli. **Dosya işlemleri try/catch** içinde:
  `UnauthorizedAccessException`, `IOException`, geçersiz yol → Türkçe `DogrulamaException` (hata "Dosya yolu" kutusunda işaretlenir).
- Aynı dosya aynı projeye iki kez eklenemez (Windows yolları büyük/küçük harf duyarsız karşılaştırılır).
- Normal kullanıcı yalnızca kendi projelerine ekler, kendi veri setlerini düzenler/siler, başkasının projesine taşıyamaz.
- Dosya değiştirilirse eski analiz sonucu silinir (domain `Guncelle` içinde).
- Silmede diskteki dosya silinmez; bağlı öneri varsa onay sorusu bunu söyler (öneriler 6. adımda).

**OOP kavramları**
- **Kalıtım / Template Method / polimorfizm:** `YeniKayitEngeli`, `SilmeSorusu`, `VeriGetirAsync`, `SilmeEngeliniBulAsync` override'ları.
- **Kapsülleme:** biçim tespiti ve analizin sıfırlanması `VeriSeti` içinde; dışarıdan `Format` atanamaz.
- **Katmanlı mimari:** ekran → `VeriSetiServisi` → repository. Dosya kontrolü serviste (ekran yalnızca seçtirir).
- **İstisna dönüştürme:** düşük seviyeli `IOException` vb. kullanıcıya anlamlı `DogrulamaException`'a çevrilir.

**Doğrulananlar:** 14 servis senaryosu (3 biçim ekleme, tekrar dosya, desteklenmeyen uzantı, olmayan/boş dosya, proje seçilmemiş,
başkasının projesine ekleme/düzenleme/taşıma/silme, yönetici yetkisi, liste filtreleme); %125'te liste, boş form, olmayan dosya hatası, projesiz kullanıcı.

**Zorluklar:** Sabit genişlikli sütunlar "Dosya" sütununu daraltıyordu → genişlikler küçültüldü. Test sırasında `ToUpper()`'ın Türkçe kültürde `i`→`İ`
yapması yolu bozdu (uygulama kodu değil, test kodu); yol karşılaştırmasında kültürden bağımsız `OrdinalIgnoreCase` kullanılmasının nedeni budur.

### 5a düzeltmesi: liste sütunları pencereye sığdırıldı
- **Sorun:** Veri Setleri (ve Model Kataloğu) listesinde sütunlar sabit genişlikte olduğu için toplamları pencereden geniş kalıyor, altta yatay kaydırma çubuğu çıkıyordu (%125 ölçekte genişlikler 1,25 kat büyüdüğünden sorun daha erken görülüyordu).
- **Çözüm (tek yerde, tüm listeler için):** `ListeKontrolu.KolonEkle` artık `FixedWidth` kullanmıyor; verilen genişlik sütunun **payı** oluyor ve DevExpress `ColumnAutoWidth` ile sütunlar pencere genişliğine orantılı sığdırılıyor. Sığmayan metin "…" ile kısalıyor, üzerine gelince tamamı ipucu olarak görünüyor. Her sütunun en dar hali payının yarısı; rozet sütunu (`RozetKolonuYap`) hiç daralmıyor ki "Analiz bekliyor" gibi etiketler kesilmesin.
- Model Kataloğu başlıkları kısaltıldı, birimler hücre biçimine taşındı (`"0.0 'GB'"`, `"0.0## 'B'"`).
- **OOP notu:** Düzeltme ortak bileşende (composition ile kullanılan `ListeKontrolu`) yapıldığı için tüm CRUD ekranları tek değişiklikle düzeldi; ekranlara tek tek dokunmak gerekmedi.

## Adım 5b: Veri seti analizcileri (DatasetAnalyzer hiyerarşisi + AnalyzerFactory)

### Eklenen sınıflar (`Analiz/` klasörü)
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `DatasetAnalyzer` (abstract) | Analiz akışı: dosyayı oku → örneklere ayır → token/dil → görev tahmini → sonuç | Soyut sınıf, **Template Method** |
| `CsvAnalyzer` | CSV ayrıştırma (tırnak, `""`, hücre içi satır sonu, ayırıcı tespiti) | **Kalıtım**, `override` |
| `JsonAnalyzer` | JSON dizi, `{"data": [...]}`, JSONL; iç içe "messages" yapısı | Kalıtım, `override` |
| `TextAnalyzer` | Paragraf = örnek; görev tahminini kendi kuralıyla **ezer** | Kalıtım, **polimorfizm** (`override` edilen sanal metot) |
| `AnalyzerFactory` | Uzantıya göre analizci üretir | **Factory** deseni |
| `AnalizSonucu`, `VeriOrnegi`, `OkumaSonucu` | Değiştirilemez sonuç / ara veri nesneleri | `record` (değer nesnesi) |
| `MetinIstatistigi` | Dil tahmini, yaklaşık token, alan adı sadeleştirme | `static` yardımcı sınıf |
| `AnalizException` | Biçim/dosya hatası (Türkçe mesaj) | Özel istisna (kalıtım) |
| `AnalizSonucuFormu` | Dört özet kartı + görev tahmini + ayrıntılar | XtraForm, LayoutControl |

### Akış
`VeriSetleriView` ("Analiz Et") → `VeriSetiServisi.AnalizEtAsync` (yetki kontrolü) → `AnalyzerFactory.Olustur(yol)` →
`DatasetAnalyzer.Analiz(yol)` (`Task.Run` ile, arayüz donmaz) → `VeriSeti.AnalizSonucunuKaydet(...)` → liste yenilenir, sonuç penceresi açılır.

### Polimorfizm nerede?
Serviste değişkenin türü soyut `DatasetAnalyzer`'dır; `analizci.Analiz(...)` çağrısı çalışma zamanında hangi nesne
geldiyse onun `OrnekleriOku` metodunu çalıştırır. Servis "CSV mi JSON mu?" diye `if` yazmaz. Yeni bir biçim (ör. Parquet)
eklemek = yeni alt sınıf + fabrikaya bir satır; servis ve ekran değişmez (açık/kapalı ilkesi).

### Görev türü tahmini (kural tabanlı)
- Alan adlarına bakılır (Türkçe harfler sadeleştirilir): `messages` → Sohbet; `instruction` + `output` → Sohbet/Talimat;
  `kod/code` → Kod Üretimi; `ozet/summary` → Özetleme; `soru` + `cevap` (veya question/answer, prompt/completion) → Soru-Cevap;
  `etiket/label` alanında az sayıda tekrar eden değer → Sınıflandırma.
- Alan adı tanınmazsa: iki alanlı veride ilk alanın çoğu "?" ile bitiyorsa Soru-Cevap; tek alan → Metin Üretimi.
- `TextAnalyzer` bunu ezer: "Soru: ... Cevap: ..." kalıbı varsa Soru-Cevap, yoksa Metin Üretimi.
- Her tahmin bir **gerekçe** cümlesiyle döner (öneri adımında kullanıcıya gösterilecek).

### Token ve dil
Gerçek tokenizer yok (Python/GPU gerekmez); Qwen tokenizer'ının ortalamasına göre Türkçe ~3, İngilizce ~4 karakter = 1 token
tahmini yapılır ve bu, arayüzde açıkça "tahminidir" diye yazılır. Dil, sık bağlaç/zamirler ve ç, ğ, ı, ö, ş, ü harflerinin sayılmasıyla bulunur.

### Hata yönetimi
- Dosya okuma: `FileNotFound`, `DirectoryNotFound`, `UnauthorizedAccess`, `IOException` → Türkçe `AnalizException`.
- UTF-8 değilse Windows-1254 (Türkçe) ile okunur ve uyarı eklenir.
- JSON hatası: `JsonException.LineNumber/BytePositionInLine` ile "4. satır, 3. karakter civarında..." mesajı.
- CSV: kapanmamış tırnağın açıldığı satır söylenir; sütun sayısı farklı satırlar sayılıp uyarılır.
- Başkasının veri setini analiz etmek `IsKuraliException` (yetki).

### Karşılaşılan zorluklar
- **Türkçe "I" sorunu:** Türkçe kültürde `"It".ToLower()` → "ıt" olduğu için İngilizce metin "Karışık" görünüyordu.
  Türkçe sözcük kontrolü Türkçe kültürle, İngilizce ve harf kontrolü `ToLowerInvariant` ile yapıldı.
- **Vurgu rengi siyah çıkıyordu:** `DXSkinColors.FillColors.Primary` sembolik bir renktir (RGB 0,0,0); yalnızca DevExpress
  kontrolleri çözer. HTML metninde ve GDI çiziminde kullanılabilmesi için `TemaRenkleri.Vurgu` temanın renk tablosundan
  gerçek değeri ("Primary" = 0,103,192) okuyacak şekilde değiştirildi.
- **Eşit genişlikte kartlar:** kartlar arası boşluk yüzünden son kart geniş kalıyordu; sütun genişlikleri pencere boyutuna göre hesaplandı.
- **Test düzeneğinde "OK" düğmesi:** `await` sonrası açılan mesaj kutusu İngilizce görünüyordu. Neden: düzenekte WinForms senkronizasyon
  bağlamı yoktu, devam başka iş parçacığında çalıştı (DevExpress yerelleştirmesi iş parçacığına bağlıdır). Gerçek uygulamada
  `Application.Run` bağlamı kurduğu için sorun yok; düzenek de `Application.Run` ile çalışacak şekilde düzeltildi.

---

## Adım 6a: Öneri motoru (Strategy) ve Öneriler ekranı (kural tabanlı)

### Eklenen / değişen sınıflar
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `IModelRecommender` (`OneriMotoru/`) | "Bu veri seti için hangi model ve LoRA ayarları?" sorusunun ortak sözleşmesi | **Arayüz**, **Strategy** deseni |
| `RuleBasedRecommender` | Açık kurallarla öneri; her kural gerekçeye bir madde ekler; deterministik | Arayüz uygulaması (**polimorfizm**) |
| `OneriGirdisi`, `OneriTaslagi`, `GpuProfili` | Stratejiye giden girdi, stratejiden dönen taslak, hedef GPU | `record` (değiştirilemez değer nesnesi) |
| `OneriServisi` | Yetki, "analiz edilmiş olmalı" kuralı, taslağı `Oneri` varlığına çevirip kaydetme, ayar düzenleme, silme | Katmanlı mimari, **bağımlılık enjeksiyonu** |
| `Oneri` (değişti) | `HedefVramGb`, `AyarlarDuzenlenmeTarihi`, `AyarlariGuncelle(...)`, hesaplanan `Yontem` | **Kapsülleme** (private set + doğrulayan metot) |
| `OnerilerView : CrudView<Oneri>` | Liste (strateji rozeti), Yeni / Düzenle / Sil / Öneri Kartı | Kalıtım, **Template Method** kancaları |
| `OneriOlusturFormu`, `OneriDuzenleFormu : KayitDialogu` | Yeni öneri (veri seti + GPU), LoRA ayarlarını elle değiştirme | Kalıtım |
| `OneriKartiFormu` | Büyük öneri kartı + strateji etiketi + LoRA kartları + gerekçe | XtraForm, LayoutControl |
| `KartYardimcisi` (`Views/Ortak/`) | Analiz ve öneri pencerelerinin ortak kart/HTML yardımcıları | `static` yardımcı sınıf (kod tekrarını kaldırma) |
| `CrudView.YeniKayitEklendiAsync`, `KayitDialogu.KaydedilenId` | Yeni kayıt listede seçili gelir, Öneriler ekranı ardından kartı açar | Template Method'a yeni **kanca** (sanal metot) |
| `VeritabaniBaslatici.SemayiGuncelle` | Var olan .db dosyasına eksik sütunları ekler (`pragma_table_info` + `ALTER TABLE`) | Küçük elle "göç" |

### Strategy deseni nerede?
`OneriServisi.OlusturAsync` içinde değişkenin türü arayüzdür: `IModelRecommender strateji = kuralTabanli; strateji.OnerAsync(girdi)`.
Servis ve ekran hangi stratejinin çalıştığını bilmez; 6b'de `LlmRecommender` eklendiğinde yalnızca bu satırdaki seçim değişecek.
Stratejiler veritabanını da bilmez: ihtiyaç duydukları her şey (`VeriSeti`, aktif modeller, GPU) `OneriGirdisi` ile gelir.

### Kural tabanlı öneri adımları
1. **Dizi uzunluğu:** en uzun örnek + 64 token şablon payı → 2'nin kuvvetine yuvarlanır (256–4096); daha uzun örnekler için "kesilecek" uyarısı.
2. **Hedef boyut:** örnek sayısı basamağı (0,5 / 1,5 / 3 / 7 / 14B); üretken görev +1, sınıflandırma −1; Türkçe üretimde en az 1,5B.
3. **Model:** aktif + bağlamı yeten + QLoRA ile GPU'ya sığan modeller arasından en küçük skor
   (|log₂(parametre / hedef)|, uzmanlık uyuşmazlığı +3, QLoRA zorunluluğu +0,25). Lisansı Apache olmayan modele not düşülür.
4. **LoRA:** 16-bit bellek GPU'yu aşıyorsa QLoRA; rank 8/16/32 (örnek sayısı), alpha = 2×rank, dropout 0,1/0,05,
   öğrenme oranı 2e-4 (≥7B'de 1e-4), epoch 5/3/2/1, batch dizi uzunluğuna ve belleğe göre, etkin batch ≤ 16 ve ≤ örnek/4.

| Veri seti (T4, 15 GB) | Öneri |
|---|---|
| Destek SSS (45, Soru-Cevap, TR) | Qwen2.5-1.5B, LoRA, r=8, 5 epoch, 8×1, dizi 256 |
| Ürün Yorumları (60, Sınıflandırma, TR) | Qwen2.5-0.5B, LoRA, r=8, 5 epoch, 8×1, dizi 256 |
| Nasreddin Hoca (12, Metin Üretimi, TR) | Qwen2.5-1.5B, LoRA, r=8, 5 epoch, 3×1, tüm doğrusal katmanlar |

### İş kuralları ve hata yönetimi
- Öneri yalnızca **analiz edilmiş** veri seti için; liste boşsa ve "Yeni"de yönlendirici mesaj.
- Kullanıcı yalnızca kendi projelerindeki veri setleri için öneri alır / düzenler / siler (`IsKuraliException`).
- Düzenlemede LoRA değerleri `LoraAyarlari` yapıcısında aralık denetiminden geçer; 16-bit LoRA GPU'ya sığmayan modelde
  QLoRA kapatılamaz (`DogrulamaException`, alan "QLoRA" → kutu işaretlenir).
- Uygun model yoksa nedeni söylenir (aktif model yok / bağlam yetmiyor / GPU küçük).
- Öneri silinince bağlı eğitim işleri CASCADE ile silinir (onay sorusu sayıyı söyler); önerisi olan model katalogdan silinemez.

### Karşılaşılan zorluklar
- **Şema değişikliği ve mevcut veriler:** `EnsureCreated` var olan veritabanına yeni sütun eklemez. Geliştirme veritabanını silmek
  yerine `SemayiGuncelle` eksik sütunları `ALTER TABLE ... ADD COLUMN` ile ekler; gerçek geliştirme DB'sinin kopyasıyla denendi.
- **WFO1000 derleme hatası:** formdaki herkese açık özellik (`KaydedilenId`) için WinForms çözümleyicisi tasarımcı ayarı istiyor;
  `[DesignerSerializationVisibility(Hidden)]` eklendi.
- **Ollama hızı (6b için):** `qwen2.5:3b` bu bilgisayarda CPU'da çalışıyor; ilk yükleme ~37 sn, yanıt ~8 token/sn. Bu yüzden 6b'de
  ilerleme göstergesi, İptal ve zaman aşımı gerekecek.

## Adım 6b: Yapay zekâ önerisi (LlmRecommender + Ollama)

### Eklenen / değişen sınıflar
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `LlmRecommender` (`OneriMotoru/`) | Ollama'daki `qwen2.5:3b`'ye veri setini anlatır; model, rank, öğrenme oranı, epoch ve QLoRA'yı seçtirir; yanıtı denetler | `IModelRecommender`'ın **ikinci uygulaması** (Strategy), içinde `RuleBasedRecommender` (**kompozisyon**) |
| `OllamaIstemcisi` (`OneriMotoru/Ollama/`) | HTTP: durum (`/api/tags`, `/api/ps`), ısıtma, akışlı sohbet (`/api/chat`, JSON şeması) | **Kapsülleme** (HttpClient dışarı açılmaz), tek sorumluluk |
| `OllamaIsitici` | Açılışta modeli arka planda yükler; durumu (`Hazir`, `Yukleniyor`, `Erisilemedi`...) **olay** ile bildirir | `event`, `enum`, iş parçacığı güvenliği (`lock`) |
| `OllamaAyarlari` | `appsettings.json` → "Ollama" bölümü (adres, model, zaman aşımı, keep_alive) | **Options deseni** (`IOptions<T>`, DI) |
| `OllamaException` + `OllamaHataTuru` | Erişilemedi / ModelYok / ZamanAsimi / GecersizYanit | Özel **istisna sınıfı** |
| `OneriServisi` (değişti) | Kullanıcının tercihine göre strateji seçer; `OllamaException` yakalanırsa kural tabanlıya düşer ve nedeni nota yazar | Strategy seçimi çalışma anında, **hata yönetimi** |
| `IModelRecommender.OnerAsync` (değişti) | `IProgress<OneriIlerlemesi>` ve `CancellationToken` aldı | Arayüz evrimi; iki uygulama da uyarlandı |
| `Oneri` (değişti) | `YapayZekaModeli`, `YanitSuresiMs`, hesaplanan `StratejiEtiketi` | Kapsülleme |
| `OneriOlusturFormu` (yeniden yazıldı) | Yöntem seçimi, ısıtma durumu, "Yapay zekâ düşünüyor…" + süre + token, ilerleme çubuğu, İptal | Asenkron arayüz, `IProgress`, `CancellationTokenSource` |
| `AccordionShellForm` (değişti) | Şeritte "Yapay Zekâ" grubu: canlı durum + Yeniden Dene | Olaya abone olma / abonelikten çıkma |
| `RozetCizici.RozetKolonuYap<T>` | Satır nesnesinden rozet (strateji etiketi) | **Generic metot**, aşırı yükleme (overload) |

### Strategy deseni artık iki uygulamalı
`IModelRecommender strateji = tercih == YapayZeka ? yapayZeka : kuralTabanli;` — servis ve ekran aynı arayüzü çağırır.
`LlmRecommender` kural tabanlı stratejiyi **içinde kullanır**: aday listesi, dizi uzunluğu, batch ve yedek değerler oradan gelir.
Yani yapay zekâ "boş kâğıda" değil, uygulamanın güvenli sınırları içinde karar verir.

### Yapay zekâya güvenmeden kullanmak
- JSON şemasında `model` alanı yalnızca aday adlarını kabul eder (`enum`) → model uyduramaz.
- Sayılar aralık denetiminden geçer (rank 2–128, lr 1e-5–1e-3, epoch 1–10); dışındaysa kural tabanlı değer + "Düzeltme" maddesi.
- Model 16-bit LoRA ile GPU'ya sığmıyorsa QLoRA zorla açılır.
- Gerekçe iki bölümlüdür: "Yapay zekânın değerlendirmesi" (YZ metni) ve "Uygulamanın denetimi" (kontroller).

### Geri dönüş (fallback) yolları — hepsi denendi
| Durum | Ne olur? | Süre |
|---|---|---|
| Ollama kapalı (yanlış port) | "Ollama'ya ulaşılamadı (...). WSL'de "ollama serve" çalışıyor mu?" + kural tabanlı | ~3 sn |
| Model indirilmemiş | "Ollama çalışıyor ama "..." modeli indirilmemiş" + kural tabanlı | ~2 sn |
| Zaman aşımı (denemede 3 sn) | "Yapay zekâ N sn içinde yanıt vermedi (zaman aşımı)" + kural tabanlı | N sn |
| Kullanıcı İptal'e bastı | Kayıt yapılmaz, pencere açık kalır, "Öneri iptal edildi" mesajı | anında |
| Çalışırken pencere kapatılmak istendi | Önce işlem iptal edilir; pencere açık kalır | anında |

### Karşılaşılan zorluklar
- **Yavaşlık:** model bu bilgisayarda CPU'da ve RAM dolu (boş ~0,5 GB) çalışıyor: ~2–3 token/sn. İlk sürümde uzun istemin
  işlenmesi tek başına ~37 sn sürdü, üç öneri de 120 sn'yi aşıp kural tabanlıya düştü. Çözümler:
  1. İstem kısaltıldı (en fazla 5 aday, kısa satırlar); yapay zekâya yalnızca 5 karar + 3 cümlelik gerekçe soruldu (alpha = 2×rank,
     dropout ve batch hesaplanır). Yanıt ~250 → ~120 token.
  2. **Önek önbelleği:** sistem mesajı sabit tutuldu ve ısıtmada bir kez işletildi; Ollama ortak başlangıcı önbellekte tuttuğu için
     gerçek istekte yeniden işlenmez.
  3. Açılışta arka planda ısıtma + `keep_alive=60m`.
  Sonuç: üç örnek veri seti için yapay zekâ önerisi 35–70 sn'de geldi (önce >120 sn).
- **Arka plan iş parçacığından arayüz güncelleme:** `OllamaIsitici.DurumDegisti` arka planda tetiklenir; formlar `BeginInvoke` ile
  arayüz iş parçacığına aktarır ve kapanırken abonelikten çıkar (yoksa kapanmış forma çağrı gider).
- **Akışlı yanıt:** `stream=true` ile satır satır gelen JSON (NDJSON) okunarak üretilen token sayısı canlı gösterildi.
- **appsettings.json:** Visual Studio'dan başlatınca çalışma klasörü farklı olabildiği için `UseContentRoot(AppContext.BaseDirectory)`.

### 6b iyileştirmesi: somut yapay zekâ gerekçesi
Kontrolde yapay zekânın gerekçesi çok genel bulundu ("veri seti boyutu ve GPU bellek sınırları göz önünde bulundurularak...").
Denenenler (her biri gerçek Ollama ile 3 örnek veri setinde ölçüldü):

| Deneme | Sonuç |
|---|---|
| Sistem mesajına kural + örnek gerekçe | Sayılar geldi ama örnekteki "veri az olmadığı için" kopyalandı; bellek "%100" diye yanlış hesaplandı |
| Veri miktarı ("az/orta/büyük") ve bellek yüzdesi uygulamada hesaplanıp hazır verildi | Sayılar doğru; ama görev türü / dil bazen atlandı |
| Cümle cümle kural + yasak ifadeyi alıntılama | Daha kötü: model alıntılanan genel ifadeyi tam olarak kullandı |
| **Örnek sohbet turu (few-shot):** sabit bir örnek soru ve JSON yanıtı | **3/3 doğru ve somut**, 32–41 sn (önceki 35–70 sn) |

Kalıcı çözüm:
- `LlmRecommender.SabitBaslangic`: sistem mesajı + başka bir veri seti için örnek soru + örnek yanıt (`OllamaMesaji` kaydı).
  Sabit olduğu için ısıtmada önbelleğe alınır; yanıt süresini uzatmaz.
- Sıcaklık 0: aynı veri seti için aynı yanıt (demo tekrarlanabilir).
- Şemada `gerekce` için `maxLength`; sınırda yarım kalan cümle kırpılır.
- Güvenlik ağı: "Uygulamanın denetimi" bölümünün ilk maddesi her zaman veri setinin somut bilgileri.

Örnek çıktı (Destek SSS): "45 örnekli, az miktarda Türkçe Soru-Cevap verisi için Qwen2.5-1.5B-Instruct seçildi. En uzun örnek
75 token; model LoRA ile 4,6 GB (%31) kullanır. Veri miktarı az olduğundan r=8 ve 5 epoch yeterli."

**Ders:** küçük dil modelinde kuraldan çok örnek işe yarar; hesap gerektiren değerler (yüzde, sınıf) uygulamada hesaplanıp verilmeli.

## Adım 7a: Eğitim İşleri ekranı ve durum makinesi

### Eklenen / değişen sınıflar
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `TrainingJob` (değişti) | Durum makinesi: `Baslat`, `IlerlemeKaydet`, `Durdur` (yeni), `Tamamla`; `ModDegistir` yalnızca Bekliyor'da | **Kapsülleme** (private set + kontrollü metotlar), değişmez kurallar tek yerde |
| `EgitimServisi` | Yetki (kendi projelerindeki öneriler), iş ekleme/güncelleme, durum geçişlerini çağırma, silme kuralları | Katmanlı mimari, **bağımlılık enjeksiyonu** |
| `EgitimIsiRepository` (değişti) | `VeriSeti.Proje` dahil edildi (yetki ve proje adı), en yeni iş üstte | `Repository<T>` kancalarını ezme (**override**) |
| `EgitimIsleriView : CrudView<TrainingJob>` | Liste: durum rozeti, ilerleme çubuğu (hücre içi), loss; Yeni/Düzenle/Sil | **Kalıtım**, Template Method kancaları |
| `EgitimIsiFormu : KayitDialogu` | Öneri seçimi + ayar özeti, otomatik iş adı, yöntem (Simülasyon / Colab) | Kalıtım |

### Durum makinesi
```
Bekliyor ──Baslat()──▶ Çalışıyor ──Tamamla()──▶ Bitti
    ▲                      │
    └──────Durdur()────────┘
```
- Her metot önce `DurumOlmali(...)` ile durumu denetler; yanlışsa `DurumGecisiException` ("Yalnızca "Çalışıyor" durumundaki bir iş
  tamamlanabilir. Bu işin durumu: "Bekliyor"."). Ekran bu mesajı olduğu gibi gösterir.
- `Durum`, `IlerlemeYuzdesi`, tarihler `private set`: dışarıdan atanamaz, yalnızca metotlarla değişir.
- İlerleme geri gidemez; `Durdur` ilerlemeyi sıfırlar (LoRA eğitimi kaldığı yerden sürmez).
- `Bitti` son durumdur; yalnızca ad değişebilir.

### İş kuralları
- İş bir öneriye dayanır; öneri yoksa "Yeni" yönlendirici uyarı verir, boş listede de aynı yönlendirme var.
- Kullanıcı yalnızca kendi projelerindeki önerilere iş açar / düzenler / siler.
- Çalışan iş silinemez (onay sorulmadan önce engel gösterilir). Öneri silinince bağlı işler CASCADE ile silinir.
- Listede "Durum" ve "Yöntem" sütunları Türkçe ad (`DurumAdi`, `ModAdi`) gösterir; arama kutusu "Çalışıyor" yazınca bulur.

### Denenenler
Durum makinesinin 16 geçişi (geçerli/geçersiz), servis yetkileri (başka kullanıcının işini ekleme/düzenleme/başlatma/silme),
çalışan işi silme ve mod değiştirme engeli, CASCADE; %125 ölçekte liste, yeni/düzenle formu, zorunlu alan uyarısı, boş liste.

## Adım 7b: Eğitim simülatörü ve canlı eğitim ekranı

### Eklenen / değişen sınıflar
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `KayipNoktasi` (yeni, `Domain/`) | Grafikteki bir nokta (epoch, loss); geçmişi metne yazma / metinden okuma | **Değer nesnesi** (`readonly record struct`): değiştirilemez, eşitlik değerle |
| `TrainingJob` (değişti) | `KayipGecmisi` (loss geçmişi, `private set`), kesirli epoch'lu `IlerlemeKaydet`; `Baslat`/`Durdur` geçmişi sıfırlar | **Kapsülleme**: geçmiş yalnızca `IlerlemeKaydet` ile büyür, dışarıya salt okunur liste verilir |
| `EgitimPlani` (yeni, `Egitim/`) | İş + öneri + veri seti + modelden simülasyon girdisi; epoch başına adım hesabı | `record` (değiştirilemez veri), **fabrika metodu** `Olustur` |
| `EgitimSimulatoru` (yeni) | Loss eğrisini üretir: `taban + (başlangıç − taban)·e^(−k·epoch)` + azalan gürültü | **Saf (pure) statik sınıf**: veritabanı/zaman/arayüz bilmez, aynı girdi → aynı çıktı (birim testine uygun) |
| `EgitimYoneticisi` (yeni, singleton) | Eğitimleri arka planda (`Task.Run`) çalıştırır, `CancellationToken` ile durdurur; `Ilerledi` ve `DurumDegisti` olayları | **Observer (gözlemci) deseni** (C# `event`), **tek sorumluluk**: zamanlama/iptal burada, kurallar serviste |
| `EgitimServisi` (değişti) | `IlerlemeKaydetAsync(double epoch…)`, `YarimKalanlariSifirlaAsync` (açılışta) | Katmanlı mimari |
| `OneriServisi` (değişti) | Çalışan eğitimi olan öneri silinemez | İş kuralı katmanda |
| `EgitimEkraniFormu` (yeni) | Kartlar, ilerleme çubuğu, `ChartControl` loss grafiği, Başlat/Durdur; iş başına tek pencere | Observer'ın **abonesi**; `BeginInvoke` ile iş parçacığı geçişi |
| `EgitimIsleriView` (değişti) | "Eğitim Ekranı" düğmesi, canlı liste (olay → bayrak → saniyede bir sessiz yenileme) | Kalıtım (Template Method kancası `YeniKayitEklendiAsync`) |
| `AccordionShellForm` (değişti) | Kapanırken / çıkışta çalışan eğitim varsa onay, sonra hepsini durdurma | — |

### Simülasyon modeli (neden böyle?)
- **Başlangıç loss'u** ~2,3–2,5 (Türkçe metinde +0,5: Qwen'in eğitim verisinde Türkçe az).
- **Taban (ulaşılan en düşük) loss:** `0,45 + 0,4/√(parametre milyar)` → büyük model daha düşüğe iner. 200'den az örnekte ×0,85
  (az veride model ezberler; ekranda overfitting uyarısı çıkar), QLoRA'da ×1,03 (4-bit hafif kalite kaybı).
- **Düşüş hızı:** öğrenme oranıyla artar (`k = 1,3·√(lr / 2e-4)`).
- **Gürültü:** Box–Muller ile normal dağılım, başta büyük sonra küçük. Rastgele üreteç **iş Id'siyle** başlatılır →
  aynı iş her zaman aynı eğriyi verir (tekrarlanabilir demo ve test).
- Adım sayısı gerçek hesapla: `epoch × ⌈örnek / (batch × gradyan birikimi)⌉`. Süre demo için 15–40 sn'ye sıkıştırılır;
  ekranda "simülasyon" olduğu açıkça yazar.

### İş parçacıkları (thread) ve olaylar
```
[Başlat] → EgitimYoneticisi.BaslatAsync → servis.BaslatAsync (Bekliyor→Çalışıyor) → Task.Run(döngü)
döngü: her nokta: Task.Delay(iptal) → servis.IlerlemeKaydetAsync → Ilerledi olayı
son:   servis.TamamlaAsync (→Bitti) → DurumDegisti(Bitti)
iptal: OperationCanceledException → servis.DurdurAsync (→Bekliyor) → DurumDegisti(Durduruldu)
hata:  durdurmayı dene → DurumDegisti(Hata, Türkçe mesaj)
```
- Olaylar **arka plan** iş parçacığından gelir; WinForms kontrolüne yalnızca kendi iş parçacığından dokunulabilir. Ekran
  `BeginInvoke` ile arayüz iş parçacığına geçer. Liste ise olayda yalnızca bir bayrak (`volatile bool`) kaldırır; bir
  `Timer` saniyede bir listeyi sessizce yeniler (her noktada veritabanına gitmemek, titremeyi önlemek için).
- Formlar kapanırken olay aboneliğinden çıkar; yoksa singleton yönetici kapanmış formu bellekte tutar ve ona olay gönderir.

### Karşılaşılan zorluklar
- Uygulama eğitim sürerken kapanırsa iş veritabanında "Çalışıyor" kalır ama onu çalıştıran yoktur → açılışta
  `YarimKalanlariSifirlaAsync` bu işleri "Bekliyor"a döndürür; kapatırken de kullanıcıya sorulur.
- "Çıkış Yap" önce oturumu kapatıyordu; durdurma yetki denetiminden geçtiği için eğitimler **oturum kapanmadan önce** durdurulur.
- DevExpress, ilerleme çubuğu ve grafik öğelerinin başlığını kendiliğinden gizliyor, boş başlıkta "Item" yazıyordu →
  `TextVisible` açıkça verildi (`Basliksiz()` yardımcısı).
- İlk gürültü ayarında eğri ikinci noktada yukarı sıçrıyordu → gürültü %1–2'ye indirildi.

### Denenenler
Simülatör: 4 farklı plan (0,5B–14B, QLoRA, 1–5 epoch), aynı tohum → aynı eğri, loss başlangıçtan sona düşüyor, son nokta %100.
Yönetici: Colab işi / başka kullanıcının işi / ikinci kez başlatma engelleri; durdurma (ilerleme ve geçmiş sıfırlanıyor);
tam koşu 30,9 sn → Bitti, 60 nokta; bitmiş işi başlatma engeli; çalışırken iş silinirse Hata olayı ve Türkçe mesaj;
yarım kalan işi sıfırlama; çalışan eğitimi olan öneriyi/işi silme engeli. Gerçek geliştirme veritabanının kopyasında yeni
sütun sorunsuz eklendi (veri korundu). %125 ölçekte eğitim ekranı (bekliyor / çalışıyor / pencere kapatılıp açılınca
geçmişten çizim / bitti + overfitting notu / Colab / durduruldu), canlı liste (turuncu → yeşil), durdurma onayı.

### 7b kontrol düzeltmeleri
- **Durdur açıklaması:** onayda "İlerleme sıfırlanacak, yeniden başlatınca eğitim baştan başlar" yazıyor. `EgitimYoneticisi`
  bu oturumda durdurulan işleri hatırlar (`DurdurulduMu`); eğitim ekranı, kapatılıp yeniden açılsa da turuncu açıklama gösterir.
- **Grafikteki etiketsiz dikey çizgi:** DevExpress grafiğinin fare imleci (crosshair) idi. Kapatıldı; yerine noktanın üzerine
  gelince açıklamalı ipucu ("Epoch 1,25 · loss 1,234") gösterilir.
- **Liste ile ekranın farklı yüzde göstermesi:** iki neden vardı: (1) liste saniyede bir yenileniyordu, (2) iki ilerleme çubuğu
  yüzdeyi farklı yuvarlıyordu. Liste artık her ilerleme olayında (kayıttan SONRA yayınlanır) hemen yenilenir; aynı anda gelen
  olaylar birleştirilir. Yuvarlama tek yerde: `TrainingJob.IlerlemeYuzdesiTam` / `YuzdeYuvarla`. Test: 40 ölçümde 40'ı aynı.

## Adım 7c: Google Colab'a dışa aktarma (JSON / YAML / notebook)

### Eklenen / değişen sınıflar
| Sınıf | Görevi | OOP kavramı |
|---|---|---|
| `EgitimYapilandirmasi` (yeni, `DisaAktarim/`) | Tüm dışa aktarım bilgisi (model, LoRA, eğitim, verinin nasıl okunacağı); `Olustur` fabrika metodu; `Agac()` sıralı ağaç | `record` (değiştirilemez), **fabrika metodu**, tek kaynak (dosyalar çelişmez) |
| `DisaAktarici` (yeni, **soyut**) | `DosyaAdi`, `Aciklama`, `Olustur(yapilandirma)` | **Soyutlama**, **polimorfizm** |
| `JsonDisaAktarici`, `YamlDisaAktarici`, `NotebookDisaAktarici`, `BeniokuDisaAktarici` | Aynı yapılandırmadan dört farklı dosya | **Kalıtım** + **override**; JSON ve YAML aynı ağacı özyinelemeli (recursive) yazar |
| `ColabDisaAktarmaServisi` (yeni) | Yetki, veri dosyası kontrolü, yeniden analiz (alan adları için), klasör açma, dosyaları yazma, veriyi kopyalama | DI'dan `IEnumerable<DisaAktarici>` alır: somut biçimleri bilmez (**Açık/Kapalı ilkesi**) |
| `DisaAktarimException` (yeni) | Dosya bulunamadı / yazılamadı gibi Türkçe hatalar | Özel istisna sınıfı |
| `TrainingJob` (değişti) | `DisaAktarmaTarihi` + `DisaAktarildi()`; dışa aktarım durumu DEĞİŞTİRMEZ (eğitim uygulama dışında yapılır) | Kapsülleme |
| `DatasetAnalyzer` (değişti) | Alan adı sözlükleri `internal`: dışa aktarım girdi/çıktı alanını aynı kurallarla bulur | Kodun yeniden kullanımı |
| `TurkceYerellestirme` (değişti) | Klasör seçme penceresi (`DialogsLocalizer`) Türkçe | Kalıtım (DevExpress yerelleştiricisinden) |

### Polimorfizm örneği (savunma için)
```csharp
foreach (var aktarici in aktaricilar)   // JSON, YAML, notebook, BENIOKU — servis hangisi olduğunu bilmez
    File.WriteAllText(Path.Combine(klasor, aktarici.DosyaAdi), aktarici.Olustur(yapilandirma));
```
Yeni bir biçim (ör. TOML) = yeni bir alt sınıf + `ServisKayitlari`'nda bir satır; servis değişmez.

### Veri nasıl eşlenir?
- CSV/JSON: analizcinin alan sözlükleriyle çıktı alanı bulunur (Soru-Cevap → `cevap`, Sınıflandırma → `etiket`, Özetleme → `ozet`);
  kalan alanlar girdi olur. Örnek: `{"role":"user","content":soru}`, `{"role":"assistant","content":cevap}`.
- `messages`/`conversations` alanı varsa hazır mesaj listesi kullanılır (role/content veya from/value).
- Düz metin: her paragraf bir örnek; model metni sürdürmeyi öğrenir.
- Göreve ve dile göre kısa sistem talimatı (sınıflandırmada etiket listesiyle).

### Notebook tasarımı
- Ayarlar notebook'a gömülü; klasördeki JSON yüklenirse onun (düzenlenmiş) değerleri kullanılır.
- Sürümden sürüme değişen TRL `SFTTrainer` parametreleri yerine kararlı `transformers.Trainer` + `peft`.
- T4'te fp16, L4/A100'de bf16; QLoRA'da 4-bit NF4 + `paged_adamw_8bit`. LoRA ağırlıkları karışık duyarlıkta fp32 tutulur.
- Loss grafiği uygulamadaki eğitim ekranıyla aynı eksenlerde (Epoch / Loss).

### Karşılaşılan zorluklar
- Metot adı record özelliğiyle çakıştı (`SistemTalimati`) → `TalimatOlustur`.
- Gerekçe veritabanında CRLF; YAML `\r` taşımadığından JSON ile farklı çıkıyordu → yapılandırmaya girerken `\n`'e normalleştirildi.
- `2e-5` "R" biçiminde `2E-05` yazılıyor, bazı YAML okuyucuları bunu metin sanıyor → `0.0###…` biçimi.
- DevExpress klasör penceresi İngilizceydi ("Make New Folder", "Cancel") → `DialogsLocalizer` alt sınıfı.
- C# ham metin (raw string) bu dosyada CRLF taşır; Python hücrelerinde `\r` olmasın diye `\n`'e çevrildi.

### Denenenler
Üç örnek veri seti (CSV soru-cevap, JSON sınıflandırma, TXT fıkralar) dışa aktarıldı. Python ile: 8 kod hücresinin sözdizimi;
YAML ↔ JSON birebir aynı; notebook'un ayar ve veri hücreleri gerçekten çalıştırıldı (45 / 60 / 12 örnek, ilk örnek doğru
mesaj biçiminde; gömülü ayar JSON dosyasıyla aynı). Hata yolları: başka kullanıcının işi, olmayan/boş klasör, silinmiş veri
dosyası, yazma izni olmayan klasör → Türkçe mesaj. Aynı işin ikinci dışa aktarımı yeni klasöre ("(Colab) 2"). Gerçek
geliştirme veritabanının kopyasında yeni sütun eklendi. **Denenemeyen:** GPU gerektiren hücreler (model yükleme, eğitim)
yerel makinede çalıştırılamadı; Colab'da denenmeli.

### 7c kontrol düzeltmesi
- **Hata:** DevExpress'in ağaç görünümlü klasör penceresinde "Yeni Klasör" ile açılıp yeniden adlandırılan klasör için pencere
  yeniden adlandırmadan ÖNCEKİ yolu döndürüyordu → "Dışa aktarılacak klasör bulunamadı".
- **Çözüm:** Windows'un standart klasör seçme penceresi (`FolderBrowserDialog`, Gezgin görünümü, Windows dilinde) kullanıldı;
  seçilen klasörün gerçek yolunu döndürür. Son seçilen klasör hatırlanır (yoksa Belgeler'den başlar).
- **Test:** pencerenin açıldığı, Türkçe olduğu ve test klasöründen başladığı doğrulandı; pencere İptal ile kapatıldı
  (kullanıcı klasörlerine hiçbir şey yazılmadı; Belgeler/Masaüstü içeriği öncesi-sonrası karşılaştırıldı).

## Adım 8a — Ana Sayfa (gösterge paneli)

### Eklenen sınıflar
| Sınıf | Görev |
|---|---|
| `Services/AnaSayfaServisi` | Ana sayfa verisini tek seferde hazırlar (`AnaSayfaOzeti`); son işlemleri tarih alanlarından çıkarır, göreli zaman metni |
| `AnaSayfaOzeti`, `SonIslem`, `GrafikDegeri` (record) | Ekrana giden değiştirilemez veri; hesaplanan özellikler (`ToplamEgitim`, `HicVeriYok`) |
| `Views/AnaSayfaView` | Karşılama başlığı, 4 özet kartı, 3 grafik (2 halka, 1 yatay çubuk), son işlemler listesi |
| `Views/Ortak/OzetKarti` | Kendi çizilen, tıklanabilir özet kartı (simge, başlık, büyük değer, alt bilgi) |
| `Navigation/IEkranGezgini` | Ekranın, ana pencereyi tanımadan başka ekrana geçmesi için arayüz; `AccordionShellForm` uygular |

### Kullanılan OOP kavramları
- **Bileşim (composition) ve tek sorumluluk:** `AnaSayfaServisi` kendi sorgusunu yazmaz; `ProjeServisi`, `VeriSetiServisi`,
  `OneriServisi`, `EgitimServisi`'nin listeleme metotlarını kullanır. Yetki kuralı (kullanıcı yalnızca kendi kayıtları) tek yerde kalır.
- **Arayüz / gevşek bağlılık:** `IEkranGezgini`. Ana sayfa "Veri Setleri ekranını aç" der, bunu kimin nasıl yaptığını bilmez.
  Testte ana pencere yerine aynı arayüzü uygulayan basit bir test penceresi kullanıldı.
- **Kalıtım ve metot ezme (override):** `OzetKarti : Control` — `OnPaint`, `OnMouseEnter/Leave`, `Dispose` ezildi.
- **Kapsülleme:** kartın değeri yalnızca `Guncelle(...)` ile değişir; çizim ayrıntıları (simge önbelleği, yuvarlak köşe) içeride.
- **Değiştirilemez veri (record):** ekran yalnızca hazır özeti gösterir, hesap yapmaz.
- **Gözlemci (Observer):** `EgitimYoneticisi` olayları; ana sayfa yalnızca "değişti" bayrağı koyar, arayüz zamanlayıcısı
  en fazla saniyede bir yeniler (arka plan iş parçacığından arayüze dokunulmaz). Kapanırken abonelikten çıkılır.

### Tasarım kararları
- Ayrı bir "işlem günlüğü" tablosu eklenmedi: son işlemler mevcut tarih alanlarından (oluşturma, analiz, başlangıç, bitiş,
  dışa aktarma) türetildi. Şema değişmedi.
- Kart renkleri tek vurgu rengi kuralına uyar; durum renkleri (gri/turuncu/yeşil) yalnızca eğitim durumları için.
- Göreli zamanlar ("5 dk önce") eskimesin diye ekran dakikada bir kendini yeniler.

### Karşılaşılan zorluklar
- Kartlar `TableLayoutPanel` hücresine yerleşmiyordu (boyut 0) → `Dock = Fill`.
- Başlıktaki HTML `<br>` alt satıra geçmiyordu → `LabelControl`'de sözcük kaydırma açılmalı.
- Çubuk grafiğin diyagramı (yatay çevirme, eksenler) seri eklenmeden yoktur → ayarlar `EndInit` sonrasına alındı.
- Tek dilimli halkada dilim kenarlığı gereksiz bir "dikiş" çizgisi çiziyordu → tek dilimde kenarlık kapalı.

### Denenenler (%125 ölçek)
Boş veritabanı (yönlendirici mesajlar), dolu veritabanı (4 proje, 5 veri seti, 5 öneri, 5 eğitim işi), yönetici ve normal
kullanıcı (yalnızca kendi kayıtları), küçük pencere, canlı eğitim (turuncu dilim ve "Çalışıyor" satırı geldi, bitince yeşile
döndü), kart tıklaması ve çift tıklama ile gezinme, gerçek ana pencerede ilk ekranın Ana Sayfa olması, yetkisi olmayan
ekrana (Kullanıcılar) gidilmemesi.

### 8a kontrol düzeltmeleri
Kullanıcının bildirdiği: küçük pencerede kart başlıkları kesiliyor, "Öneri yöntemleri" halkası çöküyor, zaman sütunu kesiliyor.

| Düzeltme | Nasıl |
|---|---|
| Duyarlı yerleşim | `TableLayoutPanel` yerine `Yerlesim()`: genişliğe göre kartlar 4 / 2x2 / 1, grafikler 3 / 2+1 / 1 sütun. Grafiklerin ve listenin en küçük boyutu var; sığmazsa sayfa (`XtraScrollableControl`) dikey kayar |
| Kart başlığı kesilmez | `OzetKarti.EnKucukGenislik` başlığı ölçer; yerleşim bundan dar kart yapmaz. Alt bilgi gerekirse 2 satıra kayar; başlıklar tüm kartlarda aynı hizada |
| Halka ortası yazısı | Grafik boyutu değişince deliğin çapına göre yazı boyutu hesaplanır (`MerkezYazisiniOlcekle`); açıklama (legend) grafiğin en fazla %30'unu kaplar |
| Model adları | Eksende kısa ad ("Qwen2.5-1.5B"), ipucunda tam ad; etiket gizlenmesi kapalı |
| Zaman sütunu | En uzun biçime ("14.12.2026 15:00") göre ölçülmüş sabit genişlik |
| Ana pencere en küçük boyutu | 1000x660 (mantıksal; %125'te 1250x825) |
| Gezinme geçmişi | `GezinmeGecmisi<T>` + şeritte Geri/İleri, Alt+Sol/Sağ, fare yan tuşları, touchpad yatay kaydırma, klavyenin tarayıcı tuşları |

**OOP:** `GezinmeGecmisi<T>` GENERIC ve arayüzden bağımsız (iki `Stack<T>`, kapsülleme: yalnızca `Git/Geri/Ileri` ile değişir,
`Degisti` olayı). Ana pencere `partial` sınıfla iki dosyaya bölündü (gezinme ayrı dosyada) ve `IMessageFilter` arayüzünü uygular:
fare mesajları hangi alt kontrolün üzerinde olursa olsun önce pencereye gelir. Tasarım kararı: menü, kart ve çift tıklama hepsi menü
seçimine dönüştüğü için geçmiş TEK noktada (menü seçimi değişince) tutulur.

**Zorluklar:** başlık metni sonradan geldiği için yüksekliği eski kalıyordu (veri gelince yerleşim yeniden hesaplanıyor); kaydırma
çubuğu çıkınca genişlik değişiyor (yerleşim bir kez daha hesaplanıyor). Dokunmatik yüzey çok sayıda küçük yatay kaydırma mesajı
üretir: değerler biriktirilip eşik aşılınca TEK gezinme yapılır, hareket bitene kadar yenisi yapılmaz.

**Denenenler (%125):** 420, 700, 1000, 1290 mantıksal piksel genişlik ve gerçek ana pencere (en küçük boyut ve tam ekran).
Geçmiş sınıfı: geri/ileri, aynı yere tekrar gitme, yeni gidişte ileri yığınının silinmesi, sınır. Ana pencerede: kart → Veri Setleri,
Alt+Sol/Sağ, fare yan tuşları (WM_XBUTTONUP), touchpad (WM_MOUSEHWHEEL; eşik altı kaydırma gezinmez), tarayıcı tuşu
(WM_APPCOMMAND), şerit düğmeleri ve ipuçları, grafik üzerinde fare tekerleğiyle sayfanın kayması. Gerçek dokunmatik yüzeyle
deneme yapılamadı (mesajlar programla gönderildi).

## Adım 8b — Raporlar

### Eklenen sınıflar
| Sınıf | Görevi |
|---|---|
| `Rapor` (soyut) | Tüm raporların tabanı. `Olustur` ŞABLON METOT: filtrele → satır üret → özet hesapla (sıra sabit) |
| `Rapor<TSatir>` (soyut, generic) | Satır türü belli raporların ara sınıfı; `object` ↔ `TSatir` dönüşümü tek yerde |
| `ProjeOzetiRaporu`, `VeriSetiRaporu`, `OneriRaporu`, `EgitimIsleriRaporu` | Somut raporlar: yalnızca satırları ve özetleri üretir |
| `RaporKolonu`, `RaporOzeti`, `RaporSonucu`, `RaporKaynagi` (record) | Değiştirilemez veri nesneleri: sütun tanımı, özet, sonuç, ham veri |
| `RaporFiltresi` (record) | Tarih aralığı + proje; kurucuda doğrular (bitiş < başlangıç olamaz), iki uç gün dahil |
| `RaporServisi` | Raporların verisini diğer servislerden alır (bileşim; yetki kuralı tek yerde) |
| `RaporYazdirici` | Ekrandaki tabloyu PDF / Excel / yazıcıya aktarır (başlık, filtre, oluşturan, özet, sayfa numarası) |
| `RaporlarView` | Rapor seçimi, filtre çubuğu, tablo (alt toplamlar, rozetler), aktarma düğmeleri |

### Kullanılan OOP kavramları
- **Soyut sınıf + kalıtım:** `Rapor` → `Rapor<TSatir>` → 4 rapor. Ad, açıklama, sütunlar gibi özellikler `abstract`.
- **Template Method:** `Olustur` alt sınıflarda ezilemez; alt sınıflar yalnızca `Satirlar` ve `Ozetler` adımlarını doldurur.
- **Polimorfizm:** ekran ve dışa aktarma yalnızca `Rapor` türünü bilir; listedeki rapor hangisiyse onun `Olustur`'u çalışır.
- **Generic sınıf:** `Rapor<TSatir> where TSatir : class`; satırlar kendi türüyle (`OneriSatiri` vb.) üretilir.
- **Açık/Kapalı ilkesi + DI:** raporlar DI'a aynı taban türle kaydedilir (`IEnumerable<Rapor>`); yeni rapor = yeni alt sınıf +
  bir kayıt satırı, ekran kodu değişmez (Colab dışa aktarımıyla aynı yöntem).
- **Kapsülleme / değiştirilemezlik:** `RaporFiltresi` geçersiz oluşturulamaz (kurucu doğrular, özellikler yalnızca okunur).
- **Bileşim:** `RaporlarView` ortak `ListeKontrolu`'nü kullanır (Yeni/Düzenle/Sil gizli); `RaporServisi` diğer servisleri kullanır.
- **Ayrım:** rapor arayüz bilmez; sütunlarını yalnızca TANIMLAR (`RaporKolonu`: alan, başlık, pay, biçim, alt toplam, rozet türü).
  Renk ve çizim ekranın işidir (`TemaRenkleri`, `RozetCizici`).

### Tasarım kararları
- Veri bir kez yüklenir; filtre ve rapor değişince yeniden sorgu yapılmaz (Yenile ile tazelenir).
- Dışa aktarılan belge ekrandaki tablonun kendisidir: arama metni ve sıralama korunur, ayrı bir rapor tasarımı gerekmez.
- Excel'e veri odaklı aktarılır: sayılar ve tarihler Excel'de hesaplanabilir kalır; durum/strateji gibi değerler Türkçe metin olur.
- Sütunlar en küçük ana pencereye (rapor alanı ~730 mantıksal piksel) sığacak şekilde seçildi: ilk/son loss tek "Loss"
  sütununda ("2,772 → 0,880"), ortalama/en uzun token tek "Token" sütununda, LoRA yöntemi ve r/α tek "LoRA" sütununda.
  Başka raporda zaten görünen sayılar (ör. veri setinin öneri sayısı) çıkarıldı.
- `QwenModel.KisaAd` ("Qwen2.5-1.5B"): ana sayfa grafiği ve raporlar aynı kısaltmayı kullanır (tek yerde).

### Karşılaşılan zorluklar
- `DateEdit` boş başlamıyor, bugünün tarihini gösterip raporu gizlice süzüyordu → `EditValue = null`, `AllowNullInput`.
- DevExpress'in hazır ortalaması boş hücreleri 0 sayıyordu (alt toplam %28, özet %71) → özel (Custom) alt toplam,
  yalnızca dolu hücrelerin ortalaması.
- Başlık sarma (`ColumnHeaderAutoHeight`) tek sözcüklü başlıkları "E…" yapıyordu → kaldırıldı; her sütun başlığın tamamından ve
  biçimli örnek değerden (tarih, alt toplam) dar olamaz.
- Filtre çubuğu dar pencerede taşıyordu → `FlowLayoutPanel` alt satıra kayar; etiket ve kutusu bir grup, birbirinden ayrılmaz.
- DevExpress 26.1'de `BrickStringFormat` artık `DXStringAlignment` istiyor; Excel başlığında satır numarası elle sayılıyor.

### Denenenler (%125 ölçek)
Boş veritabanı (yönlendirici mesaj, aktarma düğmeleri kapalı), dolu veritabanı, yönetici ve normal kullanıcı (yalnızca kendi
projeleri), proje filtresi, tarih aralığı (Kasım / Aralık, aynı gün iki uç dahil), ters tarih (uyarı simgesi + Türkçe mesaj, rapor
değişmez), arama ile boş sonuç, Temizle, PDF ve Excel çıktısı (scratchpad'e; içerik okunarak denetlendi), kilitli dosyaya yazma
(IOException → Türkçe mesaj), 740 / 1180 / 1500 mantıksal genişlik, gerçek ana pencerede en küçük boyut ve tam ekran.
Kaydet ve yazdır pencereleri testte açılmadı (kullanıcı klasörlerine yazmamak için).

## Adım 9a: Kabuk (üst çubuk, ekran eylemleri, durum çubuğu, sol menü, logo)

### Eklenen / değişen sınıflar
| Sınıf | Görev |
|---|---|
| `EkranEylemi` (Views/Ortak) | Ekranın bir işlemi: başlık, simge, grup, ipucu, `Etkin`, `Gorunur`, `CalistirAsync`. Durumu değişince `Degisti` olayı. |
| `IEkranEylemleri` (arayüz) | "Bu ekranın işlemleri şunlar" sözleşmesi: `IReadOnlyList<EkranEylemi> Eylemler`. |
| `AccordionShellForm.Kabuk.cs` (partial) | Üst çubuk (avatar menüsü), şeridi ekran eylemlerinden kurma, durum çubuğu, daraltılabilir sol menü. |
| `MenuBasligi` | Sol menünün tepesindeki logo + ad; kendi çizilir, tıklanınca menüyü daraltır / açar. |
| `Logo` (Views/Ortak) | Yeni mavi-beyaz logo (yükselen eğri: "eğitimle düşen loss / yükselen başarı"); SVG gömülü kaynak. |
| `TabloAktarici` (eski `RaporYazdirici`) | Herhangi bir tabloyu PDF / Excel'e aktarır, yazdırır; artık tüm listeler kullanır. |
| `ListeKontrolu` | Düğme çubuğu kalktı; Yeni/Düzenle/Sil/Yenile artık `EkranEylemi`. `EkEylemEkle`, `DisaAktarmaEylemleriniEkle`. |
| `CrudView<T>`, `RaporlarView` | `IEkranEylemleri` uygular. |

### Kullanılan OOP kavramları
- **Arayüz + polimorfizm:** kabuk açılan ekranın türünü bilmez; yalnızca `IEkranEylemleri` olup olmadığına bakar ve
  eylemlerini şeride koyar. Kullanıcılar, Projeler, Raporlar... hepsi aynı kodla şeride yansır.
- **Gözlemci (Observer):** `EkranEylemi.Degisti` olayı. Ekran yalnızca `Etkin = false` der; şeritteki düğme kendiliğinden
  kapanır. Ekran şeridi, şerit ekranı tanımaz (gevşek bağ).
- **Kapsülleme:** `CalistirAsync` eylem kapalı ya da gizliyken hiçbir şey yapmaz; kural eylemin içinde.
- **Bileşim:** `ListeKontrolu` eylemleri barındırır; `CrudView` ve `RaporlarView` ondan alır.
- **Kısmi (partial) sınıf:** ana pencere üç dosyaya bölündü: menü/ekranlar, gezinme geçmişi, kabuk.
- **Tek sorumluluk:** `TabloAktarici` yalnızca aktarma yapar; rapor ve listeler aynı kodu kullanır (tekrar yok).

### Tasarım kararları
- İşlem düğmeleri yalnızca şeritte; ekranda arama kutusu, rapor filtreleri, eğitim ekranının Başlat/Durdur'u ve formların
  Kaydet/Vazgeç'i kalır (kullanıcı kararı).
- İşlemi olmayan ekranda (Ana Sayfa) şerit tamamen gizlenir; sekme başlıkları ve "Dosya" düğmesi kaldırıldı.
- Sol menü pencerenin tepesine kadar uzanır (`NavigationControl`, `StretchToTop`): logo sol üstte, şerit açılıp kapanınca
  menü yerinden oynamaz.
- Daraltılmış menüde gruplar kaldırılır, öğeler simge listesi olur (DevExpress daraltılmış grubu dikey yazıyla gösteriyordu).

### Karşılaşılan zorluklar
- `RibbonControl.BeginUpdate/EndUpdate` dışarıya kapalı → `SuspendLayout/ResumeLayout`.
- Başlık çubuğu öğe adlarını her durumda yazıyor → Geri/İleri'nin adı boş, adı ipucunda ("Geri: Projeler (Alt+Sol ok)").
- DevExpress SVG çizicisi `<text>` öğesini çizmiyor → baş harfli avatar GDI+ ile, ekran ölçeğine göre çiziliyor.
- Daraltılmış menüde öğe arama yalnızca grupların içine bakıyordu → `GetElements()` (tüm öğeler).

### Denenenler (%125 ölçek)
Yönetici (en küçük 1000x660 ve tam ekran) ve normal kullanıcı (orta boy): tüm ekranlarda şeridin içeriği, seçim olmadan
Düzenle/Sil/Aktar kapalı, Model Kataloğu'nda normal kullanıcıya Yeni/Düzenle/Sil kilitli, Kullanıcılar menüde yok;
menüyü daraltma/açma (seçili ekran korunur, geçmişe yeni kayıt düşmez), daraltılmışken ekran değiştirme ve Geri,
avatar menüsü, durum çubuğu (Ollama kapalı → "Bekleniyor"/"Ulaşılamadı" + Yeniden Dene).

### 9a cilalama (kullanıcı kontrolünden sonra)
- **Yeni sınıflar:** `Stil` (statik: ortak görünüm kuralları), `KartPaneli` (Panel'den türer, kendi çizilir: gölgeli kart kabı),
  `AccordionShellForm.Menu.cs` (partial: menü çizimi). `OzetKarti` yeniden çizildi (gölge, renkli daire içinde beyaz simge,
  tek satır alt bilgi + ipucu).
- **OOP:** *kalıtım + override* (`KartPaneli : Panel`, `OnPaint`/`OnLayout` ezilir), *tek sorumluluk ve tekrar etmeme*
  (gölge, birincil düğme, tablo başlığı tek yerde: `Stil`), *olay güdümlü özel çizim* (`CustomDrawElement`, `CustomPaint`,
  `CustomDrawSeriesPoint`), *kapsülleme* (menü görünümü kabuğun ayrı bir partial dosyasında, dışarıya yalnızca `MenuIpucu`).
- **Tasarım kararları:** sol menü koyu lacivert (WXI'nın açık menüsü yerine kendi çizimimiz), kart simgelerinde ayırt edici renkler,
  durum noktasında kırmızı = ulaşılamadı. Mavi vurgu rengi değişmedi (kullanıcı kararı).
- **Zorluklar:**
  - Menü her açılışta genişliyordu: DevExpress açık genişliği ekran ölçeğiyle bir kez daha büyütüyordu → genişlik her açılışta sabitleniyor.
  - Grafik etiketleri HTML desteklemiyor → "Toplam" ve sayı elle çiziliyor. Halkanın yeri DevExpress'ten okunamadığı için
    orta dikey çizgide isabet testiyle ölçülüyor (`RuntimeHitTesting` açık olmadan isabet testi boş dönüyordu).
  - Şeridin başlığı form metnini eziyordu → önce şerit başlığı, sonra görev çubuğu metni atanıyor.
  - Kalın tablo başlığı en küçük pencerede başlıkları kesti ("Ol…") → başlık gri ama normal kalınlıkta.
  - Mavi Kaydet düğmesinde koyu simge kayboluyordu → simge beyaza boyanıyor.
- **Denenenler (%125):** en küçük / orta / tam ekran, yönetici ve normal kullanıcı; 5 kez daralt-aç (genişlik hep 300 px = 240
  mantıksal), dört ekranda yatay kaydırma çubuğu yok, daraltılmış menüde her öğenin ipucu, Ollama erişilemezken kırmızı nokta,
  halka merkezi ölçümü, Yeni Proje formu (birincil düğme).

### 9a düzeltmeleri (F5 kontrolünden sonra)
- Ana Sayfa'da küçük pencerede (menü daraltılmış, 1000x660) yatay kaydırma çubuğu çıkıyordu: dikey çubuk belirirken içerik bir
  anlığına sayfadan geniş kalıyor, yeniden hesaptan sonra da çubuk kapanmıyordu → yerleşim sonunda sayfa yeniden ölçülüyor,
  içerik sığdığı hâlde açık kalan yatay çubuk gizleniyor. Test: pencere 100'den fazla boyuta getirildi (menü açık/daraltılmış), hiçbirinde çubuk yok.
- Raporlar'daki alt toplam hücreleri çerçeveli kutular gibiydi → `AltToplamGorunumu` (Stil.cs) satırı düz çiziyor: üstte ince çizgi,
  kalın yazı, hücre hizası korunuyor (olay güdümlü özel çizim: `CustomDrawFooter`, `CustomDrawFooterCell`).

## Adım 9b: Uygulama simgesi ve iki parçalı giriş ekranı

### Eklenen / değişen sınıflar
| Sınıf / dosya | Görev |
|---|---|
| `Resources/Images/uygulama.ico` | Logodan üretilen çok boyutlu simge (16, 20, 24, 32, 40, 48, 64, 128, 256 px; PNG katmanlı). Exe simgesi (`ApplicationIcon`) ve pencere simgesi. |
| `Logo.Simge` | Gömülü .ico'yu bir kez yükler (`Lazy<Icon>`); ana pencere, giriş ve eğitim ekranı kullanır. |
| `GirisVitrini` (Views/Ortak) | Giriş ekranının sol paneli: eğimli mavi zemin, beyaz logo, ad, slogan, 3 özellik, ders adı; logodaki yükselen eğrinin soluk kopyası süs olarak. |
| `GirisForm` | İki parçalı yerleşim; sağda "Hoş geldiniz" formu dikeyde ortalı, Giriş Yap birincil düğme. Doğrulama ve hata mesajları aynen. |
| `FormBoyutlandirma.Uygula` | İsteğe bağlı `ekGenislik` / `enAzYukseklik`: yanında başka bölme olan formlar da içeriğe göre boyutlanır. |

### OOP kavramları
- **Kalıtım + override:** `GirisVitrini : Control`, `OnPaint` ezilir; görünüm tamamen sınıfın içinde (kapsülleme).
- **Tek kaynak (Single Source of Truth):** logo, .ico ve vitrin aynı SVG'den; simge tek yerden (`Logo.Simge`).
- **Tembel yükleme (Lazy):** simge ve logolar ilk kullanıldıklarında bir kez yüklenir.
- **İsteğe bağlı parametre ile geriye uyumlu genişletme:** `FormBoyutlandirma.Uygula`'nın eski çağrıları değişmeden çalışır.

### Zorluklar
- Süs eğrisi özellik metninin üstünden geçiyordu → özellikler ile ders adı arasında ayrı bir bant ayrıldı.
- Form yüksekliği sol panele, sağdaki form ise ortaya göre ayarlanmalıydı → sol panel gereken yüksekliği kendisi ölçer,
  sağda üst/alt esnek boşluk öğeleri formu ortalar.
- "Devam etmek için giriş yapın." temanın soluk rengiyle okunmuyordu → `TemaRenkleri.Gri`.

### Denenenler (%125)
İlk görünüm, boş alanlarla giriş (uyarı simgeleri + Türkçe mesaj), yanlış şifre ("Kullanıcı adı veya şifre hatalı."), doğru şifre
(oturum açıldı), pencere/görev çubuğu simgesi, .ico'nun 16/32/256 px görünümü.

## Adım 9c: Ana Sayfa kaydırma akıcılığı ve kesik liste başlıkları

### Ölçüm (önce ölç, sonra düzelt)
Test düzeneği Ana Sayfa'yı fare tekerleğiyle 48 adım kaydırıp her adımın süresini ve hangi kontrolün kaç kez çizildiğini ölçtü (%125, 1000x660):

| | Adım süresi (ortanca) | %90 | Sayfa zemini çizimi (48 adımda) |
|---|---|---|---|
| Önce | 74 ms | 110 ms | 670 |
| Grafik önbelleği sonrası | 73 ms | 102 ms | 670 |
| Opak kartlar sonrası | **11 ms** | **22 ms** | **78** |

Neden: kartlar saydam zeminliydi (`BackColor = Transparent`). WinForms saydam kontrolü çizerken ANA kontrolün (temalı sayfa) zeminini
o kontrolün altına yeniden çizer; kaydırmada her kart taşındığı için adım başına ~14 kez tema zemini çiziliyordu.
Çözüm: kartlar opak; `BackColor` ana kontrolden miras alınır (WinForms'ta "ambient" özellik), zemin tek seferde, çift arabellekte dolar.
Grafiklere ayrıca `CacheToMemory` verildi (çizim belleğe alınır; etkisi küçük ama zararsız).

### Kesik başlıklar
Model Kataloğu'nda "QLoRA VR…", "Ol…" (Ollama) başlıkları, Eğitim İşleri'nde "20.12.202…" tarihi kesiliyordu.
`ListeKontrolu.KolonEkle` artık sütunun en dar hâlini başlığın tamamından (tarih sütununda biçimli örnek tarihten) dar yapmaz;
isteğe bağlı `ornek` parametresi kısa değerlerin ("Simülasyon", "Qwen2.5") kesilmesini önler. Bütün ekranlar en küçük pencerede yatay
kaydırma çubuğu olmadan denendi.

### OOP kavramları
- **Kalıtım:** kartlar `Control`/`Panel`'den türer; `BackColor`'ın ana kontrolden miras alınması WinForms'un sağladığı davranış.
- **İsteğe bağlı parametre ile geriye uyumlu genişletme:** `KolonEkle(..., ornek)`; mevcut çağrılar değişmeden çalışır.
- **Tek sorumluluk:** sütun genişlik kuralı tek yerde (`KolonEkle`), tüm liste ekranları kendiliğinden düzeldi.

## Adım 9d: Eğitim platformlarından esinlenen dört görüntü iyileştirmesi
(Hugging Face AutoTrain, Weights & Biases, OpenAI fine-tuning ekranlarından esinlenildi. Veritabanı şeması ve mevcut mantık DEĞİŞMEDİ.)

| # | İyileştirme | Sınıflar |
|---|---|---|
| 1 | Analiz sonucunda veri setinin ilk 5 örneği (tablo) | `DatasetAnalyzer.Onizle` (yeni), `VeriSetiServisi.OnizlemeGetirAsync`, `AnalizSonucuFormu` |
| 2 | Öneri kartındaki her LoRA ayarında ⓘ ve sade Türkçe açıklama | `LoraAciklamalari` (yeni), `KartYardimcisi.KartOlustur(..., ipucu)` |
| 3 | "Hedef GPU'da tahmini eğitim süresi: ~X dk" (kaba tahmin) | `EgitimSuresiTahmini` (yeni, saf record) |
| 4 | Loss grafiğinde simüle doğrulama kaybı; az veride ezberleme görünür | `DogrulamaKaybi` (yeni, saf statik sınıf), `EgitimEkraniFormu` |

### OOP kavramları
- **Template Method'un yeniden kullanımı + polimorfizm:** `Onizle`, `Analiz` ile aynı okuma adımlarını (`DosyayiOku` + soyut `OrnekleriOku`)
  kullanır; CSV/JSON/TXT farkını alt sınıflar bilir, önizleme kodu bilmez.
- **Factory:** önizleme de analizciyi `AnalyzerFactory`'den alır.
- **Katmanlı mimari:** ekran dosya okumaz; servis (`OnizlemeGetirAsync`) okur, hatayı Türkçe `AnalizException`'a çevirir.
- **Aşırı yükleme (overload):** `KartOlustur`'un ipuçlu ikinci sürümü; ilki aynen çalışır.
- **Değiştirilemez değer nesnesi (record) ve saf fonksiyon:** `EgitimSuresiTahmini.Hesapla`, `DogrulamaKaybi.Hesapla` veritabanı/arayüz bilmez,
  aynı girdiye aynı sonucu verir (birim testi kolay). Gürültü işin tohumundan üretilir (deterministik).
- **Tek kaynak:** ayar açıklamaları tek sınıfta (`LoraAciklamalari`).

### Hesaplar
- **Süre:** toplam token = örnek × min(ortalama token + şablon payı, maks. dizi) × epoch; işlem ≈ 6 × parametre × token; GPU hızı bellek
  profiline göre (T4 ~12, RTX 4090/L4 ~45, A100 ~100 TFLOPS); QLoRA ×1,4. Model indirme/yükleme hariç. Örnek: 1000 örnek, 1,5B, T4 → ~8 dk.
- **Doğrulama kaybı:** eğitim kaybı + genelleme farkı (0,06 + 0,5/√örnek) + ezberleme (0,05·e·(epoch − x₀)^1,3; e = ezber eğilimi:
  300/örnek · √(rank/8) · √(lr/2e-4)). 45 örnekte en düşük ~2. epoch, sonra 1,05 → 1,84; 2000 örnekte iki eğri birlikte iner.
  Eğitim bitince doğrulama kaybı en düşüğünün %5 üstüne çıktıysa sonuçta "ezberlemeye başladı" notu gösterilir.

### Zorluklar
- Önizleme tablosunun %125 ölçekte 5 satırı göstermesi: öğe yüksekliği başlık yazısını da içeriyordu → yükseklik başlık payıyla hesaplandı,
  dikey kaydırma kapatıldı. DevExpress tabloda öğe başlığını kendiliğinden gizliyordu → `TextVisible = true`.
- Analiz penceresi büyük dosyada beklemesin diye önizleme pencere açıldıktan sonra arka planda okunur.

## DevExpress bileşenleri ve özel çizim

### Kullanılan DevExpress bileşenleri

| Bileşen (sınıf) | Ad alanı | Nerede (dosya) | Ne için |
|---|---|---|---|
| `RibbonForm` | XtraBars.Ribbon | `AccordionShellForm.cs` | Ana pencere (başlık çubuğu şerit ile birleşik) |
| `RibbonControl`, `RibbonPage`, `RibbonPageGroup` | XtraBars.Ribbon | `AccordionShellForm.Designer.cs`, `AccordionShellForm.Kabuk.cs` | Üst çubuk ve ekran eylemleri şeridi |
| `RibbonStatusBar`, `BarStaticItem` | XtraBars.Ribbon / XtraBars | `AccordionShellForm.Kabuk.cs` | Durum çubuğu: yapay zekâ durumu, veritabanı, sürüm |
| `BarButtonItem` | XtraBars | `AccordionShellForm.Kabuk.cs`, `AccordionShellForm.Gezinme.cs` | Şerit eylemleri, Geri / İleri, Yeniden Dene, avatar |
| `PopupMenu` | XtraBars | `AccordionShellForm.Kabuk.cs` | Avatar menüsü (Şifremi Değiştir / Çıkış Yap) |
| `AccordionControl`, `AccordionControlElement` | XtraBars.Navigation | `AccordionShellForm.Designer.cs`, `AccordionShellForm.Menu.cs` | Daraltılabilir sol menü |
| `NavigationFrame`, `NavigationPage` | XtraBars.Navigation | `AccordionShellForm.cs`, `AccordionShellForm.Kabuk.cs` | Ekranlar arası geçiş |
| `XtraUserControl` | XtraEditors | `CrudView.cs`, `ListeKontrolu.cs`, `AnaSayfaView.cs`, `RaporlarView.cs`, `YapimAsamasindaView.cs` | Ekranların taban sınıfı |
| `XtraForm` | XtraEditors | `GirisForm.cs`, `KayitDialogu.cs`, `AnalizSonucuFormu.cs`, `OneriKartiFormu.cs`, `EgitimEkraniFormu.cs` | Pencereler ve formlar |
| `XtraScrollableControl` | XtraEditors | `AnaSayfaView.cs` | Ana sayfanın dikey kayan içeriği |
| `GridControl`, `GridView`, `GridColumn` | XtraGrid | `ListeKontrolu.cs`, `RaporlarView.cs`, `AnaSayfaView.cs`, `AnalizSonucuFormu.cs` | Listeler, raporlar, son işlemler, ilk 5 örnek |
| `RepositoryItemProgressBar` | XtraEditors.Repository | `EgitimIsleriView.cs` | Eğitim işleri listesinde ilerleme çubuğu hücresi |
| `ChartControl`, `DoughnutSeriesView`, `SideBySideBarSeriesView` | XtraCharts | `AnaSayfaView.cs` | Ana sayfa halka ve çubuk grafikleri |
| `ChartControl`, `LineSeriesView` | XtraCharts | `EgitimEkraniFormu.cs` | Eğitim ve doğrulama kaybı grafiği |
| `LayoutControl`, `LayoutControlItem`, `EmptySpaceItem` | XtraLayout | `KayitDialogu.cs`, `GirisForm.cs`, `AnalizSonucuFormu.cs`, `OneriKartiFormu.cs`, `EgitimEkraniFormu.cs` | Hizalı form alanları, içeriğe göre boyutlanma |
| `TextEdit`, `MemoEdit`, `CheckEdit`, `SpinEdit` | XtraEditors | Tüm kayıt formları (`KullaniciFormu`, `ProjeFormu`, `ModelFormu`, `OneriDuzenleFormu`…), `GirisForm.cs` | Metin, sayı ve seçim alanları |
| `ButtonEdit` | XtraEditors | `VeriSetiFormu.cs` | Dosya yolu + "…" düğmesi |
| `ImageComboBoxEdit` | XtraEditors | `EnumKutusu.cs` ve formlar, `RaporlarView.cs` | Açılır listeler (enum, proje, öneri seçimi) |
| `ComboBoxEdit`, `DateEdit` | XtraEditors | `RaporlarView.cs` | Rapor seçimi ve tarih filtresi |
| `SimpleButton` | XtraEditors | Formlar, `RaporlarView.cs` | Kaydet / Vazgeç, Başlat / Durdur, Uygula / Temizle |
| `LabelControl` (HTML metin) | XtraEditors | Sonuç pencereleri, `KartYardimcisi.cs` | Özet kartları, rozetler, açıklamalar |
| `PanelControl` | XtraEditors | `ListeKontrolu.cs`, `RaporlarView.cs` | Arama ve filtre bölümleri |
| `ProgressBarControl` | XtraEditors | `EgitimEkraniFormu.cs` | Canlı eğitim ilerlemesi |
| `MarqueeProgressBarControl` | XtraEditors | `OneriOlusturFormu.cs` | "Yapay zekâ düşünüyor…" bekleme göstergesi |
| `XtraMessageBox` | XtraEditors | `CrudView.cs`, `EgitimEkraniFormu.cs`, `TabloAktarici.cs`, `Program.cs` … | Türkçe onay, uyarı ve hata mesajları |
| `DXErrorProvider` | DXErrorProvider | `ZorunluAlanKontrolu.cs` | Zorunlu alan uyarı simgeleri |
| `SuperToolTip`, `ToolTipController` | Utils | `AccordionShellForm.Kabuk.cs`, `KartYardimcisi.cs`, `OneriKartiFormu.cs` | Daraltılmış menü ipuçları, ⓘ açıklamaları, süre tahmininin ayrıntısı |
| `PrintableComponentLink`, `PrintingSystem`, `PrintTool` | XtraPrinting | `TabloAktarici.cs` | PDF'e / Excel'e aktarma, yazdırma |
| `GridLocalizer`, `Localizer`, `DialogsLocalizer` | Localization | `TurkceYerellestirme.cs` | DevExpress'in kendi yazılarını Türkçeleştirme (kalıtımla) |
| `SvgImage` ve SVG simge kütüphanesi | Utils.Svg | `Simgeler.cs`, `Logo.cs`, menü / şerit / düğmeler | Simgeler ve logo |
| `UserLookAndFeel` (WXI teması) | LookAndFeel | `Program.cs` | Tek tema |

### Özel çizim (hazır bileşen yerine kendi çizdiğimiz parçalar)

| Parça | Yöntem | Dosya | Neden özel çizim? |
|---|---|---|---|
| Ana sayfa özet kartı (renkli daire içinde simge, değer, alt bilgi, gölge) | `Control` kalıtımı, `OnPaint` override | `Views/Ortak/OzetKarti.cs` | Gölgeli yuvarlak kart ve renkli simge dairesi hazır kontrollerle elde edilemiyordu |
| Gölgeli başlıklı kart kabı (grafik ve tablo çevresi) | `Panel` kalıtımı, `OnPaint` override; `Stil.KartCiz` | `Views/Ortak/Stil.cs` (`KartPaneli`) | Ana sayfa ve listelerde aynı kart görünümü |
| Giriş ekranının sol tanıtım paneli | `Control` kalıtımı, `OnPaint` override | `Views/Ortak/GirisVitrini.cs` | Eğimli zemin, logo, süs eğrisi ve özellik listesi tek yüzeyde |
| Sol menü başlığı (logo + ad) | `Control` kalıtımı, `OnPaint` override | `AccordionShellForm.Kabuk.cs` (`MenuBasligi`) | Lacivert zeminde logo; tıklanınca menüyü daraltır |
| Sol menü öğeleri (lacivert zemin, beyaz simge, seçili öğe yuvarlak mavi) | `AccordionControl.CustomDrawElement` | `AccordionShellForm.Menu.cs` | Temanın menü çizimi koyu zemin tasarımına uymuyordu |
| Kullanıcı avatarı (baş harfler) | GDI+ ile `Bitmap` | `AccordionShellForm.Kabuk.cs` (`AvatarCiz`) | DevExpress SVG çizicisi `<text>` öğesini çizmiyor |
| Tablodaki renkli durum etiketleri (rozet) | `GridView.CustomDrawCell` | `Views/Ortak/RozetCizici.cs` | Yuvarlak köşeli renkli etiket; arama/sıralama gerçek değerle çalışmaya devam eder |
| Raporların alt toplam satırı | `GridView.CustomDrawFooter`, `CustomDrawFooterCell` | `Views/Ortak/Stil.cs` (`AltToplamGorunumu`) | Temanın kutulu hücreleri giriş kutusuna benziyordu; düz satır + ince çizgi |
| Boş liste mesajı | `GridView.CustomDrawEmptyForeground` | `ListeKontrolu.cs`, `AnaSayfaView.cs`, `AnalizSonucuFormu.cs` | Yönlendirici Türkçe mesaj ("Henüz proje yok…") |
| Halka grafiğin ortasındaki "Toplam" ve sayı | `ChartControl.CustomPaint` (+ isabet testiyle halka ölçümü) | `AnaSayfaView.cs` (`MerkezYazisiniCiz`) | Grafiğin toplam etiketi HTML/iki satır biçimini desteklemiyor |
| Grafik açıklamasındaki yuvarlak işaretler | `ChartControl.CustomDrawSeriesPoint` (`LegendMarkerImage`) | `AnaSayfaView.cs` | Dilim şekli yerine "● ad %yüzde" görünümü |
| Logo ve uygulama simgesi | SVG → `Bitmap` / çok boyutlu `.ico` | `Views/Ortak/Logo.cs`, `Resources/Images/` | Tek SVG kaynaktan her boyutta net logo |
| Beyaz simgeler (mavi düğme, renkli daire üzerinde) | `ColorMatrix` ile boyama | `Stil.BeyazaBoya` | Renkli SVG simgeler koyu/renkli zeminde kayboluyordu |

Özel çizilen kartlar **opaktır** (zemin rengi ana kontrolden miras alınır): saydam kontroller kaydırmada ana zemini her adımda
yeniden çizdirip sayfayı takıldırıyordu (bkz. Adım 9c).

## Kurulum programı (setup.exe)

- **Araç:** Inno Setup 6.7; betik `kurulum/ModelEgitimAsistani.iss`. Girdi, self-contained `dotnet publish` çıktısıdır (win-x64);
  hedef bilgisayarda .NET ve DevExpress gerekmez.
- **Türkçe sihirbaz:** Hoş geldiniz → Hedef klasör → Ek işlemler (masaüstü simgesi) → Kurulmaya hazır → Kuruluyor → Tamamlandı.
  Sihirbaz görselleri uygulama simgesinden üretilir (`kurulum/sihirbaz-gorselleri.ps1`; %100 ve %250 ölçek).
- **Kullanıcı başına kurulum** (`PrivilegesRequired=lowest`, `%LOCALAPPDATA%\Programs`). Zorluk: uygulama veritabanını exe'nin yanına
  (`AppContext.BaseDirectory\Veri`) yazıyor; "Program Files"a kurulsaydı yazma izni olmadığı için veritabanı oluşturulamazdı.
  Kod değiştirmek yerine yazılabilir bir kurulum konumu seçildi; yönetici izni de gerekmiyor.
- **Kısayollar:** Başlat menüsünde uygulama, Örnek Veriler, Nasıl Çalıştırılır, Kaldır; isteğe bağlı masaüstü kısayolu.
- **Kaldırma:** dosyalar, kısayollar, "Uygulamalar" kaydı ve çalışırken oluşan `Veri\` klasörü silinir (`[UninstallDelete]`).
- **Zorluk:** `Compression=lzma2/ultra64` (64 MB sözlük + çok iş parçacığı) derleyicide "Out of memory" verdi; `lzma2/max` ile çözüldü
  (paket 535 MB → kurulum programı ~171 MB).
- **Deneme:** bu bilgisayarda kurulup açıldı (giriş ekranı, veritabanı oluştu) ve kaldırıldı (geride dosya/kısayol/kayıt kalmadı).
  Adımların görüntüleri: `docs/rapor-gorselleri/kurulum/`.
