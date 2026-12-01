using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ServisTakip.Infrastructure;

namespace ServisTakip.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        IHost host;
        try
        {
            host = KonakOlustur(args);
        }
        catch (InvalidOperationException hata)
        {
            // Yapılandırma eksikse (örn. bağlantı dizesi yok) uygulama sade bir mesajla durur (G1, G2).
            MessageBox.Show(hata.Message, "Yapılandırma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (host)
        {
            Application.Run(host.Services.GetRequiredService<Form1>());
        }
    }

    private static IHost KonakOlustur(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Bağlantı dizesi repoda değil, User Secrets'ta ya da ortam değişkenindedir (G8).
        builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);

        builder.Services.AddServisTakipVeriErisimi(builder.Configuration[ServiceCollectionExtensions.BaglantiAnahtari]);
        builder.Services.AddTransient<Form1>();

        return builder.Build();
    }
}
