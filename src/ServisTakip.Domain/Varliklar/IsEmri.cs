using ServisTakip.Domain.Durumlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Bir cihazın onarım sürecini baştan sona izleyen kayıt (docs/veri-modeli.md §3).
/// Durum geçişi ve durum geçmişi bu sınıf üzerinden yapılır; dışarıdan alan atanamaz.
/// </summary>
public sealed class IsEmri
{
    private readonly List<IsEmriDurumGecmisi> _durumGecmisi = [];
    private readonly List<KapanisKilidiMudahalesi> _kilitMudahaleleri = [];

    private IsEmri()
    {
    }

    public int Id { get; private set; }

    public string IsEmriNo { get; private set; } = null!;

    public int CihazId { get; private set; }

    public int? TeknisyenId { get; private set; }

    public int OlusturanId { get; private set; }

    public IsEmriDurumu Durum { get; private set; }

    public IsEmriSonucu? Sonuc { get; private set; }

    public DateTime AcilisTarihi { get; private set; }

    public DateTime? TeslimTarihi { get; private set; }

    public string ArizaSikayeti { get; private set; } = null!;

    public string? Aksesuarlar { get; private set; }

    public string? OnDurum { get; private set; }

    public bool KilitHesapOnayi { get; private set; }

    public bool VeriKaybiOnayi { get; private set; }

    public string? ArizaTespiti { get; private set; }

    public decimal? TahminiUcret { get; private set; }

    public decimal MuayeneUcreti { get; private set; }

    public bool MuayeneUcretiAlinir { get; private set; }

    public int? OncekiIsEmriId { get; private set; }

    public int? OnayliKategoriId { get; private set; }

    public int? AiOnerilenKategoriId { get; private set; }

    public AiSonucDurumu AiSonucDurumu { get; private set; }

    /// <summary>Eşzamanlılık belirteci (PostgreSQL xmin); EF Core yönetir.</summary>
    public uint Surum { get; private set; }

    public IReadOnlyList<IsEmriDurumGecmisi> DurumGecmisi => _durumGecmisi.AsReadOnly();

    /// <summary>Yöneticinin kapanış kilidini aşarak yaptığı değişikliklerin denetim kayıtları (B2).</summary>
    public IReadOnlyList<KapanisKilidiMudahalesi> KilitMudahaleleri => _kilitMudahaleleri.AsReadOnly();

    /// <summary>
    /// Yeni iş emri açar: durum Beklemede, ilk geçmiş satırı (eski durum boş) aynı anda oluşur.
    /// <paramref name="isEmriNo"/> sequence'den servis katmanında alınıp verilir.
    /// </summary>
    public static IsEmri Ac(
        string isEmriNo,
        int cihazId,
        int olusturanId,
        string arizaSikayeti,
        bool kilitHesapOnayi,
        bool veriKaybiOnayi,
        decimal muayeneUcreti,
        bool muayeneUcretiAlinir,
        DateTime acilisTarihi,
        string? aksesuarlar = null,
        string? onDurum = null,
        int? oncekiIsEmriId = null)
    {
        var isEmri = new IsEmri
        {
            IsEmriNo = Guard.DoluMetin(isEmriNo, "İş emri numarası", AlanSinirlari.IsEmriNo),
            CihazId = cihazId,
            OlusturanId = olusturanId,
            ArizaSikayeti = Guard.DoluMetin(arizaSikayeti, "Arıza şikayeti", AlanSinirlari.ArizaSikayeti),
            KilitHesapOnayi = kilitHesapOnayi,
            VeriKaybiOnayi = veriKaybiOnayi,
            MuayeneUcreti = Guard.Para(muayeneUcreti, "Muayene ücreti"),
            MuayeneUcretiAlinir = muayeneUcretiAlinir,
            AcilisTarihi = Guard.Utc(acilisTarihi, nameof(acilisTarihi)),
            Aksesuarlar = Guard.IsteBagliMetin(aksesuarlar, "Aksesuarlar", AlanSinirlari.Aksesuarlar),
            OnDurum = Guard.IsteBagliMetin(onDurum, "Ön durum", AlanSinirlari.OnDurum),
            OncekiIsEmriId = oncekiIsEmriId,
            Durum = IsEmriDurumu.Beklemede,
            AiSonucDurumu = AiSonucDurumu.Cagrilmadi,
        };

        isEmri._durumGecmisi.Add(new IsEmriDurumGecmisi(
            eskiDurum: null,
            yeniDurum: IsEmriDurumu.Beklemede,
            kullaniciId: olusturanId,
            tarih: acilisTarihi,
            yoneticiMudahalesi: false,
            neden: null));

        return isEmri;
    }

