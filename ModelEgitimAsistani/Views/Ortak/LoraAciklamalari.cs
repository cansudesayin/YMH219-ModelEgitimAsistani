namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// LoRA ayarlarının, modeli bilmeyen birinin anlayacağı 1-2 cümlelik Türkçe açıklamaları (öneri kartındaki ⓘ ipuçları).
    /// Metinler TEK YERDE durur; başka bir ekran (ör. öneri düzenleme formu) da aynı açıklamaları kullanabilir.
    /// Yalnızca görüntü içindir; hiçbir hesaplamaya girmez.
    /// </summary>
    public static class LoraAciklamalari
    {
        public static readonly (string Baslik, string Metin) Rank =
            ("LoRA rank (r)",
             "Modele eklenen küçük \"ayar katmanlarının\" genişliği. Büyük rank daha çok şey öğrenebilir ama daha fazla bellek ister ve az veride ezberlemeye yol açabilir.");

        public static readonly (string Baslik, string Metin) Alpha =
            ("LoRA alpha (α)",
             "Öğrenilen ayarların modele ne kadar güçlü yansıyacağını belirleyen çarpan. Genellikle rank'in iki katı seçilir.");

        public static readonly (string Baslik, string Metin) OgrenmeOrani =
            ("Öğrenme oranı",
             "Model her adımda hatasını ne kadar büyük adımlarla düzeltir. Çok büyükse eğitim kararsızlaşır, çok küçükse öğrenme çok yavaş ilerler.");

        public static readonly (string Baslik, string Metin) Epoch =
            ("Epoch",
             "Modelin veri setinin tamamını baştan sona kaç kez göreceği. Fazla epoch, özellikle az veride, modelin örnekleri ezberlemesine yol açar.");

        public static readonly (string Baslik, string Metin) Batch =
            ("Batch × gradyan birikimi",
             "Model kendini güncellemeden önce kaç örneğe birlikte bakar. Bellek yetmezse küçük gruplar (batch) biriktirilerek aynı etki elde edilir: etkin batch = batch × birikim.");

        public static readonly (string Baslik, string Metin) DiziUzunlugu =
            ("Maksimum dizi uzunluğu",
             "Bir örnekten modelin okuyabileceği en fazla token (kelime parçası) sayısı. Daha uzun örnekler kesilir; değer büyüdükçe bellek ve süre artar.");

        public static readonly (string Baslik, string Metin) Dropout =
            ("Dropout",
             "Eğitim sırasında bağlantıların küçük bir kısmını rastgele kapatarak modelin ezberlemesini zorlaştırır. Örneğin 0,05: her adımda %5'i kapatılır.");
    }
}
