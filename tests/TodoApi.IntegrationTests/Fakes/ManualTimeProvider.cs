namespace TodoApi.IntegrationTests.Fakes;

/// <summary>
/// Relógio controlável para os testes de integração: fica parado até ser avançado explicitamente.
/// </summary>
public sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    private readonly Lock _lock = new();
    private DateTimeOffset _now = start;

    public DateTimeOffset Now
    {
        get
        {
            lock (_lock)
            {
                return _now;
            }
        }
    }

    public void Advance(TimeSpan delta)
    {
        lock (_lock)
        {
            _now += delta;
        }
    }

    public override DateTimeOffset GetUtcNow() => Now;
}
