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
