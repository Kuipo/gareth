using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public partial class UserGetsSpecification
{
    private const long WelcomePrimmId = 600210202002;
    private const long WelcomeBoomerangId = 3201000023;

    private void SetUpWelcomePrimm()
    {
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(Player.WelcomePrimmRewardGroupId))
            .Returns([new QuestRewardMasterInfo(415100002201, 420051000022, RewardType.Character, WelcomePrimmId, 1)]);
        _masterDataProviderMock.Setup(a => a.GetCharacter(WelcomePrimmId)).Returns(new CharacterMasterInfo(WelcomePrimmId, 3, WelcomeBoomerangId));
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved with { Version = saved.Version + 1 });
    }

    [Fact(DisplayName = "User gets should grant and save the missing Primm welcome reward with her weapon")]
    public async Task Test31()
    {
        Given("Primm's welcome reward in the game data and an old account with no issue marker");
        SetUpWelcomePrimm();

        When("I sign in");
        var response = await GetUserAsync();

        Then("I expect the character and her weapon in the game response and the issue marker saved");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        var primm = body.Characters.Single(c => c.MasterCharacterId == WelcomePrimmId);
        primm.Rarity.Should().Be(3);
        primm.Level.Should().Be(1);
        primm.MasterWeaponId.Should().Be(WelcomeBoomerangId);
        body.Weapons.Should().Contain(w => w.MasterWeaponId == WelcomeBoomerangId);
        _player!.PrimmWelcomeGiftIssued.Should().BeTrue();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "User gets should keep Primm and the saved issue marker across repeated sign-ins")]
    public async Task Test25()
    {
        Given("the welcome gift issued on a prior sign-in");
        SetUpWelcomePrimm();
        await GetUserAsync();

        When("I sign in again");
        await GetUserAsync();

        Then("I expect one Primm and no second save");
        _player!.Characters.Should().ContainSingle(c => c.MasterCharacterId == WelcomePrimmId);
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "User gets should keep an issued welcome gift handled when Primm is no longer owned")]
    public async Task Test26()
    {
        Given("a saved issue marker after the original Primm was used as a material");
        SetUpWelcomePrimm();
        _player = _player! with { PrimmWelcomeGiftIssued = true };

        When("I sign in");
        await GetUserAsync();

        Then("I expect no replacement Primm and no save");
        _player.Characters.Should().NotContain(c => c.MasterCharacterId == WelcomePrimmId);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "User gets should recognize a previously owned Primm and preserve her progress")]
    public async Task Test27()
    {
        Given("an existing six-star level sixty Primm");
        SetUpWelcomePrimm();
        _player = _player! with
        {
            Characters = [new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = WelcomePrimmId, Rarity = 6, Level = 60, MasterWeaponId = WelcomeBoomerangId }],
            CharacterSequence = 3,
        };

        When("I sign in");
        await GetUserAsync();

        Then("I expect the existing character unchanged and no duplicate");
        _player.Characters.Should().ContainSingle().Which.Should().Match<CharacterDataModel>(c => c.Rarity == 6 && c.Level == 60);
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
    }

    [Fact(DisplayName = "User gets should put the welcome Primm in Presents when the character box is full")]
    public async Task Test28()
    {
        Given("the character box is full");
        SetUpWelcomePrimm();
        _masterDataProviderMock.Setup(a => a.DefineValueOf("CHARACTER_MAX_POSSESSION_COUNT_DEFAULT")).Returns(3);
        _masterDataProviderMock.Setup(a => a.DefineValueOf("GIFT_OVER_POSSESSION_REASON_ID")).Returns(430000000001);

        When("I sign in");
        await GetUserAsync();

        Then("I expect one claimable character gift and the issue marker saved");
        _player!.Characters.Should().NotContain(c => c.MasterCharacterId == WelcomePrimmId);
        _player.Gifts.Should().ContainSingle().Which.Should().Match<GiftDataModel>(gift =>
            gift.RewardType == 3 && gift.ItemId == WelcomePrimmId && gift.ItemCount == 1 && gift.ReceivedAt == null);
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
    }

    [Fact(DisplayName = "User gets should not duplicate a welcome Primm already waiting in Presents")]
    public async Task Test29()
    {
        Given("Primm already waiting in an old account's Presents");
        SetUpWelcomePrimm();
        _player = _player! with
        {
            Gifts = [new GiftDataModel { GiftId = "g00000001", RewardType = 3, ItemId = WelcomePrimmId, ItemCount = 1, RegisteredAt = Defaults.RegisteredAtUnixSeconds }],
        };

        When("I sign in");
        await GetUserAsync();

        Then("I expect the old gift kept with no direct grant or second present");
        _player.Gifts.Should().ContainSingle().Which.GiftId.Should().Be("g00000001");
        _player.Characters.Should().NotContain(c => c.MasterCharacterId == WelcomePrimmId);
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
    }

    [Fact(DisplayName = "User gets should not duplicate the welcome Primm when concurrent sign-ins race")]
    public async Task Test30()
    {
        Given("another sign-in saves the welcome gift first");
        SetUpWelcomePrimm();
        _gameDatabaseProviderMock.Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback<PlayerDataModel>(saved => _player = saved with { Version = saved.Version + 1 })
            .ReturnsAsync(DocumentSave.Conflict);

        When("I sign in while that save happens");
        await GetUserAsync();

        Then("I expect one Primm and no second save attempt");
        _player!.Characters.Should().ContainSingle(c => c.MasterCharacterId == WelcomePrimmId);
        _player.PrimmWelcomeGiftIssued.Should().BeTrue();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    private void SetUpLaunchBonuses()
    {
        SetUpWelcomePrimm();
        _player = _player! with { PrimmWelcomeGiftIssued = true, Gems = 50 };
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000020))
            .Returns([new QuestRewardMasterInfo(415100002001, 420051000020, RewardType.Gem, 0, 800)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000021))
            .Returns([new QuestRewardMasterInfo(415100002101, 420051000021, RewardType.Gem, 0, 900)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000023))
            .Returns([new QuestRewardMasterInfo(415100002301, 420051000023, RewardType.Gem, 0, 1000)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000024))
            .Returns([new QuestRewardMasterInfo(415100002401, 420051000024, RewardType.MemoryGem, 4001111009, 1)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000025))
            .Returns([new QuestRewardMasterInfo(415100002501, 420051000025, RewardType.Character, 600270001004, 1)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000026))
            .Returns([new QuestRewardMasterInfo(415100002601, 420051000026, RewardType.Character, 600270019004, 1)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000027))
            .Returns([new QuestRewardMasterInfo(415100002701, 420051000027, RewardType.Item, 1070001, 100)]);

        _masterDataProviderMock.Setup(a => a.GetCharacter(600270001004)).Returns(new CharacterMasterInfo(600270001004, 4, 0));
        _masterDataProviderMock.Setup(a => a.GetCharacter(600270019004)).Returns(new CharacterMasterInfo(600270019004, 4, 0));
    }

    [Fact(DisplayName = "User gets should save the remaining launch bonuses once without replacing a used Primm")]
    public async Task Test32()
    {
        Given("a player who received Primm before the other launch rewards were available");
        SetUpLaunchBonuses();
        await GetUserAsync();

        When("I sign in again");
        await GetUserAsync();

        Then("I expect the original balance plus one bonus and no replacement Primm");
        _player!.LaunchBonusesIssued.Should().BeTrue();
        _player.Gems.Should().Be(2750);
        _player.Characters.Should().NotContain(c => c.MasterCharacterId == WelcomePrimmId);
        _player.Characters.Should().ContainSingle(c => c.MasterCharacterId == 600270001004);
        _player.Characters.Should().ContainSingle(c => c.MasterCharacterId == 600270019004);
        _player.MemoryGems.Should().ContainSingle(g => g.MasterMemoryGemId == 4001111009);
        _player.Items.Should().ContainSingle(i => i.MasterId == 1070001 && i.Quantity == 100);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "User gets should defer the entire launch bonus if the last reward is incorrect")]
    public async Task Test33()
    {
        Given("the launch rewards with a different item in the orb group");
        SetUpLaunchBonuses();
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(420051000027))
            .Returns([new QuestRewardMasterInfo(415100002701, 420051000027, RewardType.Item, 1, 100)]);

        When("I sign in");
        await GetUserAsync();

        Then("I expect no partial payment and no saved marker");
        _player!.LaunchBonusesIssued.Should().BeFalse();
        _player.Gems.Should().Be(50);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }
}
