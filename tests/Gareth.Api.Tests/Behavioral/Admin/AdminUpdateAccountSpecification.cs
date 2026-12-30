using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminUpdateAccountSpecification : IDisposable
{
    private readonly AccountEditorScenario _scenario = new();
    private TestAccountUpdate _update = new(7, "Rion", 10000, 50000, 99, 80);

    public void Dispose() => _scenario.Dispose();

    [Fact(DisplayName = "Admin update account should save editable values together and preserve the rest of the player")]
    public async Task Test1()
    {
        When("I save all account values");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect the saved values and new version");
        var account = await response.ReadContentAsAsync<TestAccountDetails>();
        account.Should().Be(new TestAccountDetails(1000001, 8, "Rion", 10000, 50000, 99, 80, 999, 999, 999999999, 999999999, 0, 10000));

        Then("I expect unrelated profile values, currencies and stamina recovery counts to stay intact");
        _scenario.Player!.Comment.Should().Be("Keep this profile");
        _scenario.Player.Gender.Should().Be(2);
        _scenario.Player.Points.Should().Contain(point => point.MasterId == 999 && point.Quantity == 15);
        _scenario.Player.Stamina!.RecoveryCountByGem.Should().Be(2);
        _scenario.Player.EventStamina!.RecoveryCountByItem.Should().Be(3);
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin update account should preserve fields omitted from an edit")]
    public async Task Test2()
    {
        Given("only spirit crystals are edited and boost items are present");
        _update = new(7, null, 500, null, null, null);
        _scenario.Player = _scenario.Player! with { Items = [new() { MasterId = 1100004, Quantity = 12 }, new() { MasterId = 1100001, Quantity = 8 }] };
        var before = _scenario.Player!;

        When("I save the edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect only crystals and the version to change");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        _scenario.Player.Should().BeEquivalentTo(before with { Gems = 500, Version = 8 });
    }

    [Theory(DisplayName = "Admin update account should refuse out of range values for ")]
    [InlineData("crystals below zero", -1, null, null, null, "Spirit crystals must be between 0 and 999999999.")]
    [InlineData("crystals above the limit", 1000000000, null, null, null, "Spirit crystals must be between 0 and 999999999.")]
    [InlineData("lucre below zero", null, -1, null, null, "Lucre must be between 0 and 999999999.")]
    [InlineData("lucre above the limit", null, 1000000000, null, null, "Lucre must be between 0 and 999999999.")]
    [InlineData("stamina below zero", null, null, -1, null, "Stamina must be between 0 and 999.")]
    [InlineData("stamina above the limit", null, null, 1000, null, "Stamina must be between 0 and 999.")]
    [InlineData("event stamina below zero", null, null, null, -1, "Event stamina must be between 0 and 999.")]
    [InlineData("event stamina above the limit", null, null, null, 1000, "Event stamina must be between 0 and 999.")]
    public async Task Test3(string _, int? gems, int? lucre, int? stamina, int? eventStamina, string detail)
    {
        Given("an out of range value");
        _update = new(7, "Changed", gems, lucre, stamina, eventStamina);
        var before = _scenario.Player;

        When("I save the edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect the invalid edit error and no saved changes");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("AccountEditInvalid", "The account values are invalid.", detail);
        _scenario.Player.Should().BeSameAs(before);
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin update account should refuse stale edits instead of overwriting gameplay")]
    public async Task Test4()
    {
        Given("the account has changed since the editor loaded");
        _update = _update with { ExpectedVersion = 6 };

        When("I save the stale edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect a conflict message and no save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("AccountEditConflict",
            "The account changed while you were editing it. Reload its values and try again.");
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin update account should detect gameplay changes that race with a save")]
    public async Task Test5()
    {
        Given("gameplay saves between the editor reading and saving the player");
        _scenario.DatabaseMock.Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback(() => _scenario.Player = _scenario.Player! with { Version = 8, Gems = 75 })
            .ReturnsAsync(DocumentSave.Conflict);

        When("I save the edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect a conflict and the gameplay balance preserved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("AccountEditConflict",
            "The account changed while you were editing it. Reload its values and try again.");
        _scenario.Player!.Gems.Should().Be(75);
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin update account should require the admin key")]
    public async Task Test6()
    {
        When("I save without the admin key");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update, authorized: false);

        Then("I expect unauthorized and no save");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin update account should refuse names containing control characters")]
    public async Task Test7()
    {
        Given("a name with a newline");
        _update = _update with { Name = "Rion\nOther" };

        When("I save the edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect an invalid edit error and no save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("AccountEditInvalid", "The account values are invalid.",
            "The player name cannot contain control characters.");
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin update account should accept zero balances and trim a player name")]
    public async Task Test8()
    {
        Given("all balances set to zero and a name with surrounding spaces");
        _update = new(7, " Rion ", 0, 0, 0, 0);

        When("I save the edit");
        var response = await _scenario.SendAsync(HttpMethod.Put, update: _update);

        Then("I expect zero balances and the trimmed name");
        var account = await response.ReadContentAsAsync<TestAccountDetails>();
        account.Should().Be(new TestAccountDetails(1000001, 8, "Rion", 0, 0, 0, 0, 999, 999, 999999999, 999999999, 0, 10000));
    }
}
