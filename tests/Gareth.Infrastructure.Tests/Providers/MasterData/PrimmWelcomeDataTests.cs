using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.MasterData;

namespace Gareth.Infrastructure.Tests.Providers.MasterData;

public class PrimmWelcomeDataTests
{
    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Primm welcome data should grant the real three-star wind boomerang character from the original reward row")]
    public void Test1()
    {
        Given("the extracted game data and a new player");
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));
        GameData.Require(Directory.Exists(directory), $"The extracted game data is not at {directory}.");
        var provider = new MasterDataProvider(new MasterDataOptions { Directory = directory }, GameCalendar.Today);
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

        When("I receive the welcome reward from the real tables");
        var issued = player.ReceivePrimmWelcomeGift(provider, Defaults.UtcNow);

        Then("I expect the correct character, rarity, element and weapon");
        issued.Should().BeTrue();
        var primm = player.Characters.Should().ContainSingle().Subject;
        primm.MasterCharacterId.Should().Be(600210202002);
        primm.Rarity.Should().Be(3);
        primm.Level.Should().Be(1);
        primm.MasterWeaponId.Should().Be(3201000023);
        provider.GetCharacter(primm.MasterCharacterId).Attribute.Should().Be(2);
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Launch bonuses should grant the original crystal, memory gem, icon and orb rewards once")]
    public void Test2()
    {
        Given("the original launch rewards and a player who already received Primm");
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));
        GameData.Require(Directory.Exists(directory), $"The extracted game data is not at {directory}.");
        var provider = new MasterDataProvider(new MasterDataOptions { Directory = directory }, GameCalendar.Today);
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
        player.ReceivePrimmWelcomeGift(provider, Defaults.UtcNow);
        var crystals = player.Gems;

        When("I receive the remaining bonuses");
        var issued = player.ReceiveLaunchBonuses(provider, Defaults.UtcNow);

        Then("I expect exactly one set of launch rewards and the marker to survive a transfer");
        player.Gems.Should().Be(crystals + 2700);
        issued.Should().BeTrue();
        player.Items.Of(1070001).Quantity.Should().Be(100);
        player.MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(4001111009);
        provider.FindMemoryGem(4001111009)!.Rarity.Should().Be(4);
        player.Characters.Should().HaveCount(3);
        player.Characters.Should().ContainSingle(c => c.MasterCharacterId == 600270001004 && c.Rarity == 4);
        player.Characters.Should().ContainSingle(c => c.MasterCharacterId == 600270019004 && c.Rarity == 4);
        player.WithoutServerTies().LaunchBonusesIssued.Should().BeTrue();
    }
}
