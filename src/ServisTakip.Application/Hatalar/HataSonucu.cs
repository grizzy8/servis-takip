namespace ServisTakip.Application.Hatalar;

/// <param name="KullaniciMesaji">Kullanıcıya gösterilebilir, iç ayrıntı içermeyen mesaj.</param>
/// <param name="GunlukDuzeyi">Hatanın günlüğe yazılma önemi; ayrıntı (yığın izi) günlüğe yazılır.</param>
public sealed record HataSonucu(string KullaniciMesaji, GunlukDuzeyi GunlukDuzeyi);
