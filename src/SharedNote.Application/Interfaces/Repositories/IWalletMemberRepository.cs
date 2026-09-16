using SharedNote.Domain.Entities;

namespace SharedNote.Application.Interfaces.Repositories;

public interface IWalletMemberRepository
{
    Task<WalletMember?> GetAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<List<WalletMember>> GetByWalletIdAsync(
        Guid walletId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid walletId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WalletMember member,
        CancellationToken cancellationToken = default);

    void Remove(WalletMember member);
}