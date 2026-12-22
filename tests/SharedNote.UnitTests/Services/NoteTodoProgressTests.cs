using SharedNote.Application.Authorization;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Application.Services.Notes;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.UnitTests.Services;

public sealed class NoteTodoProgressTests
{
    [Fact]
    public async Task GetAllAsync_MapsTodoCountsForEmptyPartialAndCompleteNotes()
    {
        var userId = Guid.NewGuid();
        var emptyNote = new Note(userId, "Không có việc", "", null);
        var partialNote = new Note(userId, "Đang làm", "", null);
        var completeNote = new Note(userId, "Hoàn thành", "", null);

        var repo = new StubNoteRepository(
            searchResult: new NoteQueryResult
            {
                TotalItems = 3,
                Items =
                [
                    new NoteListItemData { Note = emptyNote, TotalTodoCount = 0, CompletedTodoCount = 0 },
                    new NoteListItemData { Note = partialNote, TotalTodoCount = 5, CompletedTodoCount = 2 },
                    new NoteListItemData { Note = completeNote, TotalTodoCount = 3, CompletedTodoCount = 3 }
                ]
            });

        var service = CreateService(userId, repo);

        var result = await service.GetAllAsync(new NoteQuery { Page = 1, PageSize = 10 });

        Assert.Equal(3, result.Items.Count);
        Assert.Equal(0, result.Items[0].TotalTodoCount);
        Assert.Equal(0, result.Items[0].CompletedTodoCount);
        Assert.Equal(5, result.Items[1].TotalTodoCount);
        Assert.Equal(2, result.Items[1].CompletedTodoCount);
        Assert.Equal(3, result.Items[2].TotalTodoCount);
        Assert.Equal(3, result.Items[2].CompletedTodoCount);
    }

    [Fact]
    public async Task GetByIdAsync_ComputesTodoCountsAndReflectsCompleteAndUncomplete()
    {
        var userId = Guid.NewGuid();
        var note = new Note(userId, "Đi học", "Chuẩn bị bài", null);
        var t1 = new Todo(note.Id, "Soạn tập", null, TodoPriority.Medium, null, 0);
        var t2 = new Todo(note.Id, "Soạn sách", null, TodoPriority.High, null, 1);
        var t3 = new Todo(note.Id, "Mang bút", null, TodoPriority.Low, null, 2);
        t1.Complete();
        note.Todos.Add(t1);
        note.Todos.Add(t2);
        note.Todos.Add(t3);

        var repo = new StubNoteRepository(noteById: note);
        var service = CreateService(userId, repo);

        var initial = await service.GetByIdAsync(note.Id);
        Assert.Equal(3, initial.TotalTodoCount);
        Assert.Equal(1, initial.CompletedTodoCount);

        t2.Complete();
        var afterComplete = await service.GetByIdAsync(note.Id);
        Assert.Equal(3, afterComplete.TotalTodoCount);
        Assert.Equal(2, afterComplete.CompletedTodoCount);

        t1.Uncomplete();
        t2.Uncomplete();
        var afterUncomplete = await service.GetByIdAsync(note.Id);
        Assert.Equal(3, afterUncomplete.TotalTodoCount);
        Assert.Equal(0, afterUncomplete.CompletedTodoCount);
    }

    private static NoteService CreateService(Guid userId, INoteRepository repo) =>
        new(
            repo,
            new StubCurrentUserService(userId),
            new StubUnitOfWork(),
            new StubNoteAccessService(),
            new StubNoteShareRepository());

    private sealed class StubCurrentUserService(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public bool IsAuthenticated => true;
    }

    private sealed class StubNoteAccessService : INoteAccessService
    {
        public Task<NoteAccessResult> CheckAsync(Guid noteId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new NoteAccessResult
            {
                IsOwner = true,
                HasAccess = true,
                CanRead = true,
                CanComment = true,
                CanEdit = true,
                CanManage = true
            });

        public Task EnsureReadAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureCommentAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureEditAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task EnsureManageAsync(Guid noteId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubNoteRepository(
        NoteQueryResult? searchResult = null,
        Note? noteById = null) : INoteRepository
    {
        public Task AddAsync(Note note, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Note?> GetByIdAsync(Guid noteId, CancellationToken cancellationToken = default) =>
            Task.FromResult(noteById);

        public Task<NoteQueryResult> SearchAsync(NoteFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult(searchResult ?? new NoteQueryResult { Items = [], TotalItems = 0 });

        public Task<List<Note>> GetTrashAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<List<Note>>([]);

        public void Remove(Note note) { }
    }

    private sealed class StubNoteShareRepository : INoteShareRepository
    {
        public Task<NoteShare?> GetAsync(Guid noteId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<NoteShare?>(null);

        public Task<List<NoteShare>> GetByNoteIdAsync(Guid noteId, CancellationToken cancellationToken = default) =>
            Task.FromResult<List<NoteShare>>([]);

        public Task<bool> ExistsAsync(Guid noteId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task AddAsync(NoteShare share, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(NoteShare share) { }
    }

    private sealed class StubUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync() => throw new NotSupportedException();
    }
}
