using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class ProfileFieldsTests : BunitContext
{
    private static readonly AccountDetails Original = new(1000002, 7, "Quilta", 100, 200, 30, 40, 999, 999, 999999999, 999999999, 0, 10000);
    private static readonly AccountUpdate Empty = new(7, null, null, null, null, null);

    [Theory(DisplayName = "Profile fields should save only the selected balance for ")]
    [InlineData("Stamina")]
    [InlineData("Event stamina")]
    public void Test1(string field)
    {
        Given("a player with one proposed balance");
        var updates = new List<AccountUpdate>();
        var cut = Show((_, update) =>
        {
            updates.Add(update);
            return Task.FromResult(Original with { Version = 8 });
        });
        cut.Type($"New {field} balance", "123");

        When("I save this balance");
        cut.Press($"Save {field}");

        Then("I expect the corresponding change alone");
        updates.Should().ContainSingle().Which.Should().Be(field switch
        {
            "Stamina" => Empty with { Stamina = 123 },
            _ => Empty with { EventStamina = 123 },
        });
        cut.Status.Should().Contain("123");
    }

    [Fact(DisplayName = "Profile fields should show the saved player name without submitting pending stamina")]
    public void Test2()
    {
        Given("a pending stamina change and a new name");
        var updates = new List<AccountUpdate>();
        var cut = Show((_, update) =>
        {
            updates.Add(update);
            return Task.FromResult(Original with { Name = "Rion", Version = 8 });
        });
        cut.Type("New Stamina balance", "72");
        cut.Type("New player name", " Rion ");

        When("I save the name");
        cut.Press("Save player name");

        Then("I expect the trimmed name and pending stamina");
        updates.Should().ContainSingle().Which.Should().Be(Empty with { Name = " Rion " });
        cut.Field("New player name").Value.Should().Be("Rion");
        cut.Field("New Stamina balance").Value.Should().Be("72");
        cut.Status.Should().Contain("Player name saved");
    }

    [Theory(DisplayName = "Profile fields should reject an excessive quantity for ")]
    [InlineData("Stamina")]
    [InlineData("Event stamina")]
    public void Test3(string field)
    {
        Given("a stamina balance above its limit");
        var cut = Show((_, _) => throw new InvalidOperationException());
        cut.Type($"New {field} balance", "100000");

        When("I submit the balance");
        cut.Press($"Save {field}");

        Then("I expect the stamina limit in the validation message");
        cut.Alert.Should().Contain("999");
    }

    [Fact(DisplayName = "Profile fields should explain a rejected name edit")]
    public void Test4()
    {
        Given("an outdated name edit");
        var cut = Show((_, _) => throw new HttpRequestException("Account changed.", null, HttpStatusCode.BadRequest));
        cut.Type("New player name", "Rion");

        When("I save the name");
        cut.Press("Save player name");

        Then("I expect the server message");
        cut.Alert.Should().Be("Account changed.");
    }

    private Screen Show(Func<long, AccountUpdate, Task<AccountDetails>> save)
    {
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Account = id => Task.FromResult(new AccountBalanceSummary(id, Original.Name, Original.Lucre, Original.Gems)),
            EditorAccount = _ => Task.FromResult(Original),
            UpdateAccount = save,
        });
        return this.Show<AccountDetail>(p => p.Add(c => c.UserId, Original.UserId));
    }
}
