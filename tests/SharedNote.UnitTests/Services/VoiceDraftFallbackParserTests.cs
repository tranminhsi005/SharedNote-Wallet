using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Services.Ai;

namespace SharedNote.UnitTests.Services;

public sealed class VoiceDraftFallbackParserTests
{
    [Fact]
    public void Parse_CreateNoteWithTitleAndContent_ExtractsBothAndSuggestsOptionalFields()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "thêm cho tôi ghi chú abc với nội dung xyz"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_note", res.Intent);
        Assert.Equal("thêm cho tôi ghi chú abc với nội dung xyz", res.Transcript);
        Assert.Equal("abc", res.Draft.NoteTitle);
        Assert.Equal("xyz", res.Draft.NoteContent);
        Assert.Null(res.Draft.NoteColor);
        Assert.Null(res.Draft.NoteExpiresAt);
        Assert.DoesNotContain(res.MissingFields, f => f.Required);
        Assert.Contains(res.MissingFields, f => f.Field == "noteExpiresAt" && !f.Required);
    }

    [Fact]
    public void Parse_CreateNoteWithoutContent_DoesNotGuessContentAndSuggestsIt()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "Tạo ghi chú Họp đồ án thứ sáu"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_note", res.Intent);
        Assert.Equal("Họp đồ án thứ sáu", res.Draft.NoteTitle);
        Assert.Null(res.Draft.NoteContent);
        Assert.Contains(res.MissingFields, f => f.Field == "noteContent" && !f.Required);
    }

    [Fact]
    public void Parse_CreateWalletPartial_DoesNotGuessCurrencyOrType()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "tạo ví đi du lịch số dư 5 triệu"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_wallet", res.Intent);
        Assert.Equal("đi du lịch", res.Draft.WalletName);
        Assert.Equal(5_000_000m, res.Draft.WalletInitialBalance);
        Assert.Null(res.Draft.WalletCurrency);
        Assert.Null(res.Draft.WalletType);
        Assert.Contains(res.MissingFields, f => f.Field == "walletType" && f.Required);
        Assert.Contains(res.MissingFields, f => f.Field == "walletCurrency" && f.Required);
    }

    [Fact]
    public void Parse_ShareNoteWithSpokenEmail_PreservesVerbatimTranscriptAndFillsEmail()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "chia sẻ ghi chú họp nhóm cho minhsi a còng gmail chấm com quyền chỉnh sửa",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Họp nhóm", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("share_note", res.Intent);
        Assert.Equal("chia sẻ ghi chú họp nhóm cho minhsi a còng gmail chấm com quyền chỉnh sửa", res.Transcript);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("minhsi@gmail.com", res.Draft.ShareUsernameOrEmail);
        Assert.Equal(3, res.Draft.NotePermission);
        Assert.Empty(res.MissingFields);
    }

    [Fact]
    public void Parse_ShareWalletWithoutRole_FlagsMissingRoleWithoutGuessing()
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "chia sẻ ví gia đình cho an.nguyen@gmail.com",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví gia đình", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("share_wallet", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal("an.nguyen@gmail.com", res.Draft.ShareUsernameOrEmail);
        Assert.Null(res.Draft.WalletRole);
        Assert.Contains(res.MissingFields, f => f.Field == "walletRole" && f.Required);
    }

    [Fact]
    public void Parse_UpdateNote_MatchesTargetAndLeavesUnspokenFieldsNull()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "sửa ghi chú Họp nhóm nội dung mới Chốt slide ngày mai",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Họp nhóm", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_note", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Null(res.Draft.NoteTitle);
        Assert.Equal("Chốt slide ngày mai", res.Draft.NoteContent);
    }

    [Fact]
    public void Parse_CreateTodo_ExtractsTitleWithoutGuessingPriority()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "thêm công việc Nộp báo cáo trong ghi chú Đồ án",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Đồ án", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("Nộp báo cáo", res.Draft.TodoTitle);
        Assert.Null(res.Draft.TodoPriority);
        Assert.Contains(res.MissingFields, f => f.Field == "todoPriority");
    }

    [Fact]
    public void Parse_CreateTransaction_ExtractsExpenseAmountAndDescription()
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "chi 50k tiền cà phê",
            CurrentPath = $"/wallets/{walletId}",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví tiền mặt", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_transaction", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal(2, res.Draft.TransactionType);
        Assert.Equal(50_000m, res.Draft.TransactionAmount);
        Assert.Equal("cà phê", res.Draft.TransactionDescription);
    }

    [Fact]
    public void Parse_CreateTransfer_ResolvesSourceAndDestinationWallets()
    {
        var fromId = Guid.NewGuid();
        var toId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "chuyển tiền 1 triệu từ ví Tiền mặt sang ví Tiết kiệm",
            Wallets =
            [
                new VoiceDraftTargetItem { Id = fromId, Name = "Tiền mặt", CanManage = true },
                new VoiceDraftTargetItem { Id = toId, Name = "Tiết kiệm", CanManage = true }
            ]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_transfer", res.Intent);
        Assert.Equal(fromId, res.Draft.FromWalletId);
        Assert.Equal(toId, res.Draft.ToWalletId);
        Assert.Equal(1_000_000m, res.Draft.TransferAmount);
    }

    [Fact]
    public void Parse_AddComment_ExtractsCommentAndTargetNote()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "bình luận vào ghi chú Đồ án là Đã xong phần giao diện",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Đồ án", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("add_comment", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("Đã xong phần giao diện", res.Draft.CommentContent);
    }

    [Fact]
    public void Parse_UpdateProfile_ExtractsOnlySpokenProfileFields()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "cập nhật hồ sơ họ tên Trần Minh Sĩ địa chỉ Tiền Giang"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_profile", res.Intent);
        Assert.Equal("Trần Minh Sĩ", res.Draft.ProfileFullName);
        Assert.Equal("Tiền Giang", res.Draft.ProfileAddress);
        Assert.Null(res.Draft.ProfileDateOfBirth);
    }

    [Theory]
    [InlineData("Xóa ghi chú lịch họp")]
    [InlineData("Xóa ví tiền mặt")]
    [InlineData("Xóa công việc nộp báo cáo")]
    [InlineData("Xóa giao dịch ăn trưa")]
    [InlineData("Hủy chia sẻ ghi chú")]
    [InlineData("Hãy xóa giúp tôi ghi chú này")]
    public void Parse_DeleteRequests_ReturnsUnsupportedWithCleanRefusalMessage(string transcript)
    {
        var req = new VoiceDraftRequest
        {
            Transcript = transcript
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("unsupported", res.Intent);
        Assert.Equal("Tôi không thể thực hiện công việc này.", res.Summary);
        Assert.Empty(res.Warnings);
        Assert.Empty(res.MissingFields);
    }

    [Fact]
    public void Parse_CreateNoteMentioningDeleteInTitle_StaysCreateNote()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "Tạo ghi chú nhớ xóa file tạm"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_note", res.Intent);
        Assert.Equal("nhớ xóa file tạm", res.Draft.NoteTitle);
    }

    [Fact]
    public void Parse_OpenWalletWithSpokenVietnameseDate_MatchesSlashDateWallet()
    {
        var walletId = Guid.NewGuid();
        var otherWalletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở ví 7 tháng 12",
            Wallets =
            [
                new VoiceDraftTargetItem { Id = otherWalletId, Name = "Ví chi tiêu", CanManage = true },
                new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }
            ]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("open_wallet", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal("Ví 7/12", res.Draft.TargetName);
    }

    [Fact]
    public void Parse_FindLatestTransaction_PicksNewestTransactionAcrossWallets()
    {
        var olderWalletId = Guid.NewGuid();
        var newerWalletId = Guid.NewGuid();
        var olderTxId = Guid.NewGuid();
        var newerTxId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "tìm giao dịch gần đây nhất",
            Wallets =
            [
                new VoiceDraftTargetItem { Id = olderWalletId, Name = "Ví cũ", CanManage = true },
                new VoiceDraftTargetItem { Id = newerWalletId, Name = "Ví chính", CanManage = true }
            ],
            Transactions =
            [
                new VoiceDraftTransactionItem
                {
                    Id = olderTxId,
                    WalletId = olderWalletId,
                    Description = "Ăn sáng",
                    Amount = 40_000m,
                    Type = 2,
                    TransactionDate = DateTime.UtcNow.AddDays(-3)
                },
                new VoiceDraftTransactionItem
                {
                    Id = newerTxId,
                    WalletId = newerWalletId,
                    Description = "Đổ xăng",
                    Amount = 100_000m,
                    Type = 2,
                    TransactionDate = DateTime.UtcNow.AddHours(-1)
                }
            ]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("find_transaction", res.Intent);
        Assert.True(res.Draft.FindLatest);
        Assert.Equal(newerTxId, res.Draft.TransactionId);
        Assert.Equal(newerWalletId, res.Draft.TargetId);
        Assert.Equal("Ví chính", res.Draft.TargetName);
    }

    [Theory]
    [InlineData("mở trang ví", "/wallets")]
    [InlineData("mở trang ghi chú", "/notes")]
    [InlineData("mở trang công việc", "/todos")]
    [InlineData("mở thùng rác", "/notes/trash")]
    [InlineData("mở hồ sơ", "/profile")]
    [InlineData("mở trang chủ", "/dashboard")]
    public void Parse_NavigateCommands_ReturnsExpectedRoute(string transcript, string expectedPath)
    {
        var res = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest { Transcript = transcript });

        Assert.Equal("navigate", res.Intent);
        Assert.Equal(expectedPath, res.Draft.NavigatePath);
    }

    [Fact]
    public void Parse_OpenNoteByName_ResolvesNoteId()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "mở ghi chú kiểm tra",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Kiểm tra cuối kỳ", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("open_note", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
    }

    [Fact]
    public void Parse_OpenTodoByTitle_ResolvesTodoAndParentNote()
    {
        var noteId = Guid.NewGuid();
        var todoId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "mở todo abc",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Công việc học tập", CanManage = true }],
            Todos = [new VoiceDraftTodoItem { Id = todoId, NoteId = noteId, Title = "abc cần nộp" }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("open_todo", res.Intent);
        Assert.Equal(todoId, res.Draft.TodoId);
        Assert.Equal(noteId, res.Draft.TargetId);
    }

    [Fact]
    public void Parse_OpenTodoNotInDatabase_DoesNotPickRandomTodoAndReportsNotFound()
    {
        var noteId = Guid.NewGuid();
        var otherTodoId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "mở công việc abc",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Ghi chú khác", CanManage = true }],
            Todos = [new VoiceDraftTodoItem { Id = otherTodoId, NoteId = noteId, Title = "Nộp bài thuyết trình" }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("open_todo", res.Intent);
        Assert.Null(res.Draft.TodoId);
        Assert.Null(res.Draft.TargetId);
        Assert.Equal("Không tìm thấy công việc \"abc\".", res.Summary);
        Assert.Contains(res.Warnings, w => w.Contains("abc"));
    }

    [Fact]
    public void Parse_OpenNoteNotInDatabase_ReportsNotFoundWithoutTargetId()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "mở ghi chú không tồn tại",
            Notes = [new VoiceDraftTargetItem { Id = Guid.NewGuid(), Name = "Họp nhóm", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("open_note", res.Intent);
        Assert.Null(res.Draft.TargetId);
        Assert.Equal("Không tìm thấy ghi chú \"không tồn tại\".", res.Summary);
    }

    [Fact]
    public void Parse_CompoundProfileOpenAndUpdateAddress_ExtractsAddressAndRoutesToUpdateProfile()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở trang hồ sơ và cập nhật địa chỉ Thành Tây Ninh"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_profile", res.Intent);
        Assert.Equal("Tây Ninh", res.Draft.ProfileAddress);
    }

    [Fact]
    public void Parse_CompoundProfileOpenAndUpdateNameAndSpokenDob_ExtractsAllFields()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở trang hồ sơ và cập nhật tên Nguyễn Văn An ngày sinh 15 tháng 8 năm 2002"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_profile", res.Intent);
        Assert.Equal("Nguyễn Văn An", res.Draft.ProfileFullName);
        Assert.Equal("2002-08-15", res.Draft.ProfileDateOfBirth);
    }

    [Fact]
    public void Parse_RestoreNoteInTrash_ResolvesTrashNoteForManualRestore()
    {
        var trashId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở thùng rác và khôi phục ghi chú sinh nhật năm",
            TrashNotes = [new VoiceDraftTargetItem { Id = trashId, Name = "Sinh nhật năm", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("restore_note", res.Intent);
        Assert.Equal(trashId, res.Draft.TargetId);
        Assert.Equal("/notes/trash", res.Draft.NavigatePath);
    }

    [Fact]
    public void Parse_RestoreNoteNotInTrash_ReturnsNullTargetAndNotFoundSummary()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở thùng rác và khôi phục ghi chú sinh nhật năm",
            TrashNotes = []
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("restore_note", res.Intent);
        Assert.Null(res.Draft.TargetId);
        Assert.Null(res.Draft.NavigatePath);
        Assert.Equal("Không tìm thấy ghi chú \"sinh nhật năm\" trong thùng rác.", res.Summary);
    }

    [Fact]
    public void Parse_CreateTodoForNamedNoteWithLaConnector_ExtractsTitleAndTargetNote()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "tạo công việc cho Ghi chú đi học là soạn tập",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Đi học", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("soạn tập", res.Draft.TodoTitle);
    }

    [Fact]
    public void Parse_CompoundOpenNoteAndCreateTodo_ExtractsTitleAndTargetNote()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "mở ghi chú đi học và tạo công việc soạn tập",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Đi học", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("soạn tập", res.Draft.TodoTitle);
    }

    [Theory]
    [InlineData("mở ví 7 tháng 12 và tạo giao dịch chi ăn bánh mochi dẻo 39.000")]
    [InlineData("mợ với 7 tháng 12 và tạo giao dịch chi ăn bánh mochi dẻo 39.000")]
    public void Parse_CompoundWalletAndCreateExpenseWithDescriptionBeforeAmount_ExtractsAllFields(string transcript)
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = transcript,
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_transaction", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal(2, res.Draft.TransactionType);
        Assert.Equal(39_000m, res.Draft.TransactionAmount);
        Assert.Equal("ăn bánh mochi dẻo", res.Draft.TransactionDescription);
    }

    [Fact]
    public void Parse_CreateIncomeBeforeAmountIntoNamedWallet_ExtractsAllFields()
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "tạo giao dịch thu tiền thưởng 2 triệu vào ví chính",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví chính", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_transaction", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal(1, res.Draft.TransactionType);
        Assert.Equal(2_000_000m, res.Draft.TransactionAmount);
        Assert.Equal("tiền thưởng", res.Draft.TransactionDescription);
    }

    [Fact]
    public void Parse_PinAndUnpinNote_RoutesToPinNoteInsteadOfCreateNoteOrDelete()
    {
        var noteId = Guid.NewGuid();
        var notes = new List<VoiceDraftTargetItem>
        {
            new() { Id = noteId, Name = "Sinh nhật 5", CanManage = true }
        };

        var pinRes = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "ghim ghi chú sinh nhật 5",
            Notes = notes
        });
        Assert.Equal("pin_note", pinRes.Intent);
        Assert.True(pinRes.Draft.NotePinAction);
        Assert.Equal(noteId, pinRes.Draft.TargetId);
        Assert.Equal("/notes", pinRes.Draft.NavigatePath);

        var unpinRes = VoiceDraftFallbackParser.Parse(new VoiceDraftRequest
        {
            Transcript = "bỏ ghim ghi chú sinh nhật 5",
            Notes = notes
        });
        Assert.Equal("pin_note", unpinRes.Intent);
        Assert.False(unpinRes.Draft.NotePinAction);
        Assert.Equal(noteId, unpinRes.Draft.TargetId);
    }

    [Fact]
    public void Parse_UpdateNoteTitleAndContentWithTieuDePrefix_ExtractsCleanTitleAndContent()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "sửa tiêu đề ghi chú sinh nhật 5 thành ABC và nội dung là 1 2 3",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Sinh nhật 5", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_note", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.Equal("ABC", res.Draft.NoteTitle);
        Assert.Equal("1 2 3", res.Draft.NoteContent);
    }

    [Fact]
    public void Parse_UpdateWalletTitle_ResolvesWalletAndExtractsNewName()
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "sửa tiêu đề ví 7 tháng 12 thành ví a b c",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("update_wallet", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal("ví a b c", res.Draft.WalletName);
    }

    [Fact]
    public void Parse_CreateWalletWithoutOptionalFields_HasNoRequiredInitialBalanceError()
    {
        var req = new VoiceDraftRequest
        {
            Transcript = "tạo ví du lịch loại Personal tiền tệ VND"
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_wallet", res.Intent);
        Assert.DoesNotContain(res.MissingFields, f => f.Required);
        Assert.Contains(res.MissingFields, f => f.Field == "walletInitialBalance" && !f.Required);
    }

    [Theory]
    [InlineData("Xem danh sách thành viên của ví 7 tháng 12", "members")]
    [InlineData("Xem danh sách chuyển tiền của ví 7 tháng 12", "transfers")]
    [InlineData("Xem lịch sử hoạt động của ví 7 tháng 12", "audit")]
    public void Parse_WalletSettingsTabs_NavigatesToWalletSettingsWithCorrectTab(string transcript, string expectedTab)
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = transcript,
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("navigate", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal(expectedTab, res.Draft.WalletSettingsTab);
        Assert.Equal($"/wallets/{walletId}/settings?tab={expectedTab}", res.Draft.NavigatePath);
    }

    [Fact]
    public void Parse_ViewWalletReportWithSpokenDateRange_ExtractsIsoDates()
    {
        var walletId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "Xem Báo cáo thu chi theo tháng từ ngày 1 tháng 1 năm 2026 đến ngày 12 tháng 12 năm 2016",
            Wallets = [new VoiceDraftTargetItem { Id = walletId, Name = "Ví 7/12", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("view_wallet_report", res.Intent);
        Assert.Equal(walletId, res.Draft.TargetId);
        Assert.Equal("2026-01-01", res.Draft.ReportFromDate);
        Assert.Equal("2016-12-12", res.Draft.ReportToDate);
    }

    [Fact]
    public void Parse_CreateTodoWithVietnameseOrdinals_SplitsIntoTodoItems()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "Mở ghi chú làm bánh và thêm công việc công việc Thứ nhất là nhồi bột công việc thứ hai là để bột nảy công việc thứ ba là làm nóng nồi Vậy thứ tư là nướng",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Làm bánh", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.NotNull(res.Draft.TodoItems);
        Assert.Equal(4, res.Draft.TodoItems!.Count);
        Assert.Equal("nhồi bột", res.Draft.TodoItems[0].Title);
        Assert.Equal("để bột nảy", res.Draft.TodoItems[1].Title);
        Assert.Equal("làm nóng nồi", res.Draft.TodoItems[2].Title);
        Assert.Equal("nướng", res.Draft.TodoItems[3].Title);
        Assert.All(res.Draft.TodoItems, item =>
        {
            Assert.Null(item.Priority);
            Assert.Null(item.DueDate);
        });
    }

    [Fact]
    public void Parse_CreateTodoWithNumberedList_SplitsIntoTodoItems()
    {
        var noteId = Guid.NewGuid();
        var req = new VoiceDraftRequest
        {
            Transcript = "thêm công việc vào ghi chú Đồ án: 1. viết báo cáo 2. làm slide 3. quay demo",
            Notes = [new VoiceDraftTargetItem { Id = noteId, Name = "Đồ án", CanManage = true }]
        };

        var res = VoiceDraftFallbackParser.Parse(req);

        Assert.Equal("create_todo", res.Intent);
        Assert.Equal(noteId, res.Draft.TargetId);
        Assert.NotNull(res.Draft.TodoItems);
        Assert.Equal(3, res.Draft.TodoItems!.Count);
        Assert.Equal("viết báo cáo", res.Draft.TodoItems[0].Title);
        Assert.Equal("làm slide", res.Draft.TodoItems[1].Title);
        Assert.Equal("quay demo", res.Draft.TodoItems[2].Title);
    }
}
