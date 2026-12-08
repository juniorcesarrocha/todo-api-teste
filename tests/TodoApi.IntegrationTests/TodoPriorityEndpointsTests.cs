using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TodoApi.Application.Todos.Dtos;
using TodoApi.Domain.Enums;

namespace TodoApi.IntegrationTests;

public sealed class TodoPriorityEndpointsTests(TodoApiFactory factory) : IClassFixture<TodoApiFactory>
{
    private const string BaseUrl = "/api/v1/todos";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PatchPriority_Returns200AndChangesOnlyPriority()
    {
        var created = await CreateAsync(new CreateTodoRequest(
            "Prioridade", "Desc", TodoPriority.Low, new DateOnly(2026, 12, 1), ["casa"]));
        await _client.PatchAsync($"{BaseUrl}/{created.Id}/complete", null);
        var before = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;
        factory.Clock.Advance(TimeSpan.FromMinutes(5));
        var changedAt = factory.Clock.Now;
        Assert.NotEqual(changedAt, before.UpdatedAt);

        var response = await PatchPriorityAsync(created.Id, """{ "priority": "High" }""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<TodoResponse>(JsonOptions))!;
        Assert.Equal(TodoPriority.High, updated.Priority);
        Assert.Equal(changedAt, updated.UpdatedAt);
        AssertSameExceptPriority(before, updated);

        var fetched = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;
        Assert.Equal(TodoPriority.High, fetched.Priority);
        Assert.Equal(changedAt, fetched.UpdatedAt);
        AssertSameExceptPriority(before, fetched);
    }

    [Fact]
    public async Task PatchPriority_WithSamePriority_Returns200AndKeepsUpdatedAt()
    {
        var created = await CreateAsync(new CreateTodoRequest("Mesma prioridade", null, TodoPriority.High));
        var before = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;
        factory.Clock.Advance(TimeSpan.FromMinutes(5));

        var response = await PatchPriorityAsync(created.Id, """{ "priority": "High" }""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var unchanged = (await response.Content.ReadFromJsonAsync<TodoResponse>(JsonOptions))!;
        Assert.Equal(TodoPriority.High, unchanged.Priority);
        Assert.Equal(before.UpdatedAt, unchanged.UpdatedAt);
        AssertSameExceptPriority(before, unchanged);

        var fetched = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;
        Assert.Equal(TodoPriority.High, fetched.Priority);
        Assert.Equal(before.UpdatedAt, fetched.UpdatedAt);
        AssertSameExceptPriority(before, fetched);
    }

    [Fact]
    public async Task PatchPriority_WhenMissing_Returns404ProblemDetails()
    {
        var response = await PatchPriorityAsync(Guid.NewGuid(), """{ "priority": "High" }""");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("""{ }""")]
    [InlineData("""{ "priority": null }""")]
    [InlineData("""{ "priority": "Urgente" }""")]
    [InlineData("""{ "priority": 99 }""")]
    [InlineData("""{ "priority": "High" """)]
    public async Task PatchPriority_WithInvalidBody_Returns400ProblemDetailsAndKeepsTodo(string body)
    {
        var created = await CreateAsync(new CreateTodoRequest("Prioridade inválida", null, TodoPriority.Medium));
        // Compara com o que foi lido do banco: a resposta do POST tem mais precisão no horário que o armazenado.
        var before = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;

        var response = await PatchPriorityAsync(created.Id, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var fetched = (await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}", JsonOptions))!;
        Assert.Equal(TodoPriority.Medium, fetched.Priority);
        Assert.Equal(before.UpdatedAt, fetched.UpdatedAt);
        AssertSameExceptPriority(before, fetched);
    }

    [Fact]
    public async Task PatchPriority_WithMissingField_ReturnsValidationErrors()
    {
        var created = await CreateAsync(new CreateTodoRequest("Sem prioridade", null));

        var response = await PatchPriorityAsync(created.Id, "{ }");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("Priority", out _));
    }

    private static void AssertSameExceptPriority(TodoResponse expected, TodoResponse actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Description, actual.Description);
        Assert.Equal(expected.IsCompleted, actual.IsCompleted);
        Assert.Equal(expected.DueDate, actual.DueDate);
        Assert.Equal(expected.CreatedAt, actual.CreatedAt);
        Assert.Equal(expected.CompletedAt, actual.CompletedAt);
        Assert.Equal(expected.Tags, actual.Tags);
    }

    private async Task<HttpResponseMessage> PatchPriorityAsync(Guid id, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await _client.PatchAsync($"{BaseUrl}/{id}/priority", content);
    }

    private async Task<TodoResponse> CreateAsync(CreateTodoRequest request)
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, request, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>(JsonOptions))!;
    }
}
