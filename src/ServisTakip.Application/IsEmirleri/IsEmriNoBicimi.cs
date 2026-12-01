using ServisTakip.Domain;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>İş emri numarası: <c>{Türkiye yılı}-{sıra, en az 6 hane}</c> (I1). Sıra sayacı yıl başında sıfırlanmaz.</summary>
public static class IsEmriNoBicimi
{
    public static string Olustur(DateTime acilisUtc, long sira)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(sira, 0);
        return $"{TurkiyeZamani.Yil(acilisUtc)}-{sira:D6}";
    }
}
