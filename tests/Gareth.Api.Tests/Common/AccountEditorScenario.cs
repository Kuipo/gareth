using System.Net.Http.Json;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Common;

internal sealed class AccountEditorScenario : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly HttpClient _client;

    public Mock<IGameDatabaseProvider> DatabaseMock { get; }

    public PlayerDataModel Player { get; private set; } = new()
    {
        Number = 1,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Name = "Quilta",
        Comment = "Keep this",
        Gems = 50,
        Stamina = new() { Quantity = 30, LastUpdatedAt = Defaults.UtcNowUnixSeconds, RecoveryCountByGem = 2 },
        EventStamina = new() { Quantity = 40, LastUpdatedAt = Defaults.UtcNowUnixSeconds, RecoveryCountByItem = 3 },
    };

    public AccountEditorScenario()
    {
        DatabaseMock = _context.MockSignedRequests().Database;
        DatabaseMock.MockPlayerStore(() => Player, saved => Player = saved);
        var master = _context.Mock<IMasterDataProvider>();
        master.Setup(data => data.DefineValueOf(Defines.StaminaMaxRecoveryCount)).Returns(999);
        master.Setup(data => data.DefineValueOf(Defines.EventStaminaMaxRecoveryCount)).Returns(500);
        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    public async Task<HttpResponseMessage> SetAsync<T>(string field, T change)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/admin/accounts/1000001/{field}") { Content = JsonContent.Create(change) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
