using Microsoft.Extensions.Logging.Abstractions;
using TodoApi.Application.Todos;
using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Enums;
using TodoApi.UnitTests.Fakes;

namespace TodoApi.UnitTests.Application;

public sealed class TodoServiceOverdueTests
{
    // "Hoje" é 2026-11-02 em UTC.
    private static readonly DateOnly Today = new(2026, 11, 2);

    private readonly InMemoryTodoRepository _repository = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));
    private readonly TodoService _service;

    public TodoServiceOverdueTests() =>
        _service = new TodoService(_repository, _time, NullLogger<TodoService>.Instance);

    private static CancellationToken Ct => CancellationToken.None;

    [Fact]
    public async Task ListOverdueAsync_WithoutTodos_ReturnsEmpty() =>
        Assert.Empty(await _service.ListOverdueAsync(Ct));

    [Fact]
    public async Task ListOverdueAsync_IncludesPastDueNotCompleted()
    {
        var overdue = await CreateAsync("Vencida", Today.AddDays(-3));

        var result = await _service.ListOverdueAsync(Ct);

        var item = Assert.Single(result);
        Assert.Equal(overdue.Id, item.Id);
        Assert.False(item.IsCompleted);
    }

    [Fact]
    public async Task ListOverdueAsync_ExcludesPastDueCompleted()
    {
        var done = await CreateAsync("Vencida e concluída", Today.AddDays(-3));
        await _service.CompleteAsync(done.Id, Ct);

        Assert.Empty(await _service.ListOverdueAsync(Ct));
    }

    [Fact]
    public async Task ListOverdueAsync_ExcludesFutureDue()
    {
        await CreateAsync("Futura", Today.AddDays(1));

        Assert.Empty(await _service.ListOverdueAsync(Ct));
    }

    [Fact]
    public async Task ListOverdueAsync_ExcludesWithoutDueDate()
    {
        await CreateAsync("Sem prazo", null);

        Assert.Empty(await _service.ListOverdueAsync(Ct));
    }

    [Fact]
    public async Task ListOverdueAsync_DueTodayIsNotOverdue_DueYesterdayIs()
    {
        await CreateAsync("Vence hoje", Today);
        var yesterday = await CreateAsync("Venceu ontem", Today.AddDays(-1));

        var result = await _service.ListOverdueAsync(Ct);

        Assert.Equal([yesterday.Id], result.Select(t => t.Id));
    }

    [Fact]
    public async Task ListOverdueAsync_TodayBoundaryFollowsUtcDate()
    {
        var dueToday = await CreateAsync("Vence hoje", Today);

        // Último instante do dia em UTC: ainda não venceu.
        _time.Now = new DateTimeOffset(2026, 11, 2, 23, 59, 59, TimeSpan.Zero).AddTicks(TimeSpan.TicksPerSecond - 1);
        Assert.Empty(await _service.ListOverdueAsync(Ct));

        // Meia-noite UTC do dia seguinte: passou a estar vencida.
        _time.Now = new DateTimeOffset(2026, 11, 3, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal([dueToday.Id], (await _service.ListOverdueAsync(Ct)).Select(t => t.Id));
    }

    [Fact]
    public async Task ListOverdueAsync_OrdersByDueDateThenCreation()
    {
        var recent = await CreateAsync("Venceu ontem", Today.AddDays(-1));
        _time.Now = _time.Now.AddMinutes(1);
        var oldestA = await CreateAsync("Venceu há 5 dias (A)", Today.AddDays(-5));
        _time.Now = _time.Now.AddMinutes(1);
        var oldestB = await CreateAsync("Venceu há 5 dias (B)", Today.AddDays(-5));
        _time.Now = _time.Now.AddMinutes(1);
        var middle = await CreateAsync("Venceu há 2 dias", Today.AddDays(-2));

        var result = await _service.ListOverdueAsync(Ct);

        Assert.Equal([oldestA.Id, oldestB.Id, middle.Id, recent.Id], result.Select(t => t.Id));
    }

    private Task<TodoResponse> CreateAsync(string title, DateOnly? dueDate) =>
        _service.CreateAsync(new CreateTodoRequest(title, null, TodoPriority.Medium, dueDate), Ct);
}
