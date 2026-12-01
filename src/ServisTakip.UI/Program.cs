using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using WinForms = System.Windows.Forms.Application;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Tohum;
using ServisTakip.Infrastructure.Yonetim;

namespace ServisTakip.UI;

internal static class Program
{
    private const int SaklananGunlukDosyaSayisi = 14;

    [STAThread]
    private static void Main(string[] args)
    {
        Log.Logger = GunlukOlustur();
        try
        {
            ApplicationConfiguration.Initialize();
            GenelYakalayicilariKur();

            IHost host;
            try
            {
                host = KonakOlustur(args);
            }
            catch (InvalidOperationException hata)
            {
                // Yapılandırma eksikse (örn. bağlantı dizesi yok) uygulama sade bir mesajla durur.
                Log.Error(hata, "Uygulama yapılandırması eksik");
                MessageBox.Show(hata.Message, "Yapılandırma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (host)
            {
                try
                {
                    var tohumSonucu = host.Services.GetRequiredService<VeriTohumlayici>()
                        .TohumlaAsync(host.Services.GetRequiredService<TohumSecenekleri>()).GetAwaiter().GetResult();
                    TohumSonucunuBildir(tohumSonucu);
                }
                catch (Exception hata)
                {
                    // PostgreSQL kapalıysa vb.: varsayılan çökme penceresi yerine sade mesaj, ayrıntı günlüğe.
                    HataGosterici.BaslangicHatasi(hata);
                    return;
                }

                Log.Information("Uygulama başlatıldı");
                WinForms.Run(host.Services.GetRequiredService<Form1>());
            }
        }
        finally
        {
            Log.Information("Uygulama kapandı");
            Log.CloseAndFlush();
        }
    }

    /// <summary>İlk yönetici oluşmadıysa kimse giriş yapamaz; bunu sessiz geçmek yerine kullanıcıya açıkça söyler.</summary>
    private static void TohumSonucunuBildir(TohumSonucu sonuc)
    {
        var mesaj = sonuc switch
        {
            TohumSonucu.YoneticiYapilandirmasiEksik =>
                "İlk yönetici hesabı oluşturulamadı: yönetici kullanıcı adı ve parolası (en az 8 karakter) yapılandırılmamış. " +
                "User Secrets'a 'Seed:YoneticiKullaniciAdi' ve 'Seed:YoneticiParola' ekleyip uygulamayı yeniden başlatın.",
            TohumSonucu.IlkYoneticiOlusturulamadi =>
                "İlk yönetici hesabı oluşturulamadı. Yönetici kullanıcı adının geçerli olduğunu (küçük harf, rakam, '.', '_') " +
                "kontrol edip uygulamayı yeniden başlatın. Ayrıntılar günlüğe yazıldı.",
            _ => null,
        };

        if (mesaj is not null)
        {
            MessageBox.Show(mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static IHost KonakOlustur(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Bağlantı dizesi repoda değil, User Secrets'ta ya da ortam değişkenindedir (G8).
        builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(Log.Logger);

        builder.Services.AddServisTakipVeriErisimi(builder.Configuration[ServiceCollectionExtensions.BaglantiAnahtari]);
        builder.Services.AddSingleton<IParolaOzetleyici, BCryptParolaOzetleyici>();
        builder.Services.AddSingleton<IKullaniciDeposu, EfKullaniciDeposu>();
        builder.Services.AddSingleton<GirisServisi>();
        builder.Services.AddSingleton<IMusteriDeposu, EfMusteriDeposu>();
        builder.Services.AddSingleton<MusteriServisi>();
        builder.Services.AddSingleton<ICihazDeposu, EfCihazDeposu>();
        builder.Services.AddSingleton<CihazServisi>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IIsEmriDeposu, EfIsEmriDeposu>();
        builder.Services.AddSingleton<IsEmriAcmaServisi>();
        builder.Services.AddSingleton<IKilitliIsEmriCalistirici, EfKilitliIsEmriCalistirici>();
        builder.Services.AddSingleton<IsEmriIslemServisi>();
        builder.Services.AddSingleton<ParcaKullanimServisi>();
        builder.Services.AddSingleton<HizmetKullanimServisi>();
        builder.Services.AddSingleton<OdemeServisi>();
        builder.Services.AddSingleton<IIsEmriSorguDeposu, EfIsEmriSorguDeposu>();
        builder.Services.AddSingleton<IsEmriSorguServisi>();
        builder.Services.AddSingleton<IAcikIsEmriSorgusu, EfAcikIsEmriSorgusu>();
        builder.Services.AddSingleton<IKullaniciYonetimDeposu, EfKullaniciYonetimDeposu>();
        builder.Services.AddSingleton<IParcaDeposu, EfParcaDeposu>();
        builder.Services.AddSingleton<IRepository<HizmetKalemi>, EfRepository<HizmetKalemi>>();
        builder.Services.AddSingleton<KullaniciYonetimServisi>();
        builder.Services.AddSingleton<KayitDurumServisi>();
        builder.Services.AddSingleton<KatalogServisi>();
        builder.Services.AddSingleton<VeriTohumlayici>();
        builder.Services.AddSingleton(new TohumSecenekleri(
            builder.Configuration[TohumSecenekleri.KullaniciAdiAnahtari],
            builder.Configuration[TohumSecenekleri.ParolaAnahtari]));
        builder.Services.AddTransient<Form1>();

        return builder.Build();
    }

    /// <summary>
    /// Günlük dosyaları repoda değil, kullanıcının yerel uygulama verisi klasöründe tutulur
    /// (%LOCALAPPDATA%\ServisTakip\logs). Bağlantı dizesi ya da parola günlüğe yazılmaz.
    /// </summary>
    private static Serilog.ILogger GunlukOlustur()
    {
        var klasor = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ServisTakip", "logs");

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .WriteTo.File(
                Path.Combine(klasor, "servis-takip-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: SaklananGunlukDosyaSayisi)
            .CreateLogger();
    }

    private static void GenelYakalayicilariKur()
    {
        // Arayüz iş parçacığındaki yakalanmamış hata: sade mesaj göster, uygulama açık kalsın.
        WinForms.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        WinForms.ThreadException += (_, e) => HataGosterici.Isle(e.Exception);

        // Diğer iş parçacıklarında devam edilemez; yalnızca günlüğe yazılır.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Fatal(e.ExceptionObject as Exception, "Yakalanmamış hata (uygulama kapanıyor)");

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "Gözlenmeyen görev hatası");
            e.SetObserved();
        };
    }
}
