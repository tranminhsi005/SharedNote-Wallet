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
}
