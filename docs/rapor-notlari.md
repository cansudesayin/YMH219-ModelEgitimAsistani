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
