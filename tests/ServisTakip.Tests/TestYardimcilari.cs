using System.Reflection;

namespace ServisTakip.Tests;

internal static class TestYardimcilari
{
    /// <summary>Private set'li Id'yi (taban sinifta olabilir) testte atar.</summary>
    public static void IdAta(object varlik, int id)
    {
        const BindingFlags Bayraklar = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        for (var tip = varlik.GetType(); tip is not null; tip = tip.BaseType)
        {
            var ozellik = tip.GetProperty("Id", Bayraklar);
            if (ozellik is not null)
            {
                ozellik.SetValue(varlik, id);
                return;
            }
        }

        throw new InvalidOperationException("Id ozelligi bulunamadi.");
    }

    public sealed class SabitZaman(DateTime utc) : TimeProvider
    {
        public DateTime Simdi { get; set; } = utc;

        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Simdi, DateTimeKind.Utc));
    }
}
