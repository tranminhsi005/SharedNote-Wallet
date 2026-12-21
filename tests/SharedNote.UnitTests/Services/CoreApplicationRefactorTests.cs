using SharedNote.Application.Authorization;
using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.DTOs.Auth;
using SharedNote.Application.DTOs.Comments;
using SharedNote.Application.DTOs.Notes;
using SharedNote.Application.DTOs.Users;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Auth;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Models;
using SharedNote.Application.Models.Notes;
using SharedNote.Application.Services.Audit;
using SharedNote.Application.Services.Auth;
using SharedNote.Application.Services.Comments;
using SharedNote.Application.Services.Notes;
using SharedNote.Application.Services.Notifications;
using SharedNote.Application.Validators.Auth;
using SharedNote.Application.Validators.Users;
using SharedNote.Domain.Entities;
using SharedNote.Domain.Enums;

namespace SharedNote.UnitTests.Services;

public sealed class CoreApplicationRefactorTests
{
    [Fact]
    public void WalletBalanceMutators_UpdateBalanceAndRotateVersion()
    {
        var wallet = new Wallet(Guid.NewGuid(), "Main", "Personal", "VND", 100m, false, null);

        var v0 = wallet.Version;
        wallet.ApplyIncome(50m);
        Assert.Equal(150m, wallet.CurrentBalance);
        Assert.NotEqual(v0, wallet.Version);

        var v1 = wallet.Version;
        wallet.ApplyExpense(20m);
        Assert.Equal(130m, wallet.CurrentBalance);
        Assert.NotEqual(v1, wallet.Version);

        wallet.ReverseIncome(30m);
        Assert.Equal(100m, wallet.CurrentBalance);

        wallet.ReverseExpense(10m);
        Assert.Equal(110m, wallet.CurrentBalance);

        wallet.ApplyTransferOut(40m);
        Assert.Equal(70m, wallet.CurrentBalance);

        wallet.ApplyTransferIn(25m);
        Assert.Equal(95m, wallet.CurrentBalance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void WalletBalanceMutators_NonPositiveAmount_ThrowsArgumentException(decimal amount)
    {
        var wallet = new Wallet(Guid.NewGuid(), "Main", "Personal", "VND", 100m, false, null);

        Action[] actions =
        [
            () => wallet.ApplyIncome(amount),
            () => wallet.ApplyExpense(amount),
            () => wallet.ReverseIncome(amount),
            () => wallet.ReverseExpense(amount),
            () => wallet.ApplyTransferOut(amount),
            () => wallet.ApplyTransferIn(amount)
        ];

        foreach (var action in actions)
        {
            var ex = Assert.Throws<ArgumentException>(action);
            Assert.Equal("Amount must be greater than 0.", ex.Message);
        }
    }

    [Fact]
    public async Task NoteAccessService_EnforcesRolesAndAuthErrors()
    {
        var ownerId = Guid.NewGuid();
        var editorId = Guid.NewGuid();
        var commenterId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var strangerId = Guid.NewGuid();

        var note = new Note(ownerId, "Doc", "Body", null);
        var deletedNote = new Note(ownerId, "Deleted", "Body", null);
        deletedNote.SoftDelete();

        var noteRepo = new StubNoteRepo(note, deletedNote);
        var shareRepo = new StubNoteShareRepo(
            new NoteShare(note.Id, editorId, NotePermission.Editor),
            new NoteShare(note.Id, commenterId, NotePermission.Commenter),
            new NoteShare(note.Id, viewerId, NotePermission.Viewer));

        var ownerSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(ownerId, true));
        var ownerAccess = await ownerSvc.CheckAsync(note.Id);
        Assert.True(ownerAccess.IsOwner && ownerAccess.CanManage && ownerAccess.CanEdit && ownerAccess.CanComment && ownerAccess.CanRead);
        await ownerSvc.EnsureReadAsync(note.Id);

        var editorSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(editorId, true));
        var editorAccess = await editorSvc.CheckAsync(note.Id);
        Assert.Equal(NotePermission.Editor, editorAccess.Permission);
        Assert.True(editorAccess.CanRead && editorAccess.CanComment && editorAccess.CanEdit && !editorAccess.CanManage);
        await Assert.ThrowsAsync<ForbiddenException>(() => editorSvc.EnsureManageAsync(note.Id));

        var commenterSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(commenterId, true));
        var commenterAccess = await commenterSvc.CheckAsync(note.Id);
        Assert.Equal(NotePermission.Commenter, commenterAccess.Permission);
        Assert.True(commenterAccess.CanRead && commenterAccess.CanComment && !commenterAccess.CanEdit && !commenterAccess.CanManage);
        await Assert.ThrowsAsync<ForbiddenException>(() => commenterSvc.EnsureEditAsync(note.Id));