    public void TeknisyenAta(int teknisyenId)
    {
        SaltOkunurKontrolu();
        TeknisyenId = teknisyenId;
    }

    /// <summary>
    /// Tespit ve tahmini ücreti girer. Tespit, iş emri incelemeye alındıktan (İncelemede ve sonrası) girilebilir;
    /// Beklemede'de girilemez. İptal, Onarılamadı ve Teslim Edildi'de ücret düzenlenemez (B2);
    /// yalnızca Yönetici <paramref name="yapan"/> ile, neden girerek değiştirebilir.
    /// </summary>
    public void ArizaTespitiGir(string arizaTespiti, decimal? tahminiUcret, IslemYapan? yapan = null)
    {
        var tespit = Guard.DoluMetin(arizaTespiti, "Arıza tespiti", AlanSinirlari.ArizaTespiti);
        if (tahminiUcret is { } ucret)
        {
            Guard.Para(ucret, "Tahmini ücret");
        }

        if (Durum == IsEmriDurumu.Beklemede)
        {
            throw new DomainKuraliException("Arıza tespiti, iş emri incelemeye alındıktan sonra girilebilir.");
        }

        KapanisKilidiniUygula("Tahmini ücret ve tespit değiştirildi", yapan);

        ArizaTespiti = tespit;
        TahminiUcret = tahminiUcret;
    }

    /// <summary>AI sonucunu kaydeder. Yalnızca <see cref="AiSonucDurumu.Onerildi"/> durumunda kategori dolu olur.</summary>
    public void AiSonucuKaydet(AiSonucDurumu durum, int? onerilenKategoriId)
    {
        SaltOkunurKontrolu();
        var onerildi = durum == AiSonucDurumu.Onerildi;
        if (onerildi != onerilenKategoriId.HasValue)
        {
            throw new DomainKuraliException(onerildi
                ? "Öneri varsa kategori belirtilmelidir."
                : "Öneri yoksa kategori belirtilemez.");
        }

        AiSonucDurumu = durum;
        AiOnerilenKategoriId = onerilenKategoriId;
    }

    public void OnayliKategoriBelirle(int kategoriId)
    {
        SaltOkunurKontrolu();
        OnayliKategoriId = kategoriId;
    }

