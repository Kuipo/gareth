using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Operations;

internal class AccountEditorService(
    IPlayerRepository playerRepository,
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IAccountEditorService
{
    public async Task<AccountState> GetAsync(string userId)
    {
        var player = await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);
        return player.AccountStateAt(masterDataProvider, timeProvider.GetUtcNow());
    }

    public async Task<AccountState> UpdateAsync(string userId, AccountEdit edit)
    {
        await playerChanges.ApplyAsync(UserId.Parse(userId), player => player.EditAccount(edit, masterDataProvider, timeProvider.GetUtcNow()));
        return await GetAsync(userId);
    }
}
