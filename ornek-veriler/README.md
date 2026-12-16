# Örnek veri setleri

Uygulamayı denemek ve demoda göstermek için hazırlanmış küçük, Türkçe veri setleri.
**Veri Setleri** ekranında "Yeni" → "..." düğmesiyle bu dosyalardan birini seçin.
Tüm içerik bu proje için yazılmıştır (kurgusaldır; gerçek şirket/kişi bilgisi içermez).

| Dosya | Biçim | İçerik | Beklenen görev |
|---|---|---|---|
| `musteri-destek-sss.csv` | CSV (`soru,cevap`) | Bir e-ticaret sitesinin 45 sık sorulan soru–cevap çifti | Soru-Cevap |
| `urun-yorumlari-duygu.json` | JSON dizi (`metin`, `etiket`) | 60 ürün yorumu; etiketler `olumlu` / `olumsuz` / `nötr` (her birinden 20) | Sınıflandırma |
| `nasreddin-hoca-fikralari.txt` | Düz metin | 12 Nasreddin Hoca fıkrası (kendi cümlelerimizle); fıkralar boş satırla ayrılır | Metin Üretimi |
| `hatali-ornek.json` | Bozuk JSON | Bilerek hatalı (kapanış parantezleri eksik) | Analizde Türkçe hata mesajını göstermek için |

Notlar
- Dosyalar UTF-8 kodlamalıdır.
- CSV dosyasında virgül veya tırnak içeren hücreler standart CSV kuralına göre çift tırnakla yazılmıştır.
