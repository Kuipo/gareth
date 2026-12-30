using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountEventStaminaSpecification : IDisposable
{
    private readonly AccountEditorScenario _scenario = new();

    public void Dispose() => _scenario.Dispose();

    [Fact(DisplayName = "Admin set account event stamina should preserve recovery counters and other balances when saving")]
    public async Task Test1()
    {
        When("I set one stamina balance");
        var response = await _scenario.SetAsync("event-stamina", new TestAccountBalanceChange { ExpectedAmount = 40, Amount = 0 });

        Then("I expect the updated summary and only the selected quantity changed");
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        (account!.Stamina, account.EventStamina, account.StaminaLimit, account.EventStaminaLimit).Should().Be((30, 0, 999, 500));
        (_scenario.Player.Stamina!.Quantity, _scenario.Player.EventStamina!.Quantity).Should().Be((30, 0));
        _scenario.Player.Stamina.RecoveryCountByGem.Should().Be(2);
        _scenario.Player.EventStamina.RecoveryCountByItem.Should().Be(3);
        _scenario.Player.Gems.Should().Be(50);
    }

    [Theory(DisplayName = "Admin set account event stamina should reject event stamina of ")]
    [InlineData(-1)]
    [InlineData(501)]
    public async Task Test2(int amount)
    {
        When("I submit an invalid event stamina balance");
        var response = await _scenario.SetAsync("event-stamina", new TestAccountBalanceChange { ExpectedAmount = 40, Amount = amount });

        Then("I expect a validation error without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("StaminaBalanceInvalid", "Stamina must be a whole number within its recovery limit.");
        _scenario.DatabaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }
}
