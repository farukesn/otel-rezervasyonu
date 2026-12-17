using Cekirdek;

namespace Testler;

public sealed class BellekDepo<T> : IDepo<T>
{
    private List<T> _ogeler = [];

    public Task<IReadOnlyList<T>> OkuAsync(CancellationToken iptal = default)
        => Task.FromResult<IReadOnlyList<T>>(_ogeler.ToList());

    public Task YazAsync(IReadOnlyList<T> ogeler, CancellationToken iptal = default)
    {
        ArgumentNullException.ThrowIfNull(ogeler);
        _ogeler = [.. ogeler];
        return Task.CompletedTask;
    }
}

public sealed class SahteSaat(DateOnly baslangic) : TimeProvider
{
    public DateOnly Bugun { get; private set; } = baslangic;

    public void Ilerle(int gun) => Bugun = Bugun.AddDays(gun);

    public override DateTimeOffset GetUtcNow()
        => new(Bugun.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
}
