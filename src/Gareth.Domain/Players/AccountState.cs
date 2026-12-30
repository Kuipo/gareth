namespace Gareth.Domain.Players;

public sealed record AccountState(
    long UserId, long Version, string Name, int Gems, int Lucre,
    int Stamina, int EventStamina, int StaminaLimit, int EventStaminaLimit, int GemLimit, int LucreLimit,
    int ReleaseCelebrationHarvestTokens, int ReleaseCelebrationHarvestTokenLimit);
