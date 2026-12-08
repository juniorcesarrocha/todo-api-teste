using System.ComponentModel.DataAnnotations;
using TodoApi.Domain.Enums;

namespace TodoApi.Application.Todos.Dtos;

/// <summary>
/// Corpo do PATCH de prioridade. O tipo é anulável para que a ausência do campo seja rejeitada
/// pela validação, em vez de virar silenciosamente o valor padrão do enum.
/// </summary>
public sealed record UpdateTodoPriorityRequest(
    [property: Required, EnumDataType(typeof(TodoPriority))] TodoPriority? Priority);