    /// <summary>
    /// Durumu değiştirir ve geçmişe yazar. Geçiş kuralları <see cref="IsEmriDurum"/> sınıflarındadır.
    /// Teknisyen yalnızca kendine atanan iş emrinde geçiş yapabilir (D5). Yönetici tanımsız bir
    /// geçişi neden girerek yapabilir (D3). Hata durumunda iş emri değişmez.
    /// <para>
    /// <paramref name="bakiye"/> Teslim Edildi'ye geçişte zorunludur (D4): sıfırdan farklıysa yalnızca
    /// Yönetici, neden girerek teslim edebilir. Bakiye <c>Ucretlendirme</c> ile hesaplanıp verilir.
    /// </para>
    /// <para>
    /// <paramref name="muayene"/> yalnızca İptal ya da Onarılamadı'ya geçerken verilebilir (O2); geçişle
    /// aynı işlemde uygulanır.
    /// </para>
    /// </summary>
    public void DurumDegistir(
        IsEmriDurumu hedef,
        Rol rol,
        int kullaniciId,
        DateTime simdi,
        string? yoneticiNedeni = null,
        IsEmriSonucu? sonuc = null,
        decimal? bakiye = null,
        MuayeneDegisikligi? muayene = null)
    {
        Guard.Utc(simdi, nameof(simdi));
        var eski = Durum;
        var mudahale = GecisiDegerlendir(hedef, rol, kullaniciId, yoneticiNedeni);
        mudahale |= TeslimBakiyeKurali(hedef, rol, yoneticiNedeni, bakiye);
        OnayBekliyorTespitKurali(hedef, mudahale);
        MuayeneDegisikligiKontrolu(hedef, muayene);

        var yeniSonuc = Sonuc;
        var yeniTeslimTarihi = TeslimTarihi;
        if (hedef == IsEmriDurumu.TeslimEdildi)
        {
            yeniSonuc = TeslimSonucunuBelirle(eski, sonuc);
            yeniTeslimTarihi = simdi;
        }
        else if (eski == IsEmriDurumu.TeslimEdildi)
        {
            yeniSonuc = null;
            yeniTeslimTarihi = null;
        }

        var gecmis = new IsEmriDurumGecmisi(eski, hedef, kullaniciId, simdi, mudahale, mudahale ? yoneticiNedeni : null);

        Durum = hedef;
        Sonuc = yeniSonuc;
        TeslimTarihi = yeniTeslimTarihi;
        _durumGecmisi.Add(gecmis);

        if (muayene is not null)
        {
            MuayeneUcreti = muayene.Ucret;
            MuayeneUcretiAlinir = muayene.Alinir;
        }
    }

