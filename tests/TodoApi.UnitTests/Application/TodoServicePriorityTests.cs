using Microsoft.Extensions.Logging.Abstractions;
using TodoApi.Application.Todos;
using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Enums;
using TodoApi.Domain.Exceptions;
using TodoApi.UnitTests.Fakes;

namespace TodoApi.UnitTests.Application;

public sealed class TodoServicePriorityTests
{
    private readonly InMemoryTodoRepository _repository = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero));
    private readonly TodoService _service;

    public TodoServicePriorityTests() =>
        _service = new TodoService(_repository, _time, NullLogger<TodoService>.Instance);

    private static CancellationToken Ct => CancellationToken.None;

    [Fact]
    public async Task UpdatePriorityAsync_ChangesOnlyPriorityAndUpdatedAt()
    {
        var created = await _service.CreateAsync(
            new CreateTodoRequest("Tarefa", "Desc", TodoPriority.Low, new DateOnly(2026, 12, 1), ["casa"]), Ct);
        await _service.CompleteAsync(created.Id, Ct);
        var before = (await _service.GetByIdAsync(created.Id, Ct))!;
        var savesBefore = _repository.SaveChangesCount;
        _time.Now = _time.Now.AddMinutes(10);

        var updated = await _service.UpdatePriorityAsync(
            created.Id, new UpdateTodoPriorityRequest(TodoPriority.High), Ct);

        Assert.NotNull(updated);
        Assert.Equal(savesBefore + 1, _repository.SaveChangesCount);
        Assert.Equal(before with { Priority = TodoPriority.High, UpdatedAt = _time.Now }, updated);
    }

    [Fact]
    public async Task UpdatePriorityAsync_WhenMissing_ReturnsNullWithoutSaving()
    {
        await _service.CreateAsync(new CreateTodoRequest("Existente", null, TodoPriority.Low), Ct);
        var savesBefore = _repository.SaveChangesCount;

        var result = await _service.UpdatePriorityAsync(
            Guid.NewGuid(), new UpdateTodoPriorityRequest(TodoPriority.High), Ct);

        Assert.Null(result);
        Assert.Equal(savesBefore, _repository.SaveChangesCount);
        Assert.Equal(TodoPriority.Low, Assert.Single(_repository.Items).Priority);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task UpdatePriorityAsync_WithInvalidPriority_ThrowsWithoutSaving(int? priority)
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Tarefa", null, TodoPriority.Low), Ct);
        var savesBefore = _repository.SaveChangesCount;

        await Assert.ThrowsAsync<DomainException>(() => _service.UpdatePriorityAsync(
            created.Id, new UpdateTodoPriorityRequest((TodoPriority?)priority), Ct));

        Assert.Equal(savesBefore, _repository.SaveChangesCount);
        Assert.Equal(TodoPriority.Low, Assert.Single(_repository.Items).Priority);
    }
}
