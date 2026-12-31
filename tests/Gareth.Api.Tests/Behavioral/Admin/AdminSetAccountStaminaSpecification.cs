using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountStaminaSpecification : IDisposable
{
    private readonly AccountEditorScenario _scenario = new();

    public void Dispose() => _scenario.Dispose();

    [Fact(DisplayName = "Admin set account stamina should preserve recovery counters and other balances when saving")]
    public async Task Test1()
    {
        When("I set one stamina balance");
        var response = await _scenario.SetAsync("stamina", new TestAccountBalanceChange { ExpectedAmount = 30, Amount = 999 });

        Then("I expect the updated summary and only the selected quantity changed");
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        (account!.Stamina, account.EventStamina, account.StaminaLimit, account.EventStaminaLimit).Should().Be((999, 40, 999, 500));
        (_scenario.Player.Stamina!.Quantity, _scenario.Player.EventStamina!.Quantity).Should().Be((999, 40));
        _scenario.Player.Stamina.RecoveryCountByGem.Should().Be(2);
        _scenario.Player.EventStamina.RecoveryCountByItem.Should().Be(3);
        _scenario.Player.Gems.Should().Be(50);
    }

    [Theory(DisplayName = "Admin set account stamina should avoid a write for ")]
    [InlineData("stale stamina", 29, 50, HttpStatusCode.Conflict)]
    [InlineData("unchanged stamina", 30, 30, HttpStatusCode.OK)]
    public async Task Test2(string _, int expected, int amount, HttpStatusCode status)
    {
        When("I submit the stamina balance");
        var response = await _scenario.SetAsync("stamina", new TestAccountBalanceChange { ExpectedAmount = expected, Amount = amount });

        Then("I expect the result without saving");
        response.ShouldHaveStatusCode(status);
        _scenario.DatabaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }
}
