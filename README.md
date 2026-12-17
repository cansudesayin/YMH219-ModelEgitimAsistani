# Yapay Zekâ Destekli Model Eğitim Asistanı

> Nesne Tabanlı Programlama (YMH 219) dersi dönem sonu projesi

Kullanıcının veri setini analiz edip uygun **Qwen** dil modelini ve **LoRA** ince ayar
parametrelerini gerekçesiyle öneren, model eğitim süreçlerini yöneten bir Windows masaüstü uygulaması.

> ⚠️ Uygulama gerçek GPU eğitimi yapmaz. Eğitim simüle edilir ya da Google Colab'da çalıştırılmak
> üzere yapılandırma dosyası dışa aktarılır.

## Özellikler

- Kullanıcı girişi (şifreler hash'lenerek saklanır)
- Kullanıcı, proje, veri seti, model kataloğu, öneri ve eğitim işi kayıtları için ekleme, listeleme,
  güncelleme, silme ve raporlama (CRUD)
- CSV / JSON / TXT veri setlerinin otomatik analizi
- Model ve LoRA ayarı önerisi
  - **Yapay zekâ ile:** yerel olarak çalışan Qwen modeli (Ollama)
  - **Kural tabanlı:** Ollama erişilemezse kullanılır; kullanıcıya açıkça bildirilir
- Eğitim işi takibi (Bekliyor → Çalışıyor → Bitti), simülasyon ve Colab'a aktarım
- Grafikler ve PDF / Excel raporları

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
yöntemin ürettiğini gösteren etiketle ("Ollama" / "Kural Tabanlı") ve madde madde gerekçesiyle açılır.
Önerilen ayarlar **Düzenle** ile değiştirilebilir (kartta "elle değiştirildi" notu çıkar).

Kural tabanlı yöntemin başlıca kuralları:

| Karar | Kural |
|---|---|
| Model boyutu | Örnek sayısına göre basamak (< 200 → ~0,5B, < 2.000 → ~1,5B, < 20.000 → ~3B, daha fazlası → ~7B); üretken görevde bir basamak büyük, sınıflandırmada bir basamak küçük; Türkçe metin üretiminde en az ~1,5B |
| Model seçimi | Hedef boyuta en yakın, bağlamı yeten ve GPU belleğine sığan aktif model; kod görevinde Coder modelleri |
| LoRA / QLoRA | Tahmini 16-bit LoRA belleği GPU'yu aşıyorsa QLoRA (4-bit) |
| Dizi uzunluğu | En uzun örnek + şablon payı, 2'nin kuvvetine yuvarlanır (256–4.096) |
| Rank, epoch, batch | Az veride düşük rank ve yüksek dropout, daha çok epoch; batch dizi uzunluğu ve belleğe göre, gradyan birikimiyle tamamlanır |

## Proje yapısı ve OOP tasarımı

Ayrıntılı geliştirme notları için: [docs/rapor-notlari.md](docs/rapor-notlari.md)

- `DatasetAnalyzer` (soyut sınıf) → `CsvAnalyzer`, `JsonAnalyzer`, `TextAnalyzer`: kalıtım ve polimorfizm
- `IModelRecommender` (arayüz) → `RuleBasedRecommender`, `LlmRecommender`: Strategy deseni
- `AnalyzerFactory`: Factory deseni
- `QwenModel`, `TrainingJob`: kapsülleme ve durum takibi

*Bu README proje ilerledikçe güncellenmektedir.*
