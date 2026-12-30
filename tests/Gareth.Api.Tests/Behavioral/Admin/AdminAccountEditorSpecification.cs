using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminAccountEditorSpecification : IDisposable
{
    private readonly AccountEditorScenario _scenario = new();

    public void Dispose() => _scenario.Dispose();

    [Fact(DisplayName = "Admin account editor should return current balances and limits without saving the player")]
    public async Task Test1()
    {
        When("I read the account values");
        var response = await _scenario.SendAsync(HttpMethod.Get);

        Then("I expect the values, version and limits");
        var account = await response.ReadContentAsAsync<TestAccountDetails>();
        account.Should().Be(new TestAccountDetails(1000001, 7, "Quilta", 100, 200, 30, 40, 999, 999, 999999999, 999999999, 0, 10000));
        _scenario.DatabaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin account editor should refuse a player that does not exist")]
    public async Task Test2()
    {
        Given("the player has not enrolled");
        _scenario.Player = null;

        When("I read the account values");
        var response = await _scenario.SendAsync(HttpMethod.Get);

        Then("I expect the player not found error");
        response.ShouldBeNotFound();
    }

    [Fact(DisplayName = "Admin account editor should refuse an invalid player id")]
    public async Task Test3()
    {
        When("I read an invalid player id");
        var response = await _scenario.SendAsync(HttpMethod.Get, "not-an-id");

        Then("I expect the invalid player id error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("PlayerIdInvalid",
            "The supplied player id is invalid. It must be a decimal user id.");
    }

    [Fact(DisplayName = "Admin account editor should require the admin key")]
    public async Task Test4()
    {
        When("I read the account without the admin key");
        var response = await _scenario.SendAsync(HttpMethod.Get, authorized: false);

        Then("I expect unauthorized and no player lookup");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
        _scenario.DatabaseMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }
}
