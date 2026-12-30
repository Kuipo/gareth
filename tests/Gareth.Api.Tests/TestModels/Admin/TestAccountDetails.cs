namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountDetails(
    long UserId, long Version, string Name, int Gems, int Lucre,
    int Stamina, int EventStamina, int StaminaLimit, int EventStaminaLimit, int GemLimit, int LucreLimit,
    int ReleaseCelebrationHarvestTokens, int ReleaseCelebrationHarvestTokenLimit);
