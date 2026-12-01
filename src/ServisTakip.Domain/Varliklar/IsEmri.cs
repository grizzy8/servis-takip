using ServisTakip.Domain.Durumlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Bir cihazın onarım sürecini baştan sona izleyen kayıt (05-veri-modeli.md §3).
/// Durum geçişi ve durum geçmişi bu sınıf üzerinden yapılır; dışarıdan alan atanamaz.
/// </summary>
public sealed class IsEmri
{
    private readonly List<IsEmriDurumGecmisi> _durumGecmisi = [];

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

    public IReadOnlyList<IsEmriDurumGecmisi> DurumGecmisi => _durumGecmisi;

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
            IsEmriNo = Guard.DoluMetin(isEmriNo, "İş emri numarası"),
            CihazId = cihazId,
            OlusturanId = olusturanId,
            ArizaSikayeti = Guard.DoluMetin(arizaSikayeti, "Arıza şikayeti"),
            KilitHesapOnayi = kilitHesapOnayi,
            VeriKaybiOnayi = veriKaybiOnayi,
            MuayeneUcreti = Guard.NegatifOlmayan(muayeneUcreti, "Muayene ücreti"),
            MuayeneUcretiAlinir = muayeneUcretiAlinir,
            AcilisTarihi = Guard.Utc(acilisTarihi, nameof(acilisTarihi)),
            Aksesuarlar = Guard.IsteBagliMetin(aksesuarlar),
            OnDurum = Guard.IsteBagliMetin(onDurum),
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

    public void ArizaTespitiGir(string arizaTespiti, decimal? tahminiUcret)
    {
        SaltOkunurKontrolu();
        var tespit = Guard.DoluMetin(arizaTespiti, "Arıza tespiti");
        if (tahminiUcret is { } ucret)
        {
            Guard.NegatifOlmayan(ucret, "Tahmini ücret");
        }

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
    /// </summary>
    public void DurumDegistir(
        IsEmriDurumu hedef,
        Rol rol,
        int kullaniciId,
        DateTime simdi,
        string? yoneticiNedeni = null,
        IsEmriSonucu? sonuc = null,
        decimal? bakiye = null)
    {
        Guard.Utc(simdi, nameof(simdi));
        var eski = Durum;
        var mudahale = GecisiDegerlendir(hedef, rol, kullaniciId, yoneticiNedeni);
        mudahale |= TeslimBakiyeKurali(hedef, rol, yoneticiNedeni, bakiye);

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
            throw new DomainKuraliException("Bakiye kapanmadan teslim edilemez; yalnızca yönetici neden girerek teslim edebilir.");
        }

        if (string.IsNullOrWhiteSpace(yoneticiNedeni))
        {
            throw new DomainKuraliException("Bakiyeli teslim için yönetici müdahalesi nedeni girilmelidir.");
        }

        return true;
    }

    /// <summary>
    /// Parça/hizmet ekleme, kaldırma ve ücret düzenleme için kapanış kilidini denetler (B2):
    /// İptal, Onarılamadı ve Teslim Edildi'de yapılamaz. Yönetici kilidi, durumu D3 ile geri
    /// açarak aşar. Ödeme bu kilide takılmaz.
    /// </summary>
    public void ParcaHizmetDegisikligiKontrolu()
    {
        if (IsEmriDurum.Olustur(Durum).KapanisKilidiVarMi)
        {
            throw new DomainKuraliException($"{Durum} durumundaki iş emrinde parça ve hizmet değiştirilemez.");
        }
    }

    private static IsEmriSonucu TeslimSonucunuBelirle(IsEmriDurumu eski, IsEmriSonucu? acikSonuc) =>
        eski switch
        {
            IsEmriDurumu.Hazir => IsEmriSonucu.Onarildi,
            IsEmriDurumu.Onarilamadi => IsEmriSonucu.Onarilamadi,
            IsEmriDurumu.Iptal => IsEmriSonucu.Iptal,
            _ => acikSonuc ?? throw new DomainKuraliException(
                $"{eski} durumundan teslime geçişte sonuç (Onarıldı, Onarılamadı, İptal) belirtilmelidir."),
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
