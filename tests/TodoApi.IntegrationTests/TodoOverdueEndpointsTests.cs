using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Enums;

namespace TodoApi.IntegrationTests;

public sealed class TodoOverdueEndpointsTests
{
    private const string BaseUrl = "/api/v1/todos";

    // "Hoje" é 2026-11-02 em UTC; o relógio da API fica fixo nesse instante.
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateTimeOffset Now = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task GetOverdue_ReturnsOnlyPastDueNotCompleted_OrderedByDueDate()
    {
        // Fábrica própria: banco vazio e TimeProvider fixo, sem interferir nos outros testes.
        await using var baseFactory = new TodoApiFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now))));
        using var client = factory.CreateClient();
        var url = $"{BaseUrl}/overdue";

        var empty = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
        Assert.Empty((await empty.Content.ReadFromJsonAsync<List<TodoResponse>>(JsonOptions))!);

        var yesterday = await CreateAsync(client, "Venceu ontem", Today.AddDays(-1));
        var weekAgo = await CreateAsync(client, "Venceu há uma semana", Today.AddDays(-7));
        var completed = await CreateAsync(client, "Vencida e concluída", Today.AddDays(-3));
        await CreateAsync(client, "Vence hoje", Today);
        await CreateAsync(client, "Futura", Today.AddDays(2));
        await CreateAsync(client, "Sem prazo", null);
        (await client.PatchAsync($"{BaseUrl}/{completed.Id}/complete", null)).EnsureSuccessStatusCode();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var overdue = (await response.Content.ReadFromJsonAsync<List<TodoResponse>>(JsonOptions))!;
        Assert.Equal([weekAgo.Id, yesterday.Id], overdue.Select(t => t.Id));
        Assert.Equal("Venceu há uma semana", overdue[0].Title);
        Assert.Equal(Today.AddDays(-7), overdue[0].DueDate);
        Assert.All(overdue, t => Assert.False(t.IsCompleted));
    }

    private static async Task<TodoResponse> CreateAsync(HttpClient client, string title, DateOnly? dueDate)
    {
        var response = await client.PostAsJsonAsync(
            BaseUrl, new CreateTodoRequest(title, null, TodoPriority.Medium, dueDate), JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>(JsonOptions))!;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
