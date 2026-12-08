using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Entities;

namespace TodoApi.Application.Abstractions;

public interface ITodoRepository
{
    Task<TodoItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<(IReadOnlyList<TodoItem> Items, int TotalCount)> ListAsync(TodoQuery query, CancellationToken cancellationToken);

    Task<int> CountCompletedAsync(CancellationToken cancellationToken);

    Task<(int Total, int Completed)> GetStatsAsync(CancellationToken cancellationToken);

    Task<TodoItem?> GetOldestPendingAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Tarefas não concluídas com <c>DueDate</c> estritamente anterior a <paramref name="today"/>,
    /// ordenadas por <c>DueDate</c>, <c>CreatedAt</c> e <c>Id</c> ascendentes.
    /// </summary>
    Task<IReadOnlyList<TodoItem>> ListOverdueAsync(DateOnly today, CancellationToken cancellationToken);

    void Add(TodoItem item);

    void Remove(TodoItem item);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
