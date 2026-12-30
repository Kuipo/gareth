namespace Gareth.Domain.Players;

public sealed record AccountEdit(
    long ExpectedVersion, string? Name, int? Gems, int? Lucre, int? Stamina, int? EventStamina,
    int? ReleaseCelebrationHarvestTokens = null);
