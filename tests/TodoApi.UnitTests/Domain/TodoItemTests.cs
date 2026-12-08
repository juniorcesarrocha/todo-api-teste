using TodoApi.Domain.Entities;
using TodoApi.Domain.Enums;
using TodoApi.Domain.Exceptions;

namespace TodoApi.UnitTests.Domain;

public sealed class TodoItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_SetsPropertiesAndTrimsText()
    {
        var item = TodoItem.Create("  Comprar pão  ", "  ", TodoPriority.High, new DateOnly(2026, 12, 1), null, Now);

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("Comprar pão", item.Title);
        Assert.Null(item.Description);
        Assert.Equal(TodoPriority.High, item.Priority);
        Assert.False(item.IsCompleted);
        Assert.Equal(Now, item.CreatedAt);
        Assert.Equal(Now, item.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_Throws(string title) =>
        Assert.Throws<DomainException>(() => TodoItem.Create(title, null, TodoPriority.Low, null, null, Now));

    [Fact]
    public void Create_WithTitleTooLong_Throws() =>
        Assert.Throws<DomainException>(() =>
            TodoItem.Create(new string('a', TodoItem.TitleMaxLength + 1), null, TodoPriority.Low, null, null, Now));

    [Fact]
    public void Create_WithUndefinedPriority_Throws() =>
        Assert.Throws<DomainException>(() => TodoItem.Create("Tarefa", null, (TodoPriority)99, null, null, Now));

    [Fact]
    public void Complete_ThenReopen_UpdatesState()
    {
        var item = TodoItem.Create("Tarefa", null, TodoPriority.Medium, null, null, Now);
        var later = Now.AddHours(1);

        item.Complete(later);

        Assert.True(item.IsCompleted);
        Assert.Equal(later, item.CompletedAt);

        item.Reopen(later.AddHours(1));

        Assert.False(item.IsCompleted);
        Assert.Null(item.CompletedAt);
        Assert.Equal(later.AddHours(1), item.UpdatedAt);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_KeepsOriginalCompletionDate()
    {
        var item = TodoItem.Create("Tarefa", null, TodoPriority.Medium, null, null, Now);
        item.Complete(Now.AddHours(1));

        item.Complete(Now.AddHours(5));

        Assert.Equal(Now.AddHours(1), item.CompletedAt);
    }

    [Fact]
    public void ChangePriority_ChangesOnlyPriorityAndUpdatedAt()
    {
        var item = TodoItem.Create("Tarefa", "Desc", TodoPriority.Low, new DateOnly(2026, 12, 1), ["casa"], Now);
        item.Complete(Now);
        var later = Now.AddHours(1);

        item.ChangePriority(TodoPriority.High, later);

        Assert.Equal(TodoPriority.High, item.Priority);
        Assert.Equal(later, item.UpdatedAt);
        Assert.Equal("Tarefa", item.Title);
        Assert.Equal("Desc", item.Description);
        Assert.Equal(new DateOnly(2026, 12, 1), item.DueDate);
        Assert.Equal(["casa"], item.Tags);
        Assert.True(item.IsCompleted);
        Assert.Equal(Now, item.CompletedAt);
        Assert.Equal(Now, item.CreatedAt);
    }

    [Fact]
    public void ChangePriority_WithSamePriority_KeepsUpdatedAt()
    {
        var item = TodoItem.Create("Tarefa", null, TodoPriority.Medium, null, null, Now);

        item.ChangePriority(TodoPriority.Medium, Now.AddHours(1));

        Assert.Equal(Now, item.UpdatedAt);
    }

    [Fact]
    public void ChangePriority_WithUndefinedPriority_ThrowsAndKeepsState()
    {
        var item = TodoItem.Create("Tarefa", null, TodoPriority.Medium, null, null, Now);

        Assert.Throws<DomainException>(() => item.ChangePriority((TodoPriority)99, Now.AddHours(1)));
        Assert.Equal(TodoPriority.Medium, item.Priority);
        Assert.Equal(Now, item.UpdatedAt);
    }
}
