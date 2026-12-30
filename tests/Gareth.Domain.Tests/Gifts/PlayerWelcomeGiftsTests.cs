using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class PlayerWelcomeGiftsTests
{
    private const long PrimmId = 600210202002;
    private const long BoomerangId = 3201000023;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private long _characterLimit = 10;

    public PlayerWelcomeGiftsTests()
    {
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(Player.WelcomePrimmRewardGroupId))
            .Returns([new QuestRewardMasterInfo(415100002201, 420051000022, RewardType.Character, PrimmId, 1)]);
        _masterDataProviderMock.Setup(a => a.GetCharacter(PrimmId)).Returns(new CharacterMasterInfo(PrimmId, 3, BoomerangId));
        _masterDataProviderMock.Setup(a => a.DefineValueOf("CHARACTER_MAX_POSSESSION_COUNT_DEFAULT")).Returns(() => _characterLimit);
        _masterDataProviderMock.Setup(a => a.DefineValueOf("GIFT_OVER_POSSESSION_REASON_ID")).Returns(430000000001);
    }

    [Fact(DisplayName = "Player should receive the boomerang Primm once as a level one welcome reward")]
    public void Test1()
    {
        When("I receive the welcome gift");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect Primm, her weapon and the persisted issue marker");
        changed.Should().BeTrue();
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
        _player.WithoutServerTies().PrimmWelcomeGiftIssued.Should().BeTrue();
        var primm = _player.Characters.Should().ContainSingle().Subject;
        primm.MasterCharacterId.Should().Be(PrimmId);
        primm.Rarity.Should().Be(3);
        primm.Level.Should().Be(1);
        primm.MasterWeaponId.Should().Be(BoomerangId);
        _player.Weapons.Should().Contain(weapon => weapon.MasterWeaponId == BoomerangId);
    }

    [Fact(DisplayName = "Player should leave the welcome gift unchanged on later sign-ins")]
    public void Test2()
    {
        Given("the welcome reward already issued");
        _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        When("I receive it again");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect no change and one Primm");
        changed.Should().BeFalse();
        _player.Characters.Should().ContainSingle(character => character.MasterCharacterId == PrimmId);
    }

    [Fact(DisplayName = "Player should keep the welcome reward issued after Primm is no longer owned")]
    public void Test3()
    {
        Given("a stored issue marker with no Primm in the roster");
        _player = TestPlayers.With(parts => parts with { PrimmWelcomeGiftIssued = true });

        When("I check the welcome reward again");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect no replacement character");
        changed.Should().BeFalse();
        _player.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should recognize an existing evolved Primm without resetting or duplicating her")]
    public void Test4()
    {
        Given("an existing six-star level sixty Primm");
        var primm = new CharacterRecord("c00000003", PrimmId, 6, 60, 100, BoomerangId, Defaults.RegisteredAt);
        _player = TestPlayers.With(parts => parts with { Roster = new Roster([primm], [], 3, [], [], StarterRoster.HoneycombMasterCharacterId) });

        When("I check the welcome reward");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the old character intact and the account marked as handled");
        changed.Should().BeTrue();
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
        _player.Characters.Should().ContainSingle().Which.Should().Be(primm);
    }

    [Fact(DisplayName = "Player should put the welcome Primm in Presents when the character box is full")]
    public void Test5()
    {
        Given("a box holding only the three starter characters");
        _characterLimit = 3;

        When("I receive the welcome reward");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect an overflow present and the account marked as handled");
        changed.Should().BeTrue();
        _player.Characters.Should().BeEmpty();
        _player.Gifts.Should().ContainSingle().Which.Should().Be(
            new GiftRecord("g00000001", RewardType.Character, PrimmId, 1, 430000000001, Defaults.UtcNow));
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
    }

    [Fact(DisplayName = "Player should recognize a welcome Primm already waiting in Presents")]
    public void Test6()
    {
        Given("an old account with Primm in Presents but no issue marker");
        var gift = new GiftRecord("g00000001", RewardType.Character, PrimmId, 1, 430000000001, Defaults.RegisteredAt);
        _player = TestPlayers.With(parts => parts with { GiftBox = new GiftBox([gift], PossessionExtensions.None, 1) });

        When("I check the welcome reward");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the present kept and no duplicate or direct grant");
        changed.Should().BeTrue();
        _player.Gifts.Should().ContainSingle().Which.Should().Be(gift);
        _player.Characters.Should().BeEmpty();
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
    }

    [Fact(DisplayName = "Player should postpone the welcome gift when the reward data is missing")]
    public void Test7()
    {
        Given("no reward row in the game data");
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(Player.WelcomePrimmRewardGroupId)).Returns([]);

        When("I check the welcome reward");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect no grant or issue marker so the reward can be retried after the data is fixed");
        changed.Should().BeFalse();
        _player.PrimmWelcomeGiftIssued.Should().BeFalse();
        _player.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should still receive boomerang Primm when a different Primm variant is owned")]
    public void Test8()
    {
        Given("the glove Primm already owned");
        _player.GrantCharacter(600210202001, 3, 3201000010, Defaults.RegisteredAt);

        When("I receive the welcome reward");
        _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect both distinct variants");
        _player.Characters.Select(character => character.MasterCharacterId).Should().Equal(600210202001, PrimmId);
    }

    [Theory(DisplayName = "Player should postpone the welcome gift when its reward row has ")]
    [InlineData("a different reward type", RewardType.Item, PrimmId, 1)]
    [InlineData("a different Primm variant", RewardType.Character, 600210202001L, 1)]
    [InlineData("no character quantity", RewardType.Character, PrimmId, 0)]
    public void Test9(string _, RewardType type, long characterId, int quantity)
    {
        Given("an incorrect reward row");
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(Player.WelcomePrimmRewardGroupId))
            .Returns([new QuestRewardMasterInfo(415100002201, 420051000022, type, characterId, quantity)]);

        When("I check the welcome reward");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the reward left unissued for a future correction");
        changed.Should().BeFalse();
        _player.PrimmWelcomeGiftIssued.Should().BeFalse();
        _player.Characters.Should().BeEmpty();
    }

    [Theory(DisplayName = "Player should backfill the welcome gift when the legacy Primm present is ")]
    [InlineData("expired yesterday", -31, true)]
    [InlineData("expiring now", -30, true)]
    [InlineData("still claimable", -29, false)]
    public void Test10(string _, int giftAgeDays, bool shouldGrant)
    {
        Given("a legacy account with a timed Primm present and no welcome marker");
        var gift = new GiftRecord("g00000001", RewardType.Character, PrimmId, 1,
            GiftReasons.SpecialLoginBonus, Defaults.UtcNow.AddDays(giftAgeDays));
        _player = TestPlayers.With(parts => parts with { GiftBox = new GiftBox([gift], PossessionExtensions.None, 1) });

        When("I check the welcome reward under the updated gift expiry rules");
        var changed = _player.ReceivePrimmWelcomeGift(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect expired presents not to prevent the missing welcome reward");
        changed.Should().BeTrue();
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
        _player.Characters.Count(character => character.MasterCharacterId == PrimmId).Should().Be(shouldGrant ? 1 : 0);
    }

}
