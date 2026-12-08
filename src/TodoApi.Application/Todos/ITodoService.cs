using TodoApi.Application.Common;
using TodoApi.Application.Todos.Dtos;

namespace TodoApi.Application.Todos;

/// <summary>
/// Casos de uso de tarefas. Métodos retornam <c>null</c>/<c>false</c> quando a tarefa não existe.
/// </summary>
public interface ITodoService
{
    Task<PagedResult<TodoResponse>> ListAsync(TodoQuery query, CancellationToken cancellationToken);

    Task<TodoResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<TodoCountResponse> CountCompletedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retorna o total de tarefas e quantas estão concluídas e pendentes.
    /// </summary>
    Task<TodoStatsResponse> GetStatsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retorna a tarefa pendente criada há mais tempo, ou <c>null</c> se não houver tarefas pendentes.
    /// </summary>
    Task<TodoResponse?> GetOldestPendingAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retorna as tarefas vencidas: não concluídas e com <c>DueDate</c> anterior à data de hoje (em UTC).
    /// Uma tarefa que vence hoje ainda não está vencida, e tarefas sem <c>DueDate</c> nunca entram.
    /// A lista vem ordenada por <c>DueDate</c> ascendente (a mais atrasada primeiro) e, no empate,
    /// por <c>CreatedAt</c> e <c>Id</c> ascendentes.
    /// </summary>
    Task<IReadOnlyList<TodoResponse>> ListOverdueAsync(CancellationToken cancellationToken);

    Task<TodoResponse> CreateAsync(CreateTodoRequest request, CancellationToken cancellationToken);

    Task<TodoResponse?> UpdateAsync(Guid id, UpdateTodoRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Altera somente a prioridade da tarefa. Lança <c>DomainException</c> se a prioridade for ausente ou inválida.
    /// </summary>
    Task<TodoResponse?> UpdatePriorityAsync(Guid id, UpdateTodoPriorityRequest request, CancellationToken cancellationToken);

    Task<bool> CompleteAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ReopenAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