        var viewerSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(viewerId, true));
        var viewerAccess = await viewerSvc.CheckAsync(note.Id);
        Assert.Equal(NotePermission.Viewer, viewerAccess.Permission);
        Assert.True(viewerAccess.CanRead && !viewerAccess.CanComment && !viewerAccess.CanEdit && !viewerAccess.CanManage);
        await Assert.ThrowsAsync<ForbiddenException>(() => viewerSvc.EnsureCommentAsync(note.Id));

        var strangerSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(strangerId, true));
        await Assert.ThrowsAsync<NotFoundException>(() => strangerSvc.CheckAsync(note.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => ownerSvc.CheckAsync(deletedNote.Id));

        var unauthSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(ownerId, false));
        var unauthEx = await Assert.ThrowsAsync<UnauthorizedException>(() => unauthSvc.CheckAsync(note.Id));
        Assert.Equal("Authentication is required.", unauthEx.Message);

        var nullUserSvc = new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(null, true));
        var invalidEx = await Assert.ThrowsAsync<UnauthorizedException>(() => nullUserSvc.CheckAsync(note.Id));
        Assert.Equal("Authentication is invalid.", invalidEx.Message);
    }

    [Fact]
    public async Task WalletAccessService_EnforcesRolesAndActiveState()
    {
        var ownerId = Guid.NewGuid();
        var editorId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var inactiveMemberId = Guid.NewGuid();

        var wallet = new Wallet(ownerId, "Cash", "Cash", "VND", 0m, false, null);
        var inactiveWallet = new Wallet(ownerId, "Old", "Cash", "VND", 0m, false, null);
        inactiveWallet.Deactivate();

        var inactiveMember = new WalletMember(wallet.Id, inactiveMemberId, WalletMemberRole.Editor);
        inactiveMember.Deactivate();

        var walletRepo = new StubWalletRepo(wallet, inactiveWallet);
        var memberRepo = new StubWalletMemberRepo(
            new WalletMember(wallet.Id, editorId, WalletMemberRole.Editor),
            new WalletMember(wallet.Id, viewerId, WalletMemberRole.Viewer),
            inactiveMember);

        var ownerSvc = new WalletAccessService(walletRepo, memberRepo, new StubCurrentUser(ownerId, true));
        Assert.Equal(WalletMemberRole.Owner, await ownerSvc.GetRoleAsync(wallet.Id));
        await ownerSvc.EnsureManageAsync(wallet.Id);

        var editorSvc = new WalletAccessService(walletRepo, memberRepo, new StubCurrentUser(editorId, true));
        await editorSvc.EnsureEditAsync(wallet.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => editorSvc.EnsureManageAsync(wallet.Id));

        var viewerSvc = new WalletAccessService(walletRepo, memberRepo, new StubCurrentUser(viewerId, true));
        await viewerSvc.EnsureReadAsync(wallet.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => viewerSvc.EnsureEditAsync(wallet.Id));

        var inactiveSvc = new WalletAccessService(walletRepo, memberRepo, new StubCurrentUser(inactiveMemberId, true));
        await Assert.ThrowsAsync<NotFoundException>(() => inactiveSvc.GetRoleAsync(wallet.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => ownerSvc.GetRoleAsync(inactiveWallet.Id));
    }

    [Fact]
    public async Task AuthService_RegisterLoginRefreshLogout_IssuesAndRotatesTokens()
    {
        var userRepo = new StubUserRepo();
        var tokenRepo = new StubRefreshTokenRepo();
        var emailSvc = new StubEmailVerificationService();
        var svc = new AuthService(
            userRepo,
            tokenRepo,
            new NoOpUnitOfWork(),
            new StubPasswordHasher(),
            new StubJwtService(),
            new StubRefreshTokenService(),
            emailSvc);

        var registerRes = await svc.RegisterAsync(new RegisterRequest
        {
            Username = "alice",
            Email = "ALICE@Example.com",
            Password = "Password1!"
        });
        Assert.StartsWith("jwt:", registerRes.AccessToken);
        Assert.Contains("alice@example.com", emailSvc.ConsumedEmails);
        Assert.Single(tokenRepo.Tokens);

        var loginRes = await svc.LoginAsync(new LoginRequest
        {
            UsernameOrEmail = "alice",
            Password = "Password1!"
        });
        Assert.Equal(2, tokenRepo.Tokens.Count);

        var refreshRes = await svc.RefreshAsync(new RefreshTokenRequest { RefreshToken = loginRes.RefreshToken });
        Assert.NotEqual(loginRes.RefreshToken, refreshRes.RefreshToken);
        Assert.Equal(3, tokenRepo.Tokens.Count);
        Assert.True(tokenRepo.Tokens[1].IsRevoked());
        Assert.Equal(tokenRepo.Tokens[2].Id, tokenRepo.Tokens[1].ReplacedByTokenId);

        await svc.LogoutAsync(new RefreshTokenRequest { RefreshToken = refreshRes.RefreshToken });
        Assert.True(tokenRepo.Tokens[2].IsRevoked());
    }

    [Fact]
    public async Task NoteService_PagingTrashAndPinUnpin_BehaveIdentically()
    {
        var ownerId = Guid.NewGuid();
        var active = new Note(ownerId, "Active", "Body", "#ffffff");
        var trashed = new Note(ownerId, "Trashed", "Body", null);
        trashed.SoftDelete();

        var noteRepo = new StubNoteRepo(active, trashed);
        var shareRepo = new StubNoteShareRepo();
        var currentUser = new StubCurrentUser(ownerId, true);
        var accessSvc = new NoteAccessService(noteRepo, shareRepo, currentUser);
        var svc = new NoteService(noteRepo, currentUser, new NoOpUnitOfWork(), accessSvc, shareRepo);

        var paged = await svc.GetAllAsync(new NoteQuery { Page = -3, PageSize = 500 });
        Assert.Equal(1, paged.Page);
        Assert.Equal(100, paged.PageSize);
        Assert.Single(paged.Items);
        Assert.Equal(active.Id, paged.Items[0].Id);

        var trash = await svc.GetTrashAsync();
        Assert.Single(trash);
        Assert.Equal(trashed.Id, trash[0].Id);

        await svc.PinAsync(active.Id);
        Assert.True(active.IsPinned);
        await svc.UnpinAsync(active.Id);
        Assert.False(active.IsPinned);
    }

    [Fact]
    public async Task CommentService_UpdateAndDelete_EnforceAuthorOrOwnerWithExactMessages()
    {
        var ownerId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var otherEditorId = Guid.NewGuid();

        var note = new Note(ownerId, "N", "C", null);
        var comment = new Comment(note.Id, authorId, "hello");

        var noteRepo = new StubNoteRepo(note);
        var shareRepo = new StubNoteShareRepo(
            new NoteShare(note.Id, authorId, NotePermission.Commenter),
            new NoteShare(note.Id, otherEditorId, NotePermission.Editor));
        var commentRepo = new StubCommentRepo(comment);
        var userRepo = new StubUserRepo(
            new User("owner", "o@e.com", "h"),
            new User("author", "a@e.com", "h"));

        var otherSvc = new CommentService(
            commentRepo,
            noteRepo,
            userRepo,
            new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(otherEditorId, true)),
            new StubCurrentUser(otherEditorId, true),
            new NoOpUnitOfWork(),
            new NoOpAuditLogService(),
            new NoOpNotificationWriter());

        var editEx = await Assert.ThrowsAsync<ForbiddenException>(
            () => otherSvc.UpdateAsync(comment.Id, new UpdateCommentRequest { Content = "x" }));
        Assert.Equal("You do not have permission to edit this comment.", editEx.Message);

        var deleteEx = await Assert.ThrowsAsync<ForbiddenException>(
            () => otherSvc.DeleteAsync(comment.Id));
        Assert.Equal("You do not have permission to delete this comment.", deleteEx.Message);

        var ownerSvc = new CommentService(
            commentRepo,
            noteRepo,
            userRepo,
            new NoteAccessService(noteRepo, shareRepo, new StubCurrentUser(ownerId, true)),
            new StubCurrentUser(ownerId, true),
            new NoOpUnitOfWork(),
            new NoOpAuditLogService(),
            new NoOpNotificationWriter());

        await ownerSvc.DeleteAsync(comment.Id);
        Assert.NotNull(comment.DeletedAt);
    }

    [Theory]
    [InlineData("weak", "Password must contain at least one uppercase letter.")]
    [InlineData("ALLUPPER1!", "Password must contain at least one lowercase letter.")]
    [InlineData("NoDigit!!", "Password must contain at least one number.")]
    [InlineData("NoSpecial1", "Password must contain at least one special character.")]
    public void PasswordValidators_EnforceSharedStrongPasswordRules(string password, string expectedMessage)
    {
        var registerRes = new RegisterRequestValidator().Validate(new RegisterRequest
        {
            Username = "alice_1",
            Email = "alice@example.com",
            Password = password
        });
        Assert.False(registerRes.IsValid);
        Assert.Contains(registerRes.Errors, e => e.ErrorMessage == expectedMessage);

        var changeRes = new ChangePasswordRequestValidator().Validate(new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword1!",
            NewPassword = password
        });
        Assert.False(changeRes.IsValid);
        Assert.Contains(changeRes.Errors, e => e.ErrorMessage == expectedMessage);
    }

    private sealed class StubCurrentUser(Guid? userId, bool isAuthenticated) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public bool IsAuthenticated => isAuthenticated;
    }

    private sealed class NoOpUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync() => throw new NotSupportedException();
    }

    private sealed class NoOpAuditLogService : IAuditLogService
    {
        public Task LogAsync(AuditAction action, string entityType, Guid entityId, Guid? noteId, string? details, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class NoOpNotificationWriter : INotificationWriter
    {
        public Task NotifyAsync(Guid userId, NotificationType type, string title, string message, CancellationToken cancellationToken = default, Guid? noteId = null, Guid? commentId = null)
            => Task.CompletedTask;
    }

    private sealed class StubNoteRepo(params Note[] items) : INoteRepository
    {
        private readonly List<Note> _items = [.. items];
        public Task AddAsync(Note note, CancellationToken cancellationToken = default) { _items.Add(note); return Task.CompletedTask; }
        public Task<Note?> GetByIdAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(n => n.Id == noteId));
        public Task<NoteQueryResult> SearchAsync(NoteFilter filter, CancellationToken cancellationToken = default)
        {
            var matched = _items.Where(n => !n.DeletedAt.HasValue && n.OwnerId == filter.UserId)
                .Select(n => new NoteListItemData { Note = n, ExpiresAt = n.ExpiresAt, IsExpired = false })
                .ToList();
            return Task.FromResult(new NoteQueryResult { Items = matched, TotalItems = matched.Count });
        }
        public Task<List<Note>> GetTrashAsync(Guid ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Where(n => n.OwnerId == ownerId && n.DeletedAt.HasValue).ToList());
        public void Remove(Note note) => _items.Remove(note);
    }

    private sealed class StubNoteShareRepo(params NoteShare[] items) : INoteShareRepository
    {
        private readonly List<NoteShare> _items = [.. items];
        public Task<NoteShare?> GetAsync(Guid noteId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(s => s.NoteId == noteId && s.UserId == userId));
        public Task<List<NoteShare>> GetByNoteIdAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Where(s => s.NoteId == noteId).ToList());
        public Task<bool> ExistsAsync(Guid noteId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Any(s => s.NoteId == noteId && s.UserId == userId));
        public Task AddAsync(NoteShare share, CancellationToken cancellationToken = default) { _items.Add(share); return Task.CompletedTask; }
        public void Remove(NoteShare share) => _items.Remove(share);
    }

    private sealed class StubCommentRepo(params Comment[] items) : ICommentRepository
    {
        private readonly List<Comment> _items = [.. items];
        public Task AddAsync(Comment comment, CancellationToken cancellationToken = default) { _items.Add(comment); return Task.CompletedTask; }
        public Task<Comment?> GetByIdAsync(Guid commentId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(c => c.Id == commentId));
        public Task<List<Comment>> GetByNoteIdAsync(Guid noteId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Where(c => c.NoteId == noteId).ToList());
        public void Remove(Comment comment) => _items.Remove(comment);
    }

    private sealed class StubWalletRepo(params Wallet[] items) : IWalletRepository
    {
        private readonly List<Wallet> _items = [.. items];
        public Task AddAsync(Wallet wallet, CancellationToken cancellationToken = default) { _items.Add(wallet); return Task.CompletedTask; }
        public Task<Wallet?> GetByIdAsync(Guid walletId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(w => w.Id == walletId));
        public Task<List<Wallet>> GetAccessibleAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Where(w => w.OwnerId == userId).ToList());
        public Task<Wallet?> GetByIdForUpdateAsync(Guid id) => GetByIdAsync(id);
    }

    private sealed class StubWalletMemberRepo(params WalletMember[] items) : IWalletMemberRepository
    {
        private readonly List<WalletMember> _items = [.. items];
        public Task<WalletMember?> GetAsync(Guid walletId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(m => m.WalletId == walletId && m.UserId == userId));
        public Task<List<WalletMember>> GetByWalletIdAsync(Guid walletId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Where(m => m.WalletId == walletId).ToList());
        public Task<bool> ExistsAsync(Guid walletId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Any(m => m.WalletId == walletId && m.UserId == userId));
        public Task AddAsync(WalletMember member, CancellationToken cancellationToken = default) { _items.Add(member); return Task.CompletedTask; }
        public void Remove(WalletMember member) => _items.Remove(member);
    }

    private sealed class StubUserRepo(params User[] items) : IUserRepository
    {
        private readonly List<User> _items = [.. items];
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(u => u.Id == id));
        public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)));
        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
        public Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(u =>
                string.Equals(u.Username, usernameOrEmail, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(u.Email, usernameOrEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)));
        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
        public Task AddAsync(User user, CancellationToken cancellationToken = default) { _items.Add(user); return Task.CompletedTask; }
    }

    private sealed class StubRefreshTokenRepo : IRefreshTokenRepository
    {
        public List<RefreshToken> Tokens { get; } = [];
        public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
            => Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash));
        public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
        {
            Tokens.Add(refreshToken);
            return Task.CompletedTask;
        }
    }

    private sealed class StubPasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password) => $"hash:{password}";
        public bool VerifyPassword(string password, string passwordHash) => passwordHash == $"hash:{password}";
    }

    private sealed class StubJwtService : IJwtTokenService
    {
        public int AccessTokenExpirationMinutes => 15;
        public string GenerateAccessToken(User user) => $"jwt:{user.Username}";
    }

    private sealed class StubRefreshTokenService : IRefreshTokenService
    {
        private int _seq;
        public int ExpirationDays => 7;
        public string GenerateToken() => $"rt-{++_seq}";
        public string HashToken(string token) => $"sha:{token}";
    }

    private sealed class StubEmailVerificationService : IEmailVerificationService
    {
        public HashSet<string> ConsumedEmails { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Task SendCodeAsync(string email, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public bool VerifyCode(string email, string code) => true;
        public bool IsVerified(string email) => true;
        public bool IsVerifiedEmail(string email) => true;
        public void Consume(string email) => ConsumedEmails.Add(email);
    }
}
