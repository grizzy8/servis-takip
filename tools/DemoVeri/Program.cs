// Demo veri yükleyici (geliştirici aracı, uygulamanın parçası değil).
//   dotnet run --project tools/DemoVeri -- [--db servis_takip_demo] [--parola <demo parolası>]
// Bağlantı dizesi ve ilk yönetici User Secrets'tan okunur; hiçbir sır yazdırılmaz. Tüm kişi, telefon ve IMEI'ler uydurmadır.
// Boş olmayan veritabanına yazmaz (müşteri varsa durur).
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.DemoVeri;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Tohum;

var dbAdi = Arguman("--db") ?? "servis_takip_demo";
var parola = Arguman("--parola") ?? Environment.GetEnvironmentVariable("DEMO_PAROLA") ?? ParolaUret();

var yapi = new ConfigurationBuilder().AddUserSecrets("b5cbe389-8e7f-4be4-b93c-9fafa1352c12").Build();
var baglanti = yapi[ServiceCollectionExtensions.BaglantiAnahtari];
if (string.IsNullOrWhiteSpace(baglanti))
{
    Console.Error.WriteLine("Bağlantı dizesi bulunamadı (User Secrets: ConnectionStrings:ServisTakip).");
    return 1;
}

var kb = new NpgsqlConnectionStringBuilder(baglanti) { Database = dbAdi };
var zaman = new AyarlanabilirZaman();
var servisler = new ServiceCollection()
    .AddLogging(l => l.SetMinimumLevel(LogLevel.Warning))
    .AddServisTakipVeriErisimi(kb.ConnectionString)
    .AddServisTakipServisleri()
    .AddSingleton(new TohumSecenekleri(yapi[TohumSecenekleri.KullaniciAdiAnahtari], yapi[TohumSecenekleri.ParolaAnahtari]))
    .Replace(ServiceDescriptor.Singleton<TimeProvider>(zaman))
    .BuildServiceProvider();

var fabrika = servisler.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
await using (var baglam = await fabrika.CreateDbContextAsync())
{
    await baglam.Database.MigrateAsync();
    if (await baglam.Musteriler.AnyAsync())
    {
        Console.Error.WriteLine($"'{dbAdi}' boş değil (müşteri kaydı var); demo verisi yazılmadı.");
        return 2;
    }
}

var sonuc = await servisler.GetRequiredService<VeriTohumlayici>().TohumlaAsync(servisler.GetRequiredService<TohumSecenekleri>());
Console.WriteLine($"Başlangıç verisi: {sonuc}");

Kullanici yonetici;
await using (var baglam = await fabrika.CreateDbContextAsync())
{
    yonetici = await baglam.Kullanicilar.FirstOrDefaultAsync(k => k.Rol == Rol.Yonetici)
        ?? throw new InvalidOperationException("Yönetici yok: User Secrets'a Seed:YoneticiKullaniciAdi ve Seed:YoneticiParola ekleyin.");
}

var yon = new Oturum(yonetici.Id, yonetici.KullaniciAdi, yonetici.AdSoyad, Rol.Yonetici);
await new DemoSenaryosu(servisler, zaman, yon, parola).CalistirAsync();
return 0;

string? Arguman(string ad)
{
    var i = Array.IndexOf(args, ad);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string ParolaUret()
{
    const string harfler = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKMNPQRSTUVWXYZ23456789";
    return new string(Enumerable.Range(0, 14).Select(_ => harfler[RandomNumberGenerator.GetInt32(harfler.Length)]).ToArray());
}
