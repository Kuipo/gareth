using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Common;

internal sealed class AccountEditorScenario : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());

    public AccountEditorScenario()
    {
        DatabaseMock = _context.MockSignedRequests().Database;
        DatabaseMock.MockPlayerStore(() => Player, saved => Player = saved with { Version = saved.Version + 1 });
        var masterDataProviderMock = _context.Mock<IMasterDataProvider>();
        masterDataProviderMock.Setup(a => a.DefineValueOf(Defines.StaminaMaxRecoveryCount)).Returns(999);
        masterDataProviderMock.Setup(a => a.DefineValueOf(Defines.EventStaminaMaxRecoveryCount)).Returns(999);
        masterDataProviderMock.Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>())).Returns(50);
        masterDataProviderMock.Setup(a => a.LotteryPointItems).Returns([new LotteryPointItemMasterInfo(6007002001, 6001002001, 10000)]);
        Client = _context.CreateClient();
    }

    public PlayerDataModel? Player { get; set; } = new()
    {
        Number = Defaults.AccountNumber,
        Version = 7,
        Name = "Quilta",
        Comment = "Keep this profile",
        Gender = 2,
        Region = "us",
        RankLevel = 1,
        Lotteries = [new() { MasterLotteryId = 6002000101, RegisteredAt = Defaults.RegisteredAtUnixSeconds, LastDrawAt = Defaults.RegisteredAtUnixSeconds }],
        Gems = 100,
        Points = [new() { MasterId = 401010001, Quantity = 200 }, new() { MasterId = 999, Quantity = 15 }],
        Stamina = new() { Quantity = 30, LastUpdatedAt = Defaults.UtcNowUnixSeconds, RecoveryCountByGem = 2 },
        EventStamina = new() { Quantity = 40, LastUpdatedAt = Defaults.UtcNowUnixSeconds, RecoveryCountByItem = 3 },
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public Mock<IGameDatabaseProvider> DatabaseMock { get; }

    public HttpClient Client { get; }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string userId = Defaults.PlayerId, TestAccountUpdate? update = null, bool authorized = true)
    {
        using var request = new HttpRequestMessage(method, $"/admin/accounts/{userId}/editor")
        {
            Content = update is null ? null : JsonContent.Create(update),
        };
        if (authorized)
        {
            request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        }

        return await Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public void Dispose() => _context.Dispose();
}