    /// <summary>
    /// Teklif (Onay Bekliyor), arıza tespiti ve tahmini ücret olmadan verilemez (I3). Tanımsız geçişi neden girerek
    /// yapan Yönetici (müdahale) bu şarttan muaftır; tanımlı geçişi yapan Yönetici muaf değildir.
    /// </summary>
    private void OnayBekliyorTespitKurali(IsEmriDurumu hedef, bool mudahale)
    {
        if (hedef != IsEmriDurumu.OnayBekliyor || mudahale)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ArizaTespiti) || TahminiUcret is null)
        {
            throw new DomainKuraliException("Onay Bekliyor'a geçmeden önce arıza tespiti ve tahmini ücret girilmelidir.");
        }
    }

    private static void MuayeneDegisikligiKontrolu(IsEmriDurumu hedef, MuayeneDegisikligi? muayene)
    {
        if (muayene is null)
        {
            return;
        }

        if (hedef is not (IsEmriDurumu.Iptal or IsEmriDurumu.Onarilamadi))
        {
            throw new DomainKuraliException("Muayene ücreti yalnızca İptal ya da Onarılamadı'ya geçerken değiştirilebilir.");
        }

        Guard.Para(muayene.Ucret, "Muayene ücreti");
    }

    /// <returns>Geçiş yönetici müdahalesi ise true.</returns>
    private bool GecisiDegerlendir(IsEmriDurumu hedef, Rol rol, int kullaniciId, string? yoneticiNedeni)
    {
        var karar = IsEmriDurum.Olustur(Durum).Karar(hedef, rol);
        switch (karar)
        {
            case GecisKarari.Izinli:
                if (rol == Rol.Teknisyen && TeknisyenId != kullaniciId)
                {
                    throw new DomainKuraliException("Teknisyen yalnızca kendisine atanan iş emrinde durum değiştirebilir.");
                }

                return false;

            case GecisKarari.YoneticiMudahalesiGerekli:
                if (string.IsNullOrWhiteSpace(yoneticiNedeni))
                {
                    throw new DomainKuraliException("Bu geçiş tanımlı değil; yönetici müdahalesi için neden girilmelidir.");
                }

                return true;

            case GecisKarari.RolYetkisiYok:
                throw new DomainKuraliException($"{rol} rolü {Durum} durumundan {hedef} durumuna geçiş yapamaz.");

            default:
                throw new DomainKuraliException($"{Durum} durumundan {hedef} durumuna geçiş yapılamaz.");
        }
    }

    /// <returns>Bakiyeli teslim yönetici müdahalesi sayılır; true döner.</returns>
    private static bool TeslimBakiyeKurali(IsEmriDurumu hedef, Rol rol, string? yoneticiNedeni, decimal? bakiye)
    {
        if (hedef != IsEmriDurumu.TeslimEdildi)
        {
            return false;
        }

        if (bakiye is not { } kalan)
        {
            throw new DomainKuraliException("Teslim için güncel bakiye bilgisi gerekir.");
        }

        if (kalan == 0m)
        {
            return false;
        }

        if (rol != Rol.Yonetici)
        {
            throw new DomainKuraliException("Kalan bakiye ödenmeden teslim edilemez. Önce Ödemeler sekmesinden kalan tutarı tahsil edin.");
        }

        if (string.IsNullOrWhiteSpace(yoneticiNedeni))
        {
            throw new DomainKuraliException("Bakiyeli teslim için yönetici müdahalesi nedeni girilmelidir.");
        }

        return true;
    }

    /// <summary>
    /// Kapanış kilidini (B2) denetler: İptal, Onarılamadı ve Teslim Edildi'de parça, hizmet ve ücret
    /// düzenlenemez. Yönetici, neden girerek kilidi aşabilir; bu durumda denetim kaydı eklenir.
    /// Kilit yoksa hiçbir şey yapmaz ve kayıt eklemez. Çağıran, kendi doğrulamalarını bundan önce yapmalıdır:
    /// kayıt yalnızca işlem gerçekten uygulanacaksa eklenmelidir. Ödeme bu kilide takılmaz.
    /// </summary>
    /// <param name="islem">Denetim kaydına yazılan kısa açıklama (örn. "Parça eklendi").</param>
    public void KapanisKilidiniUygula(string islem, IslemYapan? yapan = null)
    {
        if (!IsEmriDurum.Olustur(Durum).KapanisKilidiVarMi)
        {
            return;
        }

        if (yapan is null || yapan.Rol != Rol.Yonetici)
        {
            throw new DomainKuraliException(
                $"{Durum} durumundaki iş emri kilitlidir; yalnızca yönetici neden girerek değiştirebilir.");
        }

        if (string.IsNullOrWhiteSpace(yapan.KilitNedeni))
        {
            throw new DomainKuraliException("Kilitli iş emrini değiştirmek için neden girilmelidir.");
        }

        _kilitMudahaleleri.Add(new KapanisKilidiMudahalesi(yapan.KullaniciId, yapan.Zaman, islem, yapan.KilitNedeni));
    }

    /// <summary>
    /// Teslim Edildi'ye geçilirse iş emrine yazılacak sonucu, geçişi yapmadan önceden hesaplar (bakiye kontrolü, geçişin
    /// sonucundaki duruma göre yapılsın diye). Sonuç belirlenemiyorsa (sonuç verilmemiş) null döner; geçiş bu durumda
    /// zaten hata verir.
    /// </summary>
    public IsEmriSonucu? TeslimSonucunuOnizle(IsEmriSonucu? acikSonuc) => TeslimSonucuAdayi(Durum, acikSonuc);

    private static IsEmriSonucu TeslimSonucunuBelirle(IsEmriDurumu eski, IsEmriSonucu? acikSonuc) =>
        TeslimSonucuAdayi(eski, acikSonuc) ?? throw new DomainKuraliException(
            $"{eski} durumundan teslime geçişte sonuç (Onarıldı, Onarılamadı, İptal) belirtilmelidir.");

    private static IsEmriSonucu? TeslimSonucuAdayi(IsEmriDurumu eski, IsEmriSonucu? acikSonuc) =>
        eski switch
        {
            IsEmriDurumu.Hazir => IsEmriSonucu.Onarildi,
            IsEmriDurumu.Onarilamadi => IsEmriSonucu.Onarilamadi,
            IsEmriDurumu.Iptal => IsEmriSonucu.Iptal,
            _ => acikSonuc,
        };

    /// <summary>Teslim Edildi'deki iş emri salt okunurdur (B2).</summary>
    private void SaltOkunurKontrolu()
    {
        if (Durum == IsEmriDurumu.TeslimEdildi)
        {
            throw new DomainKuraliException("Teslim edilmiş iş emri değiştirilemez.");
        }
    }
}
