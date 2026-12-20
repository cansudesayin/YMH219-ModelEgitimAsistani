# Yapay Zekâ Destekli Model Eğitim Asistanı

> **KALICI KURAL: Kullanıcıya her zaman Türkçe yanıt ver** (açıklamalar, özetler, sorular, plan dosyaları dahil).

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

## Onaylanan kararlar
- Veritabanı: **EF Core + SQLite** (tek `.db` dosyası, ilk açılışta oluşturulur ve Qwen kataloğu yüklenir).
- `LlmRecommender`: **Ollama** üzerinden yerel **`qwen2.5:3b`** (WSL2'de çalışan Ollama, bkz. "Ollama" bölümü).
  Ollama erişilemezse otomatik olarak `RuleBasedRecommender`'a geri dönülür.
- **Giriş ekranı** olacak; şifreler hash'lenerek saklanır (düz metin asla).

## Föy gereksinimleri (zorunlu)
- **Yapay zekâ zorunlu.** Ollama yoksa kural tabanlı öneriye geçilir, ama bu kullanıcıya **açıkça**
  gösterilir (hangi stratejinin kullanıldığı ve neden). Demoda Ollama çalışır halde gösterilecek.
- **Tüm formlarda girdi doğrulama**, anlamlı Türkçe hata/uyarı mesajları.
- **Veritabanı ve dosya işlemlerinde try/catch** ile düzgün hata yönetimi (kullanıcıya Türkçe mesaj).
- **README:** tanıtım, kurulum/çalıştırma, kullanılan teknolojiler (güncel tutulacak).
- **docs/rapor-notlari.md:** her adım sonunda eklenen sınıflar, kullanılan OOP kavramları ve yerleri,
  karşılaşılan zorluklar (ER şeması ve UML için malzeme).

## Arayüz tasarım kuralları (arayüz kalitesi 10 puan — 4. adımdan itibaren TÜM ekranlarda)
- **WXI teması**, **tek bir vurgu rengi** (WXI mavisi); her yerde tutarlı (ekranlara özel renk/tema yok). Kullanıcı onaylı
  istisnalar: koyu lacivert sol menü zemini, Ana Sayfa kart simge renkleri (proje mavi, veri seti mor, bekleyen turuncu,
  tamamlanan yeşil), kırmızı hata durumu. Mavi tema DEĞİŞTİRİLMEZ.
- Menü öğeleri ve Ribbon düğmelerinde **DevExpress SVG simgeleri**.
- **Ana sayfa:** 4 özet kartı (Toplam Proje, Veri Seti, Bekleyen Eğitim, Tamamlanan Eğitim),
  durum grafiği ve son işlemler listesi.
- **Listeler:** arama kutusu; duruma göre renkli etiketler (Bekliyor **gri**, Çalışıyor **turuncu**,
  Bitti **yeşil**); boş listede yönlendirici mesaj (ör. "Henüz proje yok. Eklemek için 'Yeni' düğmesine tıklayın.").
- **Formlar:** LayoutControl ile hizalı alanlar; zorunlu alanlarda uyarı simgesi (DXErrorProvider).
- **Eğitim ekranı:** canlı ilerleme çubuğu ve epoch'a göre düşen loss grafiği.
- **Öneri ekranı:** önerilen model büyük bir kartta, gerekçesi ve "Ollama" / "Kural tabanlı" etiketiyle.

## Ollama (6. adım) — HAZIR, Windows'a KURMA
- Ollama kullanıcının bilgisayarında **WSL2 Ubuntu-24.04** içinde kurulu; kullanıcı `ollama serve` ile **elle** başlatır.
- Model: **`qwen2.5:3b`** (indirilmiş, hazır). Başka model indirme.
- Windows'tan erişim: **`http://localhost:11434`** (kullanıcı doğruladı).
- **Ollama'yı Windows'a KURMA**, WSL içinde de kurulum/güncelleme/model indirme yapma; Ollama'yı uygulamadan
  ya da komutla başlatma/durdurma. Erişilemezse (ör. `ollama serve` çalışmıyor) uygulama kural tabanlıya düşer ve
  kullanıcıya "Ollama'ya ulaşılamadı, WSL'de `ollama serve` çalışıyor mu?" gibi açık bir mesaj gösterir.
- Adres ve model adı koda gömülmez; ayar olarak tutulur (varsayılan: `http://localhost:11434`, `qwen2.5:3b`).

## Mimari notlar
- Menü yapısı `Navigation/MenuTanimlari.cs` içinde tanımlıdır. Yeni ekran: oraya `GorunumTipi` ver ve
  `Program.cs` içinde DI'a kaydet. `GorunumTipi` null ise `YapimAsamasindaView` gösterilir.
- WinForms tasarımcısı generic taban sınıfları açamaz. Bu yüzden CRUD ekranları **koddan** kurulur (.Designer.cs yok):
  `CrudView<T>` (soyut, generic, Template Method) içinde `ListeKontrolu` (composition) bulunur; ekle/düzenle pencereleri
  `KayitDialogu`'ndan türetilir. Yeni CRUD ekranı = `CrudView<T>` + `KayitDialogu` alt sınıfı (bkz. `Views/Ortak/`).
- **SVG simgeleri her zaman `Simgeler.Al(yol)` ile yüklenir** (DevExpress yoldaki boşlukları `%20` ister; aksi halde
  sessizce null döner ve simge görünmez). Doğrudan `ImageResourceCache...GetSvgImage` ÇAĞIRMA.
- Renkler yalnızca `TemaRenkleri` sınıfından alınır (vurgu = WXI'nın birincil rengi; durum renkleri gri/turuncu/yeşil/kırmızı;
  menü renkleri `Menu*`; kart rengi `Mor`).
- **Ortak görünüm `Stil` sınıfında** (`Views/Ortak/Stil.cs`): gölgeli yuvarlak kart (`Stil.KartCiz`, gölge payı kontrolün İÇİNDE:
  `Stil.GolgePayi`), `KartPaneli` (başlıklı kart kabı; Ana Sayfa panelleri ve listelerin tablosu), `BirincilDugme` (Kaydet, Başlat:
  vurgu zemin + beyaz simge), `TabloGorunumu` (gri başlık satırı, KALIN DEĞİL: kalın başlık sütunları kesiyordu), `FormKenari`,
  `BeyazaBoya` (renkli SVG'yi beyaz yapar), `AltToplamGorunumu.Uygula` (alt toplam = düz satır: üstte ince çizgi, kalın yazı;
  temanın kutulu hücreleri giriş kutusuna benziyordu). Yeni ekran/form bunları kullanır; ölçüyü tek tek yazma.
- **Kaydırma akıcılığı (9c):** kendi çizilen kartlar (`OzetKarti`, `KartPaneli`) SAYDAM YAPILMAZ: saydam kontrol her çizimde
  ana kontrolün tema zeminini yeniden çizdirir; Ana Sayfa'da tekerlek adımı 74 ms'ye çıkıyordu (opak: ~11 ms). Zemin `BackColor`
  mirasıyla (ambient) dolar. Grafiklerde `CacheToMemory = true`. Düzenekte "kaydir" modu adım sürelerini ve çizim sayılarını ölçer.
- **Liste başlıkları kesilmez:** `KolonEkle` en dar hâli başlığın tamamına (tarih sütununda biçimli örnek tarihe) göre belirler;
  kısa ama kesilmemesi gereken değer için `ornek:` ver (ör. "Simülasyon"). Toplam en dar genişlik en küçük pencereyi aşmamalı.
- **Ana Sayfa yatay kaydırma:** dikey çubuk çıkarken yatay çubuk açılıp kalıyordu (daraltılmış menü + en küçük pencere);
  `Yerlesim` sonunda yeniden ölçülür, gerekirse gizlenir. Düzenekte "tara" modu pencereyi birçok boyuta getirip denetler.
- Tema değiştirme arayüzü kaldırıldı (tek vurgu rengi kuralı). DevExpress yazıları `TurkceYerellestirme` ile Türkçe.
- **Ekran ölçeklendirmesi (DPI):** kullanıcının ekranı %125; uygulama PerMonitorV2 çalışır. Koddan verilen sabit pikseller
  kendiliğinden büyümez: kontrol boyutları `LogicalToDeviceUnits(px)` ile ölçeklenir; **pencere yüksekliği sabit yazılmaz**,
  `FormBoyutlandirma.Uygula(...)` ile LayoutControl'ün istediği boyuta göre hesaplanır; LayoutControl'de `AutoScroll = false`.
  Yeni form/ekran yazınca görsel testi **yüksek DPI modunda** yap (`Application.SetHighDpiMode(PerMonitorV2)`) ve hata
  yollarını (boş alan, yanlış giriş) da dene; yoksa sorun gizli kalır.
- **Zorunlu alan uyarısı `ZorunluAlanKontrolu` ile yapılır** (DXErrorProvider). `DXValidationProvider` simgeyi çizmiyor, KULLANMA.
- Veritabanı şeması değişirse: yeni SÜTUN ise `VeritabaniBaslatici.SemayiGuncelle`'ye `SutunYoksaEkle` satırı ekle
  (kullanıcının deneme verisi korunur). Büyük değişiklikte (tablo/ilişki) geliştirme DB'sini sil: `ModelEgitimAsistani/bin/Debug/net10.0-windows/Veri/`.
- **Öneri:** `OneriMotoru/` klasörü. `IModelRecommender` (Strategy) → `RuleBasedRecommender` (6a), `LlmRecommender` (6b).
  Stratejiler DB bilmez, `OneriGirdisi` alır, `OneriTaslagi` döner; `OneriServisi` kaydeder. Uygun model listesi
  `RuleBasedRecommender.UygunModeller` (yapay zekâ da aynı listeden seçer).
- **Ollama kodu:** `OneriMotoru/Ollama/`. `OllamaIstemcisi` (HTTP, tek örnek), `OllamaIsitici` (girişten sonra arka planda ısıtma,
  `DurumDegisti` olayı → abone formlar `BeginInvoke` kullanır ve kapanırken abonelikten çıkar), ayarlar `appsettings.json` → `OllamaAyarlari`
  (`IOptions`). Ollama hatası `OllamaException`; `OneriServisi` yakalayıp kural tabanlıya düşer ve nedeni `StratejiNotu`'na yazar.
  Model CPU'da yavaş (~2-3 token/sn): istemi ve istenen JSON alanlarını KISA tut; `LlmRecommender.SabitBaslangic`
  (sistem mesajı + örnek soru/yanıt turu) sabit kalmalı (ısıtmada önbelleğe alınır). Gerekçe kalitesi örnek turla sağlanır;
  istemde yasak ifade ALINTILAMA (model onu kullanır), yorum gerektiren değerleri (veri miktarı, bellek %) hazır ver.
- **Sonuç pencereleri** (analiz, öneri kartı) ortak `KartYardimcisi`'ni kullanır (kart, kart ızgarası, HTML kaçış/renk).
- **Test düzeneği:** DevExpress deneme sürümünün "About DevExpress" kutusu test sürecini bekletebilir; düzenekte bu pencereyi
  kapatan bir gözcü iş parçacığı var (yalnızca kendi test süreci için).
- Her alt adımdan (4c, 4d...) sonra kullanıcının F5 kontrol sonucunu bekle, sonra devam et.
- **Derleme:** `dotnet build ... -nodeReuse:false -p:UseSharedCompilation=false` ile çalıştır ve sonunda `dotnet build-server shutdown`
  çalıştır (Visual Studio'da dosya kilitlenmesi olmasın). Visual Studio'nun kendi MSBuild/VBCSCompiler süreçlerine (ebeveyni devenv.exe) DOKUNMA.
- **Silme kuralı:** silinemeyecek kayıt için onay SORULMAZ; `CrudView<T>.SilmeEngeliniBulAsync` onaydan önce çalışır ve nedeni
  Türkçe uyarı olarak gösterir (kendini silme, bağlı kaydı olan kayıt vb.). Yeni CRUD ekranı bağlı kayıt kuralını burada tanımlar.
- **Salt okunur ekran:** `CrudView<T>.DegisiklikYapilabilir` false ise liste görünür, Yeni/Düzenle/Sil kilitli (ör. Model Kataloğu: değişiklik yalnızca yönetici).
- **Tuzak:** `ImageComboBoxItem(string, int)` sayıyı SİMGE indeksi sanır; sayısal değer için `(object)id` ver.
- **Liste sütunları pencereye sığar** (yatay kaydırma yok): `KolonEkle`'deki genişlik sabit değil, sütunun PAYIDIR; daralınca
  orantılı küçülür, metin "…" ile kısalır. Rozet sütunu kendi payından dar olmaz. Başlıkları kısa tut, birimi biçime yaz (ör. `"0.0 'GB'"`).
- **Analiz:** `Analiz/` klasörü. `DatasetAnalyzer.Analiz` (Template Method) → soyut `OrnekleriOku`, sanal `GorevTuruTahminEt`.
  Biçim hatası `AnalizException` (Türkçe, satır numaralı). Servis `VeriSetiServisi.AnalizEtAsync` analizciyi `AnalyzerFactory`'den alır.
- **Vurgu rengi:** `TemaRenkleri.Vurgu` gerçek RGB döndürür (temadan "Primary"). `DXSkinColors.FillColors.Primary` sembolik renktir
  (RGB 0,0,0); HTML metni / GDI çiziminde KULLANMA.
- **Test düzeneği notu:** `await` sonrası mesaj kutusu test etmek için formu `Application.Run` içinde çalıştır; `DoEvents` döngüsünde
  WinForms senkronizasyon bağlamı olmadığından devam başka iş parçacığına düşer (DevExpress yerelleştirmesi iş parçacığına bağlıdır, "OK" görünür).
- **Yeni kayıt engeli:** `CrudView<T>.YeniKayitEngeli` null değilse form açılmaz, uyarı gösterilir (ör. proje yokken veri seti).
- **Menü yetkisi:** `MenuOgesi.YalnizcaYonetici = true` olan öğeler yönetici olmayanlara hiç gösterilmez.
- **Eğitim simülasyonu:** `Egitim/` klasörü. `EgitimSimulatoru` saf/deterministik (tohum = iş Id), `EgitimPlani` girdisi;
  `EgitimYoneticisi` (singleton) arka planda çalıştırır, `Ilerledi`/`DurumDegisti` olayları ARKA PLAN iş parçacığından gelir
  (abone `BeginInvoke` + kapanırken abonelikten çık). Durum geçişleri her zaman `EgitimServisi` → `TrainingJob` üzerinden.
  Loss geçmişi `TrainingJob.KayipGecmisi` ("epoch;loss|..."). Açılışta `YarimKalanlariSifirlaAsync`.
- **Colab dışa aktarma:** `DisaAktarim/`. Soyut `DisaAktarici` → JSON/YAML/Notebook/BENIOKU; hepsi `EgitimYapilandirmasi`'ndan
  (tek kaynak) üretir, diske yazmaz. `ColabDisaAktarmaServisi` DI'dan `IEnumerable<DisaAktarici>` alır. Yeni biçim = alt sınıf +
  DI satırı. Notebook ayarları gömer; Python hücreleri `const` ham metin (CRLF → `\n`'e çevrilir).
- **Klasör seçme:** Windows'un standart `FolderBrowserDialog`'u kullanılır (DevExpress `XtraFolderBrowserDialog` yeniden
  adlandırılan yeni klasörde eski yolu döndürüyordu). Testte pencere başlığından bulunur ve WM_CLOSE (İptal) ile kapatılır.
- **Test veritabanları** yalnızca scratchpad'e yazılır (`Path.GetTempPath()` kökü DEĞİL). Düzenek derlenemezse eski exe'yi ÇALIŞTIRMA.
- **Test uyarısı:** klasör/dosya seçme penceresini testte ONAYLAMA: scratchpad yolu açılamazsa pencere Masaüstü'ne düşer ve
  kullanıcının gerçek klasörüne yazılır (OneDrive boş klasörleri kilitler, silinemez). Servisi doğrudan test klasörüyle çağır.
- **LayoutControl başlığı:** DevExpress bazı kontrollerde (ilerleme çubuğu, grafik, onay kutusu) başlığı kendiliğinden gizler,
  boş başlıkta "Item" yazabilir → `TextVisible`'ı açıkça ver (`Basliksiz()`).
- **Ana sayfa:** `AnaSayfaServisi` diğer servislerin `ListeleAsync`'ini kullanır (yetki tek yerde); son işlemler tarih
  alanlarından türetilir (günlük tablosu yok). Ekranlar arası geçiş `IEkranGezgini` (`FindForm() as IEkranGezgini`).
  `OzetKarti` kendi çizilir; `KartIzgarasi` içine konan kontrollere `Dock = Fill` ver. Grafik diyagramı ayarları `EndInit` SONRASI.
  Ana sayfa DUYARLI yerleşimdir (`AnaSayfaView.Yerlesim`): kartlar 4 / 2x2 / 1, grafikler 3 / 2+1 / 1 sütun, en küçük boyutlar
  sabit; sığmazsa `XtraScrollableControl` dikey kayar. Yeni ekran/pencere testini küçük, orta ve tam ekranda yap.
- **Gezinme geçmişi:** `GezinmeGecmisi<T>` (iki yığın) + `AccordionShellForm.Gezinme.cs` (partial): şeritte Geri/İleri,
  Alt+Sol/Sağ, fare yan tuşları ve touchpad yatay kaydırma (`IMessageFilter`), WM_APPCOMMAND. Ana pencerenin en küçük boyutu orada.
- **Raporlar:** `Raporlar/`. Soyut `Rapor` (Template Method `Olustur`: filtrele → satır → özet) → generic `Rapor<TSatir>` → 4 rapor.
  Rapor arayüz bilmez: sütunları `RaporKolonu` (alan, başlık, pay, biçim, alt toplam, rozet türü) ile TANIMLAR; `RaporlarView` tabloyu
  bu tanımdan kurar. Yeni rapor = alt sınıf + `ServisKayitlari`'nda bir satır. Veri `RaporServisi.KaynakGetirAsync` (diğer servislerin
  `ListeleAsync`'i → yetki tek yerde). `RaporFiltresi` kurucuda doğrular (bitiş < başlangıç → `DogrulamaException`). PDF/Excel/yazdırma
  `TabloAktarici` (ekrandaki tabloyu aktarır; listelerin Excel/PDF'e Aktar'ı da bunu kullanır). Rapor sütunları EN KÜÇÜK ana pencereye (rapor alanı ~730 mantıksal px) sığmalı:
  sütun başlığın tamamından ve biçimli örnek değerden dar olmaz; sığmıyorsa sütunları birleştir/azalt (başlık sarma KULLANMA, "E…" yapıyor).
  DevExpress `SummaryItemType.Average` boş hücreyi 0 sayar → ortalama `Custom` ile hesaplanır. `DateEdit` boş başlamaz: `EditValue = null` ver.
- **Kabuk (9a):** `AccordionShellForm.Kabuk.cs` (partial). Üst çubukta solda Geri/İleri (yalnızca ok), sağda avatar menüsü
  (Şifremi Değiştir / Çıkış Yap); altta `RibbonStatusBar` (yapay zekâ durumu + Yeniden Dene, veritabanı, sürüm); sol menü
  `NavigationControl` olarak pencerenin tepesine uzanır, daraltılınca öğeler grupsuz simge listesi olur (`MenuElemanlariniKur(duz)`).
  Menü öğesi aramak için `navigationAccordion.GetElements()` kullan (gruplu/düz iki hâli de kapsar).
  Menü görünümü `AccordionShellForm.Menu.cs`: öğeler `CustomDrawElement` ile KENDİMİZ çizilir (lacivert zemin, beyaz simge,
  seçili = yuvarlak vurgu zemin + kalın). Açık genişlik `MenuGenisligi` (240 mantıksal); DevExpress açarken genişliği yeniden
  ölçekliyordu, `StateChanged`'de sabitlenir. Daraltılmış menü ipucu `MenuIpucu` (ToolTipController + CalcHitInfo).
  Üst çubuğun ortası açık ekranın adı (`BasligiGuncelle`): ÖNCE `ApplicationCaption`, SONRA `Text` (şerit form metnini ezer).
- **Grafik tuzakları:** grafik metinleri (TotalLabel vb.) HTML biçimini DESTEKLEMEZ (etiketler düz yazı çıkar). Halkanın ortasındaki
  "Toplam" + sayı `AnaSayfaView.MerkezYazisiniCiz` ile `CustomPaint`'te çizilir; halkanın yeri isabet testiyle ölçülür ve bunun için
  `RuntimeHitTesting = true` ŞART (yoksa `CalcHitInfo` hiçbir şey bulmaz). Açıklama işareti `CustomDrawSeriesPoint` ile yuvarlak.
- **Ekran eylemleri:** eylem düğmeleri ekranda DEĞİL, yalnızca şeritte. Ekran `IEkranEylemleri` uygular ve `EkranEylemi` listesi
  verir (başlık, simge, grup, ipucu, `Etkin`/`Gorunur` → `Degisti` olayı); kabuk ekran değişince şeridi bu listeden kurar, eylemi
  olmayan ekranda (Ana Sayfa) şerit gizlenir. CRUD ekranında ek eylem = `Liste.EkEylemEkle(...)`; Excel/PDF'e Aktar `CrudView`
  tarafından otomatik eklenir. Ekranda kalanlar: arama kutusu, rapor filtreleri, eğitim ekranının Başlat/Durdur'u, formların
  Kaydet/Vazgeç'i. `CrudView` kurucusu `OturumBilgisi` de alır (alt sınıflar `Oturum` özelliğini kullanır).
  `ListeKontrolu.UstBolumEkle(kontrol, tablonunUstune)`.
- **Logo:** `Views/Ortak/Logo.cs` (`Logo.Svg`, `Logo.Beyaz`, `Logo.Resim(px)`, `Logo.Simge`, `UygulamaAdi`); SVG'ler ve
  `uygulama.ico` gömülü kaynak (`Resources/Images/`). `uygulama.ico` logodan üretildi (16-256 px, PNG katmanlı) ve csproj'da
  `ApplicationIcon`; logo değişirse .ico yeniden üretilmeli. Görev çubuğunda görünen formlar `Icon = Logo.Simge` verir.
- **Giriş ekranı (9b):** `GirisForm` iki parçalı: solda `GirisVitrini` (kendi çizilir; vurgu renginde eğimli zemin, beyaz logo,
  ad, slogan, 3 özellik; gereken yüksekliği `EnAzYukseklik(genislik)` ile verir), sağda LayoutControl. Boyut
  `FormBoyutlandirma.Uygula(form, yerlesim, genislik, ekGenislik, enAzYukseklik)`; form dikeyde EmptySpaceItem'larla ortalanır. DevExpress SVG çizicisi `<text>` öğesini çizmez (avatar GDI+ ile çizilir).
- **9d görüntü eklemeleri (şema/mantık DEĞİŞMEZ):** analiz penceresinde ilk 5 örnek (`DatasetAnalyzer.Onizle` → `VeriSetiServisi.OnizlemeGetirAsync`,
  arka planda okunur, dosya yoksa tabloda Türkçe mesaj); öneri kartında ⓘ ipuçları (`LoraAciklamalari`, `KartOlustur(..., ipucu)` → SuperToolTip)
  ve tahmini eğitim süresi (`OneriMotoru/EgitimSuresiTahmini`: 6·N·token / GPU TFLOPS; kaba tahmin olduğu yazar); eğitim ekranında simüle
  doğrulama kaybı (`Egitim/DogrulamaKaybi`: eğitim kaybından türetilir, kaydedilmez; az veride ezberleme ile yükselir).
- **Test düzeneği kuralı:** exe'yi YALNIZCA derleme çıkış kodu 0 ise çalıştır (komutları zincirleme). Ekran görüntüsünü yalnızca formun
  kendisinden al (`DrawToBitmap` / form alanı); fare imlecini OYNATMA, ipucunu `ToolTipController.ShowHint` ile göster.
- **Katmanlar:** ekran → servis (iş kuralları, ör. `KullaniciServisi`) → repository → veritabanı. İş kuralı ihlali `IsKuraliException`.

## Geliştirme planı (her adım ayrı commit)
1. Şablon temizliği, Türkçe kabuk ve menü ✅
2. Domain + EF Core/SQLite + Qwen kataloğu seed ✅
3. Generic repository katmanı ✅
4. CRUD ekranları + giriş ekranı: 4a giriş ✅, 4b ortak altyapı ✅, 4c Kullanıcılar ✅, 4d Model Kataloğu ✅, 4e Projeler ✅
5. Veri setleri + DatasetAnalyzer hiyerarşisi + AnalyzerFactory: 5a Veri Setleri ekranı + `ornek-veriler/` ✅, 5b analizciler ✅
6. IModelRecommender (Strategy) + Öneriler ekranı + Ollama bağlantısı (WSL2, `qwen2.5:3b`): 6a kural tabanlı + Öneriler ekranı ✅, 6b LlmRecommender + Ollama ✅
7. TrainingJob durum makinesi + simülatör + Colab dışa aktarma: 7a Eğitim İşleri ekranı + durum makinesi ✅, 7b simülatör + canlı eğitim ekranı (ilerleme, loss grafiği) ✅, 7c Colab dışa aktarma (JSON/YAML + notebook) ✅
8. Ana sayfa ve raporlar: 8a Ana Sayfa (özet kartları, grafikler, son işlemler) ✅, 8b Raporlar ✅
9. Arayüz cilalama: 9a kabuk (üst çubuk, ekran eylemleri şeritte, durum çubuğu, daraltılabilir menü, logo, lacivert menü, gölgeli kartlar) ✅, 9b uygulama simgesi + iki parçalı giriş ekranı ✅,
   9c ana sayfa akıcılığı + listelerde kesik başlıklar ✅, 9d analiz önizlemesi, LoRA ipuçları, süre tahmini, doğrulama kaybı ✅
10. Birim testleri (xUnit)
11. UML, README, son düzenlemeler

## Çalışma kuralları
- **Dosya sistemi sınırı (KESİN):** Proje klasörü (`D:\dev\YMH219-ModelEgitimAsistani`) ve kendi geçici test klasörlerin
  (scratchpad) DIŞINDA hiçbir yere dosya yazma, silme ya da taşıma. Kullanıcı klasörlerine (Belgeler, Masaüstü, OneDrive,
  İndirilenler) **asla dokunma** — testte uygulamanın dosya/klasör pencerelerini onaylamak da buna dahil. Proje dışında bir şey
  yapman gerekirse **önce kullanıcıya sor**.
- **Önce onay al:** yazılım/paket kurma, sistem ayarlarını değiştirme, git geçmişini yeniden yazma (amend, rebase, force-push).
- Her anlamlı adımdan sonra küçük bir git commit at; **her adımın sonunda push yap** (GitHub, public repo).
- Commit mesajları Türkçe; **Co-Authored-By satırı EKLEME.**
- Kod yazmaya, plan kullanıcı tarafından onaylandıktan sonra başla.
- Kullanıcı kodu sınavda/savunmada açıklayacak: her adımın sonunda ne yapıldığını ve hangi OOP
  kavramının kullanıldığını kısaca Türkçe özetle. Kodda Türkçe, öğretici XML yorumları kullan.
