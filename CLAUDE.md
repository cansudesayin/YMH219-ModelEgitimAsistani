# Yapay Zekâ Destekli Model Eğitim Asistanı

Nesne Tabanlı Programlama (YMH 219) dersi dönem sonu projesi.

## Konu
Kullanıcının veri setini analiz edip uygun **Qwen** modelini ve eğitim (**LoRA**) ayarlarını
gerekçesiyle öneren, model eğitim süreçlerini yöneten bir masaüstü otomasyonu.

- **Gerçek GPU eğitimi YOK.** Eğitim ya simüle edilir ya da Google Colab için
  yapılandırma dosyası (ör. JSON/YAML + notebook şablonu) dışa aktarılır.
- Arayüz dili **Türkçe** (menüler, etiketler, mesajlar, sütun başlıkları).

## Teknoloji
- C# WinForms, **.NET 10** (`net10.0-windows`), Nullable + ImplicitUsings açık
- **DevExpress v26.1** (deneme sürümü kurulu), Template Kit ile oluşturuldu
- Application Builder: `Microsoft.Extensions.Hosting` ile DI (`Program.cs`)
- Kabuk: `AccordionShellForm` (RibbonForm + AccordionControl + NavigationFrame).
  Her görünüm bir `XtraUserControl`; DI'a kaydedilir, `NavigationPage.Tag = typeof(View)` ile açılır.
- Çözüm: `YMH219-ModelEgitimAsistani.slnx`, proje: `ModelEgitimAsistani/ModelEgitimAsistani.csproj`
- Derleme: `dotnet build YMH219-ModelEgitimAsistani.slnx` (Visual Studio'da da derlenip çalışıyor)

## Hocanın beklentisi
Otomasyon: ilişkili tablolar ve CRUD — **ekle, listele, güncelle, sil, raporla**.

### Tablolar
| Tablo | Açıklama |
|---|---|
| Kullanicilar | Uygulama kullanıcıları |
| Projeler | Kullanıcıya ait eğitim projeleri |
| VeriSetleri | Projeye ait veri setleri (CSV / JSON / TXT) ve analiz sonuçları |
| Modeller | Qwen model kataloğu (parametre sayısı, bağlam uzunluğu, VRAM vb.) |
| Oneriler | Veri seti için önerilen model + LoRA ayarları + gerekçe |
| EgitimIsleri | Eğitim işleri; durum: **Bekliyor / Çalışıyor / Bitti** |

## OOP tasarımı (ders OOP olduğu için önemli)
- `DatasetAnalyzer` **soyut sınıfı** → `CsvAnalyzer`, `JsonAnalyzer`, `TextAnalyzer`
  (kalıtım, polimorfizm)
- `IModelRecommender` **arayüzü** → `RuleBasedRecommender`, `LlmRecommender` (Strategy deseni)
- `AnalyzerFactory` (Factory deseni) — dosya uzantısına göre analizci üretir
- `QwenModel` (kapsülleme — doğrulamalı özellikler, private alanlar)
- `TrainingJob` durum takibi (Bekliyor → Çalışıyor → Bitti geçişleri kontrollü)

## Çalışma kuralları
- Her anlamlı adımdan sonra küçük bir git commit at.
- Kod yazmaya, plan kullanıcı tarafından onaylandıktan sonra başla.
