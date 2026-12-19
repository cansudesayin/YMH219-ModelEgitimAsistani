namespace ModelEgitimAsistani.Navigation
{
    /// <summary>
    /// Tarayıcıdaki gibi Geri / İleri gezinme geçmişi. İki yığın (stack) tutar:
    /// geri yığınında daha önce bakılan, ileri yığınında "geri" ile terk edilen öğeler durur.
    /// Yeni bir yere gidilince ileri yığını temizlenir (tarayıcı davranışı).
    /// <para>
    /// GENERIC sınıftır (<typeparamref name="T"/>): arayüzü bilmez, yalnızca "nerede olunduğunu" tutar;
    /// bu yüzden pencere açmadan birim testi yazılabilir. Kabuk (<see cref="AccordionShellForm"/>) bunu
    /// <see cref="MenuOgesi"/> ile kullanır. Alanlar dışarıdan değiştirilemez (kapsülleme); yalnızca
    /// <see cref="Git"/>, <see cref="Geri"/>, <see cref="Ileri"/> ile değişir.
    /// </para>
    /// </summary>
    public sealed class GezinmeGecmisi<T> where T : class
    {
        readonly Stack<T> _geri = new();
        readonly Stack<T> _ileri = new();

        /// <summary>En fazla bu kadar geri adım saklanır (bellek sınırsız büyümesin).</summary>
        public int Sinir { get; }

        public GezinmeGecmisi(int sinir = 50)
        {
            if (sinir < 1) throw new ArgumentOutOfRangeException(nameof(sinir), "Sınır en az 1 olmalı.");
            Sinir = sinir;
        }

        /// <summary>Şu an bulunulan öğe (henüz hiçbir yere gidilmediyse null).</summary>
        public T? Simdiki { get; private set; }

        public bool GeriGidilebilir => _geri.Count > 0;
        public bool IleriGidilebilir => _ileri.Count > 0;

        /// <summary>Geri ile gidilecek öğe (düğmenin ipucu için); yoksa null.</summary>
        public T? OncekiOge => _geri.TryPeek(out var o) ? o : null;

        /// <summary>İleri ile gidilecek öğe; yoksa null.</summary>
        public T? SonrakiOge => _ileri.TryPeek(out var o) ? o : null;

        /// <summary>Geçmiş değişince (düğmeleri etkinleştirmek / ipucunu güncellemek için).</summary>
        public event EventHandler? Degisti;

        /// <summary>Kullanıcı yeni bir yere gitti (menü, kart, çift tıklama). Aynı yere tekrar gitmek geçmişe eklenmez.</summary>
        public void Git(T oge)
        {
            ArgumentNullException.ThrowIfNull(oge);
            if (Equals(oge, Simdiki)) return;
            if (Simdiki is not null)
            {
                _geri.Push(Simdiki);
                SiniriUygula();
            }
            _ileri.Clear();
            Simdiki = oge;
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Bir önceki öğeye döner ve onu verir; geri gidilemiyorsa null.</summary>
        public T? Geri()
        {
            if (!_geri.TryPop(out var onceki)) return null;
            if (Simdiki is not null) _ileri.Push(Simdiki);
            Simdiki = onceki;
            Degisti?.Invoke(this, EventArgs.Empty);
            return onceki;
        }

        /// <summary>"Geri" ile terk edilen öğeye yeniden gider; ileri gidilemiyorsa null.</summary>
        public T? Ileri()
        {
            if (!_ileri.TryPop(out var sonraki)) return null;
            if (Simdiki is not null) _geri.Push(Simdiki);
            Simdiki = sonraki;
            Degisti?.Invoke(this, EventArgs.Empty);
            return sonraki;
        }

        /// <summary>Yığın sınırı aşılınca EN ESKİ öğe atılır (Stack en eskiye doğrudan erişemez; yeniden kurulur).</summary>
        void SiniriUygula()
        {
            if (_geri.Count <= Sinir) return;
            var yeniler = _geri.Take(Sinir).Reverse().ToList();   // Take: en yeniden eskiye
            _geri.Clear();
            foreach (var o in yeniler) _geri.Push(o);
        }
    }
}
