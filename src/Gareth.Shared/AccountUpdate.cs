namespace Gareth.Shared;

public sealed record AccountUpdate(
    long ExpectedVersion, string? Name, int? Gems, int? Lucre, int? Stamina, int? EventStamina,
    int? ReleaseCelebrationHarvestTokens = null);
