using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Application.Inventories;

internal class PlayerBalanceService(
    IPlayerRepository playerRepository,
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IPlayerBalanceService
{
    public async Task<PlayerBalances> GetAsync(long userId) =>
        BalancesOf(await playerRepository.GetByNumberAsync(IdOf(userId).AccountNumber) ?? throw NotFound(userId));

    public Task<PlayerBalances> SetNameAsync(long userId, string? expectedName, string name) =>
        EditAsync(userId, player => player.EditName(expectedName, name));

    public Task<PlayerBalances> SetStaminaAsync(long userId, bool isEvent, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditStamina(isEvent, edit, masterDataProvider, timeProvider.GetUtcNow()));

    public Task<PlayerBalances> SetLucreAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditLucre(edit));

    public Task<PlayerBalances> SetFreeCrystalsAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditFreeCrystals(edit));

    public Task<PlayerBalances> SetSpellShardsAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditSpellShards(edit));

    public Task<PlayerBalances> SetLoginDaysAsync(long userId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditLoginDays(edit, masterDataProvider));

    public Task<PlayerBalances> SetTraderPointsAsync(long userId, long masterLotteryPointItemId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditTraderPoints(masterLotteryPointItemId, edit, masterDataProvider));

    public Task<PlayerBalances> SetEventPointsAsync(long userId, long masterPointId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditEventPoints(masterPointId, edit, masterDataProvider));

    public Task<PlayerBalances> SetInventoryItemAsync(long userId, long masterItemId, BalanceEdit edit) =>
        EditAsync(userId, player => player.EditInventoryItem(masterItemId, edit, masterDataProvider));

    private static UserId IdOf(long userId) => UserId.From(userId) ?? throw NotFound(userId);

    private static GameException NotFound(long userId) => new(GameErrorType.PlayerNotFound, $"No player has user id {userId}.");

    private async Task<PlayerBalances> EditAsync(long userId, Func<Player, bool> edit)
    {
        var (balances, saved) = await playerChanges.ApplyAsync(
            IdOf(userId),
            player =>
            {
                var isChanged = edit(player);

                return (Balances: BalancesOf(player), IsChanged: isChanged);
            },
            result => result.IsChanged);

        return saved ? balances with { PlayerVersion = balances.PlayerVersion + 1 } : balances;
    }

    private PlayerBalances BalancesOf(Player player)
    {
        var now = timeProvider.GetUtcNow();
        var status = player.StatusAt(now, masterDataProvider);

        return new PlayerBalances(
            player.UserId.Value,
            player.AccountName,
            player.Points.Of(Balances.LucrePointId).Quantity,
            player.Gems,
            [
                .. masterDataProvider.LotteryPointItems.Select(item => new TraderPointBalance(
                    item.MasterLotteryPointItemId,
                    item.ReleaseLabel,
                    player.Items.Of(item.MasterLotteryPointItemId).Quantity,
                    player.Items.LimitOf(item.MaxLimit),
                    item.IsEarnedAt(now, player.Region))),
            ],
            [
                .. masterDataProvider.InventoryItems.Select(item => new InventoryItemBalance(
                    item.MasterItemId,
                    player.Items.Of(item.MasterItemId).Quantity,
                    player.Items.LimitOf(item.MaxLimit),
                    item.Release.IsOpenAt(now, player.Region))),
            ])
        {
            SpellShards = player.Points.Of(Balances.SpellShardPointId).Quantity,
            LoginDays = player.LoginDays(masterDataProvider),
            Stamina = status.Stamina.Quantity,
            EventStamina = status.EventStamina.Quantity,
            StaminaLimit = StaminaBars.CeilingOf(false, masterDataProvider),
            EventStaminaLimit = StaminaBars.CeilingOf(true, masterDataProvider),
            EventPoints =
            [
                .. masterDataProvider.EventPoints.Select(point => new EventPointBalance(
                    point.MasterPointId,
                    player.Points.Of(point.MasterPointId).Quantity,
                    Balances.PointLimit,
                    point.IsSpendableAt(now, player.Region))),
            ],
            PlayerVersion = player.Version,
        };
    }
}
