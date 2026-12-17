namespace ServisTakip.DemoVeri;

/// <summary>Geçmişe tarihli kayıt üretmek için elle ilerletilen saat.</summary>
public sealed class AyarlanabilirZaman : TimeProvider
{
    public DateTime Simdi { get; set; } = DateTime.UtcNow;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Simdi, DateTimeKind.Utc));
}
