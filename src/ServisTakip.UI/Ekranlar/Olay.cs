using DevExpress.XtraEditors;
using Serilog;
using ServisTakip.Application.Hatalar;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// <c>async void</c> olay işleyicilerinin güvenlik ağı. Presenter'lar hatalarını kendileri yakalar; buraya düşen
/// hata beklenmedik bir programlama hatasıdır: günlüğe yazılır, kullanıcıya iç ayrıntısız mesaj gösterilir ve
/// uygulama çökmez (G1, G2).
/// </summary>
/// <summary>96 DPI'daki ölçüleri (<c>Tag</c> ile verilir) gerçek ekran ölçeğine çevirir; -1 = dokunma.</summary>
internal sealed record Boyut(int Genislik = -1, int Yukseklik = -1, int X = -1, int Y = -1);

internal static class Olay
{
    public static int Px(Control kontrol, int piksel) => piksel * kontrol.DeviceDpi / 96;

    /// <summary>Alt kontrollerdeki <see cref="Boyut"/> etiketlerini ölçekleyerek uygular. DevExpress/WinForms otomatik ölçek bu sabit pikselleri büyütmüyor.</summary>
    public static void OlcekleriUygula(Control kok)
    {
        if (kok is Form or UserControl)
        {
            TasarimSistemi.DugmeleriBicimle(kok); // pencere/sayfa açılırken bir kez: tüm düğmeler ortak görsel dile girer
        }

        foreach (Control c in kok.Controls)
        {
            if (c.Tag is Boyut b)
            {
                if (b.Genislik >= 0) { c.Width = Px(c, b.Genislik); }
                if (b.Yukseklik >= 0) { c.Height = Px(c, b.Yukseklik); }
                if (b.X >= 0) { c.Left = Px(c, b.X); }
                if (b.Y >= 0) { c.Top = Px(c, b.Y); }
            }

            OlcekleriUygula(c);
        }
    }

    /// <summary>
    /// Modal bir pencere (ShowDialog) kapanınca WinForms, iş parçacığının eşitleme bağlamını düz
    /// <see cref="SynchronizationContext"/>'e düşürür. Bundan sonraki her <c>await</c> devamı havuz iş parçacığında
    /// çalışır ve denetimlere başka iş parçacığından dokunulur (donma, bozuk çizim). Bu yüzden arayüz bağlamı,
    /// <c>await</c> içeren her işlemden önce yeniden kurulur. Yalnızca arayüz iş parçacığında çağrılmalıdır.
    /// </summary>
    public static void ArayuzBaglaminiGarantiEt()
    {
        if (SynchronizationContext.Current is not WindowsFormsSynchronizationContext)
        {
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        }
    }

    /// <summary>
    /// Modal bir pencere ya da mesaj kutusu gösterir ve kapanınca arayüz bağlamını yeniden kurar. Presenter'lar
    /// <c>await</c>'ten önce görünümden modal bir şey isteyebilir (onay, form); bundan sonraki <c>await</c> devamı
    /// doğru iş parçacığına dönsün diye görünümlerdeki her modal çağrı buradan geçmelidir.
    /// </summary>
    public static T Modal<T>(Func<T> goster)
    {
        try
        {
            return goster();
        }
        finally
        {
            ArayuzBaglaminiGarantiEt();
        }
    }

    public static DialogResult Mesaj(IWin32Window? sahip, string metin, string baslik, MessageBoxButtons dugmeler, MessageBoxIcon simge) =>
        Modal(() => XtraMessageBox.Show(sahip, metin, baslik, dugmeler, simge));

    public static async void Calistir(Func<Task> islem, string baglam)
    {
        ArayuzBaglaminiGarantiEt();
        try
        {
            await islem();
        }
        catch (OperationCanceledException)
        {
            // Sayfa kapanırken iptal beklenen durumdur.
        }
        catch (Exception hata)
        {
            Log.Error(hata, "{Baglam} sırasında beklenmeyen hata", baglam);
            XtraMessageBox.Show(HataCevirici.Cevir(hata).KullaniciMesaji, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Diyalog formunun boyutunu 96 DPI'a göre verir; gerçek ekran ölçeğine Load'da uyarlar.</summary>
    public static void DpiyeGoreBoyutla(XtraForm form, int temelGenislik, int temelYukseklik)
    {
        form.Load += (_, _) =>
        {
            TasarimSistemi.DugmeleriBicimle(form);
            form.ClientSize = new Size(temelGenislik * form.DeviceDpi / 96, temelYukseklik * form.DeviceDpi / 96);
            if (form.Owner is { } sahip)
            {
                form.Location = new Point(
                    sahip.Left + (sahip.Width - form.Width) / 2,
                    sahip.Top + (sahip.Height - form.Height) / 2);
            }
            else
            {
                var alan = Screen.FromControl(form).WorkingArea;
                form.Location = new Point(alan.Left + (alan.Width - form.Width) / 2, alan.Top + (alan.Height - form.Height) / 2);
            }
        };
    }
}
