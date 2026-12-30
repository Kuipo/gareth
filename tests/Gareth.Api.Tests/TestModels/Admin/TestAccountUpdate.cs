namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountUpdate(
    long ExpectedVersion, string? Name, int? Gems, int? Lucre, int? Stamina, int? EventStamina,
    int? ReleaseCelebrationHarvestTokens = null);
