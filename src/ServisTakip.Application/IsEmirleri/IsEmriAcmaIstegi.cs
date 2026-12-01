namespace ServisTakip.Application.IsEmirleri;

public sealed record IsEmriAcmaIstegi(
    int CihazId,
    string ArizaSikayeti,
    bool KilitHesapOnayi,
    bool VeriKaybiOnayi,
    decimal MuayeneUcreti,
    bool MuayeneUcretiAlinir,
    string? Aksesuarlar = null,
    string? OnDurum = null,
    int? OncekiIsEmriId = null);
