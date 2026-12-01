namespace ServisTakip.Application.IsEmirleri;

/// <summary>İş emrindeki bir parça ya da hizmet satırının adı ve (anlık kopyalanmış) garanti süresi.</summary>
public sealed record GarantiKalemi(string Ad, int GarantiGun);
