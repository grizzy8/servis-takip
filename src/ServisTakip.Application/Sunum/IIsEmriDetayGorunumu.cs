using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>İş emri detay penceresinin sözleşmesi. Windows Forms bilmez; sahtesiyle test edilir.</summary>
public interface IIsEmriDetayGorunumu
{
    string ArizaTespiti { get; }

    /// <summary>Boş bırakılmışsa null.</summary>
    decimal? TahminiUcret { get; }

    /// <summary>Yalnızca kapanmış iş emrinde yönetici tespiti değiştirirken doldurulur.</summary>
    string? KilitNedeni { get; }

    /// <summary>Kapanmış iş emrinde yönetici parça/hizmet değiştirirken doldurulur.</summary>
    string? KalemKilitNedeni { get; }

    /// <summary>Kullanıcının seçtiği geçiş (<see cref="DetayEylemleri.Gecisler"/> içinden); seçim yoksa null.</summary>
    DurumGecisSecenegi? SeciliGecis { get; }

    string? YoneticiNedeni { get; }

    IsEmriSonucu? TeslimSonucu { get; }

    /// <summary>İptal/Onarılamadı geçişinde muayene ücreti değişikliği; dokunulmadıysa null.</summary>
    MuayeneDegisikligi? Muayene { get; }

    bool Mesgul { set; }

    void DetayiGoster(IsEmriDetayi detay, DetayEylemleri eylemler, IReadOnlyList<GecmisSatiri> gecmis);

    void HataGoster(string mesaj);

    /// <summary>İşlem başarılı ama kullanıcının bilmesi gereken uyarılar var (örn. iptalde stoğa dönmeyen parça).</summary>
    void UyariGoster(IReadOnlyList<string> uyarilar);

    /// <summary>Bir işlem veriyi değiştirdi; açan ekranın listeyi yenilemesi gerekir.</summary>
    void DegisiklikYapildi();
}
