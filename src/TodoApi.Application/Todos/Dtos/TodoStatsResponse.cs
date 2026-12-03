namespace TodoApi.Application.Todos.Dtos;

public sealed record TodoStatsResponse(int Total, int Completed, int Pending);
