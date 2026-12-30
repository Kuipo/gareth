using Gareth.Domain.Players;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AccountEditorMapping
{
    public static AccountEdit ToEdit(this AccountUpdate update) => new(
        update.ExpectedVersion, update.Name, update.Gems, update.Lucre, update.Stamina, update.EventStamina,
        update.ReleaseCelebrationHarvestTokens);

    public static AccountDetails ToDetails(this AccountState account) => new(
        account.UserId, account.Version, account.Name, account.Gems, account.Lucre,
        account.Stamina, account.EventStamina, account.StaminaLimit, account.EventStaminaLimit, account.GemLimit, account.LucreLimit,
        account.ReleaseCelebrationHarvestTokens, account.ReleaseCelebrationHarvestTokenLimit);
}
