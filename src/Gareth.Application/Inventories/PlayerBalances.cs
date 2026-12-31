namespace Gareth.Application.Inventories;

public sealed record PlayerBalances(
    long UserId,
    string? Name,
    int Lucre,
    int FreeCrystals,
    IReadOnlyList<TraderPointBalance> TraderPoints,
    IReadOnlyList<InventoryItemBalance> InventoryItems)
{
    public IReadOnlyList<EventPointBalance> EventPoints { get; init; } = [];

    public int SpellShards { get; init; }

    public int LoginDays { get; init; }

    public int Stamina { get; init; }

    public int EventStamina { get; init; }

    public int StaminaLimit { get; init; }

    public int EventStaminaLimit { get; init; }

    public long PlayerVersion { get; init; }
}
