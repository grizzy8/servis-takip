namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// İş emrini <c>SELECT ... FOR UPDATE</c> ile kilitleyip tek transaction içinde çalıştırır (docs/veri-modeli.md §9). Aynı iş emrine
/// aynı anda gelen işlemler sırayla çalışır; böylece bakiye hesabı ile durum geçişi arasına başka bir ödeme,
/// parça ya da geçiş giremez. Kilit sırası: önce iş emri, sonra parça.
/// </summary>
public interface IKilitliIsEmriCalistirici
{
    /// <summary>
    /// <paramref name="islem"/> eşzamanlıdır; kilit yalnızca bellek içi iş ve kayıt süresince tutulur.
    /// İşlem hata fırlatırsa hiçbir değişiklik yazılmaz. Kayıt başkasınca değiştirilmişse
    /// <see cref="Hatalar.EszamanliCakismaException"/> fırlatılır; iş emri yoksa <c>DomainKuraliException</c>.
    /// </summary>
    Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default);
}
