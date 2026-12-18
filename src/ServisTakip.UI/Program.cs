using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using WinForms = System.Windows.Forms.Application;
using System.IO; // DevExpress.Diagram.Core UseWPF=true yaptığı için SDK bu using'i artık örtük eklemiyor.
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Ai;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Tohum;
using ServisTakip.Infrastructure.Yonetim;
using ServisTakip.UI.Ekranlar;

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
            GorunumAyarlari.DpiBelirle();
            Yerellestirme.Uygula();
            ApplicationConfiguration.Initialize();
            GorunumAyarlari.TemaUygula();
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
                    VeritabaniHazirlayici.SemayiGuncelleAsync(
                        host.Services.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>()).GetAwaiter().GetResult();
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
                OturumDongusunuCalistir(host.Services);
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
                "User Secrets'a ya da exe'nin yanındaki appsettings.local.json dosyasına 'Seed:YoneticiKullaniciAdi' ve 'Seed:YoneticiParola' ekleyip uygulamayı yeniden başlatın.",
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

    /// <summary>Giriş → ana pencere → (çıkışsa) tekrar giriş. Giriş penceresi kapatılırsa ya da ana pencere X ile kapatılırsa uygulama biter.</summary>
    private static void OturumDongusunuCalistir(IServiceProvider servisler)
    {
        while (GirisYap(servisler) is { } oturum)
        {
            using var anaPencere = ActivatorUtilities.CreateInstance<AnaPencere>(servisler, oturum);
            if (anaPencere.ShowDialog() != DialogResult.Retry)
            {
                break;
            }
        }
    }

    private static Oturum? GirisYap(IServiceProvider servisler)
    {
        using var giris = servisler.GetRequiredService<GirisFormu>();
        return giris.ShowDialog() == DialogResult.OK ? giris.Oturum : null;
    }

    private static IHost KonakOlustur(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Bağlantı dizesi repoda değil: kurulumda exe'nin yanına yazılan appsettings.local.json, User Secrets ya da ortam
        // değişkenindedir (G8). Kurulu bir uygulamada yalnızca ilki vardır; geliştirmede User Secrets onu geçer.
        builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.local.json"), optional: true, reloadOnChange: false);
        builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
        // Ortam değişkeni ve komut satırı User Secrets'tan sonra yeniden eklenir: açıkça verilen değer (örn. demo veritabanı) kazanır.
        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(args);

        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(Log.Logger);

        builder.Services.AddServisTakipVeriErisimi(builder.Configuration[ServiceCollectionExtensions.BaglantiAnahtari]);
        builder.Services.AddServisTakipServisleri();

        // AI anahtarı da User Secrets'ta; yoksa AI kapalı kalır ve uygulama normal çalışır (A5).
        builder.Services.AddGeminiAi(
            builder.Configuration[GeminiSecenekleri.AnahtarYapilandirmaAdi],
            builder.Configuration[GeminiSecenekleri.ModelYapilandirmaAdi]);
        builder.Services.AddSingleton(new TohumSecenekleri(
            builder.Configuration[TohumSecenekleri.KullaniciAdiAnahtari],
            builder.Configuration[TohumSecenekleri.ParolaAnahtari]));
        builder.Services.AddTransient<GirisFormu>();
        builder.Services.AddSingleton<ISayfaUreticisi>(SayfaKayitlari.Olustur);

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
