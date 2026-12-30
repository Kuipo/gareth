using Gareth.Domain.Players;

namespace Gareth.Application.Operations;

public interface IAccountEditorService
{
    Task<AccountState> GetAsync(string userId);

    Task<AccountState> UpdateAsync(string userId, AccountEdit edit);
}
