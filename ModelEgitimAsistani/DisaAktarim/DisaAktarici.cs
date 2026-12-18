namespace ModelEgitimAsistani.DisaAktarim
{
    /// <summary>
    /// SOYUT dışa aktarıcı: bir <see cref="EgitimYapilandirmasi"/>'ndan tek bir dosyanın İÇERİĞİNİ üretir.
    ///
    /// POLİMORFİZM: <see cref="Services.ColabDisaAktarmaServisi"/> hangi alt sınıfların olduğunu bilmez; DI'dan gelen
    /// <c>IEnumerable&lt;DisaAktarici&gt;</c> listesini dolaşıp her birine <see cref="Olustur"/> der. Yeni bir biçim
    /// (ör. TOML) eklemek = yeni alt sınıf + DI'a bir satır; servis değişmez (Açık/Kapalı ilkesi).
    ///
    /// Alt sınıflar: <see cref="JsonDisaAktarici"/>, <see cref="YamlDisaAktarici"/>, <see cref="NotebookDisaAktarici"/>,
    /// <see cref="BeniokuDisaAktarici"/>.
    /// </summary>
    public abstract class DisaAktarici
    {
        /// <summary>Klasörde oluşturulacak dosyanın adı (ör. "egitim_yapilandirmasi.json").</summary>
        public abstract string DosyaAdi { get; }

        /// <summary>Sonuç mesajında dosyanın yanında görünen kısa Türkçe açıklama.</summary>
        public abstract string Aciklama { get; }

        /// <summary>Dosyanın içeriği (metin). Dosyaya yazmayı servis yapar; aktarıcılar diske dokunmaz (test edilebilir).</summary>
        public abstract string Olustur(EgitimYapilandirmasi yapilandirma);
    }
}
