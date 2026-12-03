using Microsoft.EntityFrameworkCore;
using TodoApi.Application.Abstractions;
using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Entities;
using TodoApi.Infrastructure.Persistence;

namespace TodoApi.Infrastructure.Repositories;

internal sealed class TodoRepository(TodoDbContext dbContext) : ITodoRepository
{
    public Task<TodoItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Todos.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<TodoItem> Items, int TotalCount)> ListAsync(
        TodoQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<TodoItem> todos = dbContext.Todos.AsNoTracking();

        if (query.IsCompleted is { } isCompleted)
        {
            todos = todos.Where(t => t.IsCompleted == isCompleted);
        }

        if (query.Priority is { } priority)
        {
            todos = todos.Where(t => t.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search)}%";
            todos = todos.Where(t =>
                EF.Functions.Like(t.Title, pattern, "\\") ||
                (t.Description != null && EF.Functions.Like(t.Description, pattern, "\\")));
        }

        // Um Where por tag: a tarefa precisa ter todas as tags pedidas, comparadas por inteiro.
        foreach (var tag in query.Tags ?? [])
        {
            todos = todos.Where(t => t.Tags.Contains(tag));
        }

        var totalCount = await todos.CountAsync(cancellationToken);

        var items = await todos
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<int> CountCompletedAsync(CancellationToken cancellationToken) =>
        dbContext.Todos.CountAsync(t => t.IsCompleted, cancellationToken);

    public async Task<(int Total, int Completed)> GetStatsAsync(CancellationToken cancellationToken)
    {
        // Agrupa tudo numa chave constante para obter as duas contagens numa única consulta.
        var stats = await dbContext.Todos
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Count(), Completed = g.Count(t => t.IsCompleted) })
            .FirstOrDefaultAsync(cancellationToken);

        // Sem tarefas não há grupo, então a consulta não devolve linha.
        return stats is null ? (0, 0) : (stats.Total, stats.Completed);
    }

    public Task<TodoItem?> GetOldestPendingAsync(CancellationToken cancellationToken) =>
        dbContext.Todos
            .AsNoTracking()
            .Where(t => !t.IsCompleted)
            .OrderBy(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TodoItem>> ListOverdueAsync(DateOnly today, CancellationToken cancellationToken) =>
        await dbContext.Todos
            .AsNoTracking()
            .Where(t => !t.IsCompleted && t.DueDate != null && t.DueDate < today)
            .OrderBy(t => t.DueDate)
            .ThenBy(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);

    public void Add(TodoItem item) => dbContext.Todos.Add(item);

    public void Remove(TodoItem item) => dbContext.Todos.Remove(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
