using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const long WelcomePrimmCharacterId = 600210202002;

    public const long WelcomePrimmRewardGroupId = 420051000022;

    private static readonly (long GroupId, Reward Expected)[] LaunchBonuses =
    [
        (420051000020, new(RewardType.Gem, 0, 800)),
        (420051000021, new(RewardType.Gem, 0, 900)),
        (420051000023, new(RewardType.Gem, 0, 1000)),
        (420051000024, new(RewardType.MemoryGem, 4001111009, 1)),
        (420051000025, new(RewardType.Character, 600270001004, 1)),
        (420051000026, new(RewardType.Character, 600270019004, 1)),
        (420051000027, new(RewardType.Item, 1070001, 100)),
    ];

    public bool LaunchBonusesIssued { get; private set; }

    public bool ReceiveLaunchBonuses(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (LaunchBonusesIssued)
        {
            return false;
        }

        List<Reward> rewards = [];
        foreach (var (groupId, expected) in LaunchBonuses)
        {
            var rows = masterDataProvider.QuestRewardsOf(groupId);
            if (rows.Count != 1 || rows[0].Reward != expected)
            {
                return false;
            }

            rewards.Add(rows[0].Reward);
        }

        Grant(rewards, 0, masterDataProvider, now);
        LaunchBonusesIssued = true;
        return true;
    }

    public bool PrimmWelcomeGiftIssued { get; private set; }

    public bool ReceivePrimmWelcomeGift(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (PrimmWelcomeGiftIssued)
        {
            return false;
        }

        var reward = masterDataProvider.QuestRewardsOf(WelcomePrimmRewardGroupId)
            .FirstOrDefault(row => row.RewardType == RewardType.Character && row.RewardItemId == WelcomePrimmCharacterId && row.Quantity > 0);
        if (reward is null)
        {
            return false;
        }

        if (!HasCharacter(WelcomePrimmCharacterId)
            && !GiftsAt(now).Any(gift => gift.RewardType == RewardType.Character && gift.ItemId == WelcomePrimmCharacterId))
        {
            Grant([reward.Reward], 0, masterDataProvider, now);
        }

        PrimmWelcomeGiftIssued = true;
        return true;
    }
}
