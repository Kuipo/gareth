using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public AccountState AccountStateAt(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var status = StatusAt(now, masterDataProvider);
        return new AccountState(
            UserId.Value, Version, Profile.Name, Gems, Points.Of(Balances.LucrePointId).Quantity,
            status.Stamina.Quantity, status.EventStamina.Quantity,
            StaminaBars.CeilingOf(false, masterDataProvider), StaminaBars.CeilingOf(true, masterDataProvider),
            Wallet.GemLimit, Balances.PointLimit,
            Items.Of(Balances.ReleaseCelebrationHarvestTokenItemId).Quantity, ReleaseCelebrationTokenLimit(masterDataProvider));
    }

    public void EditAccount(AccountEdit edit, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (edit.ExpectedVersion != Version)
        {
            throw new GameException(GameErrorType.AccountEditConflict);
        }

        ValidateAccountValue(edit.Gems, Wallet.GemLimit, "Spirit crystals");
        ValidateAccountValue(edit.Lucre, Balances.PointLimit, "Lucre");
        ValidateAccountValue(edit.ReleaseCelebrationHarvestTokens, ReleaseCelebrationTokenLimit(masterDataProvider), "Release Celebration Harvest tokens");
        ValidateAccountValue(edit.Stamina, StaminaBars.CeilingOf(false, masterDataProvider), "Stamina");
        ValidateAccountValue(edit.EventStamina, StaminaBars.CeilingOf(true, masterDataProvider), "Event stamina");
        if (edit.Name?.Any(char.IsControl) == true)
        {
            throw new GameException(GameErrorType.AccountEditInvalid, "The player name cannot contain control characters.");
        }

        _wallet.SetBalances(edit.Gems, edit.Lucre, edit.ReleaseCelebrationHarvestTokens);
        if (edit.Stamina is { } stamina)
        {
            _staminaBars.SetQuantity(false, stamina, Rank.Level, Region, masterDataProvider, now);
        }

        if (edit.EventStamina is { } eventStamina)
        {
            _staminaBars.SetQuantity(true, eventStamina, Rank.Level, Region, masterDataProvider, now);
        }

        UpdateProfile(edit.Name?.Trim(), null, null, null);
    }

    private static void ValidateAccountValue(int? value, int limit, string label)
    {
        if (value is < 0 || value > limit)
        {
            throw new GameException(GameErrorType.AccountEditInvalid, $"{label} must be between 0 and {limit}.");
        }
    }

    private static int ReleaseCelebrationTokenLimit(IMasterDataProvider masterDataProvider) =>
        Math.Clamp(masterDataProvider.LotteryPointItems.FirstOrDefault(item =>
            item.MasterLotteryPointItemId == Balances.ReleaseCelebrationHarvestTokenItemId)?.MaxLimit ?? 0, 0, Balances.ItemLimit);
}
