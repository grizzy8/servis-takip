namespace ServisTakip.Infrastructure.Persistence;

/// <summary>CHECK kısıtları için SQL parçaları. Sütun adları PostgreSQL'de tırnaklı (büyük/küçük harf duyarlı) kullanılır.</summary>
internal static class KisitSql
{
    /// <summary>Enum sütununun yalnızca tanımlı değerleri almasını sağlar (null geçer; zorunluluk sütun tanımındadır).</summary>
    public static string EnumIcinde<TEnum>(string sutun)
        where TEnum : struct, Enum
    {
        var degerler = string.Join(", ", Enum.GetNames<TEnum>().Select(ad => $"'{ad}'"));
        return $"\"{sutun}\" IN ({degerler})";
    }
}
