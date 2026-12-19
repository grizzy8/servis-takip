using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>Seçilebilir bir durum geçişi ve geçişin ekrandan istediği ek bilgiler.</summary>
/// <param name="NedenGerekli">Yönetici müdahalesi (tanımsız geçiş ya da bakiyeli teslim) için neden zorunlu.</param>
/// <param name="SonucGerekli">Teslim Edildi'ye, sonucun kendiliğinden belli olmadığı durumdan geçiş (Onarıldı/Onarılamadı/İptal seçilir).</param>
/// <param name="MuayeneDegisebilir">İptal/Onarılamadı'ya geçerken muayene ücreti ayarlanabilir (O2).</param>
public sealed record DurumGecisSecenegi(
    IsEmriDurumu Hedef, string Baslik, bool NedenGerekli, bool SonucGerekli, bool MuayeneDegisebilir);

public sealed record AtamaSecenegi(int TeknisyenId, string AdSoyad);

/// <summary>Ekranın o anki rol ve duruma göre sunduğu eylemler; yetki kararı presenter'dadır, görünüm yalnızca yansıtır.</summary>
/// <param name="AtanabilirTeknisyenler">null: atama yapılamaz (ekranda gizlenir).</param>
/// <param name="TespitDuzenlenebilir">Arıza tespiti ve tahmini ücret girilebilir mi.</param>
/// <param name="TespitKilitNedeniGerekli">Kapanmış iş emrinde yönetici değiştiriyor; neden zorunlu (B2).</param>
/// <param name="TespitIpucuGoster">Tespit alanı kapalıyken "düzenlenemez" ipucu gösterilsin mi; Resepsiyon'da gösterilmez (alan yalnızca okunur).</param>
public sealed record DetayEylemleri(
    IReadOnlyList<DurumGecisSecenegi> Gecisler,
    IReadOnlyList<AtamaSecenegi>? AtanabilirTeknisyenler,
    bool TespitDuzenlenebilir,
    bool TespitKilitNedeniGerekli,
    KalemEylemleri Kalem,
    AiEylemleri Ai,
    bool TespitIpucuGoster = true);

/// <summary>Parça, hizmet ve ödeme eylemleri (P3, P4, H2, O3).</summary>
/// <param name="Duzenlenebilir">Parça/hizmet eklenip kaldırılabilir (Teknisyen: kendi açık iş emri; Yönetici: her iş emri).</param>
/// <param name="KilitNedeniGerekli">Kapanmış iş emrini yönetici değiştiriyor; neden zorunlu (B2).</param>
/// <param name="OdemeEklenebilir">Yalnızca Resepsiyon ve Yönetici; kapanmış iş emrine de (iade için) eklenebilir.</param>
/// <param name="Parcalar">Yalnızca <paramref name="Duzenlenebilir"/> iken dolu: seçilebilir aktif parçalar.</param>
public sealed record KalemEylemleri(
    bool Duzenlenebilir,
    bool KilitNedeniGerekli,
    bool OdemeEklenebilir,
    IReadOnlyList<ParcaSecenegi> Parcalar,
    IReadOnlyList<HizmetSecenegi> Hizmetler);

/// <summary>AI önerisi ve kategori onayı (A2).</summary>
/// <param name="AiEtkin">Sağlayıcı yapılandırılmış mı; değilse öneri düğmesi kapalı, kategori elle seçilir (A5).</param>
/// <param name="Degistirilebilir">Öneri alınabilir ve kategori onaylanabilir (teslim edilmemiş; teknisyen için kendi iş emri).</param>
/// <param name="Kategoriler">Tüm kategoriler (pasifler işaretli; eski onayların adı görünsün). Seçenek olarak yalnızca aktifler sunulur.</param>
public sealed record AiEylemleri(bool AiEtkin, bool Degistirilebilir, IReadOnlyList<KategoriBilgisi> Kategoriler);

/// <summary>Durum geçmişinin ekranda gösterilecek hali (I5).</summary>
public sealed record GecmisSatiri(string Tarih, string Gecis, string Kullanici, string? Neden, bool YoneticiMudahalesi);
