using SharedNote.Application.Authorization;
using SharedNote.Application.DTOs.Todos;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Application.Services.Todos;
using SharedNote.Application.Validators.Todos;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.UnitTests.Validators;

public sealed class TodoValidatorAndServiceTests
{
    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    public void CreateAndUpdateTodoValidators_AcceptAllDateTimeKinds(DateTimeKind kind)
    {
        var dt = DateTime.SpecifyKind(new DateTime(2027, 1, 15, 9, 30, 0), kind);

        var createValidator = new CreateTodoRequestValidator();
        var createRes = createValidator.Validate(new CreateTodoRequest
        {
            Title = "Nộp báo cáo",
            Priority = TodoPriority.High,
            DueDate = dt,
            Position = 0
        });
        Assert.True(createRes.IsValid);

        var updateValidator = new UpdateTodoRequestValidator();
        var updateRes = updateValidator.Validate(new UpdateTodoRequest
        {
            Title = "Nộp báo cáo (cập nhật)",
            Priority = TodoPriority.Urgent,
            DueDate = dt,
            Position = 0
        });
        Assert.True(updateRes.IsValid);
    }

    [Fact]
    public async Task UpdateAsync_ExistingOverdueTodoWithUnchangedDueDate_AllowsEditingTitleAndPriority()
    {
        var userId = Guid.NewGuid();
        var note = new Note(userId, "Ghi chú đồ án", "Nội dung", null);
        var pastDue = DateTime.UtcNow.AddDays(-2);
        var existingTodo = new Todo(note.Id, "Việc cũ quá hạn", null, TodoPriority.Low, pastDue, 0);

        var repo = new InMemoryTodoRepo(existingTodo);
        var noteRepo = new StubNoteRepo(note);
        var service = new TodoService(
            repo,
            noteRepo,
            new AllowAllNoteAccessService(),
            new StubCurrentUser(userId),
            new NoOpUnitOfWork());

        var updated = await service.UpdateAsync(existingTodo.Id, new UpdateTodoRequest
        {
            Title = "Việc cũ quá hạn (đã đổi tên)",
            Priority = TodoPriority.Urgent,
            DueDate = pastDue,
            Position = 0
        });

        Assert.Equal("Việc cũ quá hạn (đã đổi tên)", updated.Title);
        Assert.Equal(TodoPriority.Urgent, updated.Priority);
        Assert.Equal(pastDue, updated.DueDate);
    }

    [Fact]
    public async Task CreateAsync_LocalDateTimeDueDate_ConvertsProperlyToUtcInsteadOfRelabeling()
    {
        var userId = Guid.NewGuid();
        var note = new Note(userId, "Ghi chú lịch họp", "Nội dung", null);
        var localFuture = DateTime.SpecifyKind(DateTime.Now.AddDays(3), DateTimeKind.Local);
        var expectedUtc = localFuture.ToUniversalTime();

        var repo = new InMemoryTodoRepo(null);
        var service = new TodoService(
            repo,
            new StubNoteRepo(note),
            new AllowAllNoteAccessService(),
            new StubCurrentUser(userId),
            new NoOpUnitOfWork());

        var created = await service.CreateAsync(note.Id, new CreateTodoRequest
        {
            Title = "Họp nhóm tuần",
            Priority = TodoPriority.Medium,
            DueDate = localFuture,
            Position = 0
        });

        Assert.NotNull(created.DueDate);
        Assert.Equal(DateTimeKind.Utc, created.DueDate!.Value.Kind);
        Assert.True(Math.Abs((created.DueDate.Value - expectedUtc).TotalSeconds) < 1);
    }

    private sealed class StubCurrentUser(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public bool IsAuthenticated => true;
    }

    private sealed class NoOpUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync() => throw new NotSupportedException();
    }

    private sealed class AllowAllNoteAccessService : INoteAccessService
    {
        public Task<NoteAccessResult> CheckAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult(new NoteAccessResult { CanRead = true, CanComment = true, CanEdit = true });
        public Task EnsureReadAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureCommentAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureEditAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureManageAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryTodoRepo(Todo? single) : ITodoRepository
    {
        public Task AddAsync(Todo todo, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Todo?> GetByIdAsync(Guid todoId, CancellationToken cancellationToken = default)
            => Task.FromResult(single is not null && todoId == single.Id ? single : null);
        public Task<List<Todo>> GetByNoteIdAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult<List<Todo>>(single is not null ? [single] : []);
        public Task<List<Todo>> GetCalendarAsync(Guid userId, TodoQuery query, CancellationToken cancellationToken = default)
            => Task.FromResult<List<Todo>>(single is not null ? [single] : []);
        public void Remove(Todo todo) { }
    }

    private sealed class StubNoteRepo(Note note) : INoteRepository
    {
        public Task AddAsync(Note entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Note?> GetByIdAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult<Note?>(noteId == note.Id ? note : null);
        public Task<NoteQueryResult> SearchAsync(NoteFilter filter, CancellationToken cancellationToken = default)
            => Task.FromResult(new NoteQueryResult());
        public Task<List<Note>> GetTrashAsync(Guid ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<Note>());
        public void Remove(Note entity) { }
    }
}
