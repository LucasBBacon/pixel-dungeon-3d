using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Bags;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items.Wands;

public class HolsterTests : DungeonFixture
{
    private static readonly string[] Room =
    [
        "#####",
        "#...#",
        "#####"
    ];

    public HolsterTests()
    {
        Wand.InitWoods();
    }

    private SpyHero Place(HeroClass heroClass = HeroClass.Rogue)
    {
        LoadLevel(Room);
        Dungeon.Hero = new SpyHero { HeroClass = heroClass };
        var hero = (SpyHero)PlaceHero(TestLevel.At(2, 1));
        return hero;
    }

    private static int ChargerCount(Char ch) => ch.Buffs().Count(b => b.GetType().Name == "Charger");

    [Fact]
    public void Holster_GrabsOnlyWands_SizeTwelve_PriceFifty_InfoVerbatim()
    {
        var holster = new WandHolster();

        Assert.True(holster.Grab(new WandOfFirebolt()));
        Assert.True(holster.Grab(new WandOfMagicMissile()));
        Assert.False(holster.Grab(new SeedPouch()));
        Assert.False(holster.Grab(new Keyring()));
        Assert.Equal("wand holster", holster.Name());
        Assert.Equal(12, holster.Size);
        Assert.Equal(50, holster.Price());
        Assert.Equal(
            "This slim holder is made of leather of some exotic animal. It allows to compactly carry up to 12 wands.",
            holster.Info());
    }

    [Fact]
    public void Holster_Collected_PullsInCarriedWands_AndChargesThem()
    {
        var hero = Place();
        var wand = new WandOfFirebolt();
        var other = new SeedPouch();
        wand.Collect();
        other.Collect();
        Assert.Equal(1, ChargerCount(hero));

        var holster = new WandHolster();
        Assert.True(holster.Collect());

        Assert.Contains(wand, holster.Items);
        Assert.DoesNotContain(wand, hero.Belongings.Backpack.Items);
        Assert.Contains(other, hero.Belongings.Backpack.Items);
        Assert.Same(hero, holster.Owner);
        Assert.Equal(1, ChargerCount(hero));
    }

    [Fact]
    public void Collect_IntoTheHolsterThroughTheBackpack_AttachesOneCharger()
    {
        var hero = Place();
        var holster = new WandHolster();
        holster.Collect();

        var wand = new WandOfSlowness();
        Assert.True(wand.Collect());

        // Item.Collect recurses through the grabbing bag, so Wand.Collect runs for the backpack and for the holster.
        Assert.Contains(wand, holster.Items);
        Assert.Equal(1, ChargerCount(hero));
    }

    [Fact]
    public void Holster_Detached_StopsEveryWandCharging()
    {
        var hero = Place();
        var holster = new WandHolster();
        holster.Collect();
        new WandOfSlowness().Collect();
        new WandOfPoison().Collect();
        Assert.Equal(2, ChargerCount(hero));

        holster.DetachAll(hero.Belongings.Backpack);

        Assert.Equal(0, ChargerCount(hero));
    }

    [Fact]
    public void Holster_Bundle_RoundTripsInsideTheBackpack()
    {
        var hero = Place();
        var holster = new WandHolster();
        holster.Collect();
        new WandOfSlowness().Collect();

        var bundle = new Bundle();
        hero.Belongings.StoreInBundle(bundle);
        var restored = new Belongings(hero);
        restored.RestoreFromBundle(bundle);

        var back = Assert.Single(restored.Backpack.Items.OfType<WandHolster>());
        Assert.IsType<WandOfSlowness>(Assert.Single(back.Items));
        Assert.Empty(restored.Backpack.Items.OfType<Wand>());
    }

    [Fact]
    public void MagicMissile_LevelZero_HasNoDisenchant()
    {
        var hero = Place(HeroClass.Mage);
        var missile = new WandOfMagicMissile();

        Assert.DoesNotContain(WandOfMagicMissile.AcDisenchant, missile.Actions(hero));

        missile.Upgrade();

        Assert.Contains(WandOfMagicMissile.AcDisenchant, missile.Actions(hero));
        Assert.Equal("DISENCHANT", WandOfMagicMissile.AcDisenchant);
    }
    
    [Fact]
    public void Disenchant_FromThePack_UpgradesTheChosenWand()
    {
        var hero = Place();
        var missile = new WandOfMagicMissile();
        missile.Upgrade();
        missile.Collect();
        var other = new WandOfFirebolt();
        other.Collect();

        missile.Execute(hero, WandOfMagicMissile.AcDisenchant);

        var selection = View.ItemSelections[^1];
        Assert.Equal(BagMode.Wand, selection.Mode);
        Assert.Equal("Select a wand to upgrade", selection.Title);
        Assert.DoesNotContain(missile, hero.Belongings.Backpack.Items);

        View.ChooseItem(other);

        Assert.Equal(1, other.Level());
        Assert.True(View.Logged("you disenchanted the Wand of Magic Missile and used its essence to upgrade your "));
        Assert.Equal(2f, CooldownOf(hero));
        Assert.DoesNotContain(missile, hero.Belongings.Backpack.Items);
    }
    
    [Fact]
    public void Disenchant_Equipped_ClearsTheWeaponSlotFirst()
    {
        var hero = Place(HeroClass.Mage);
        var missile = new WandOfMagicMissile();
        missile.Upgrade();
        hero.Belongings.Weapon = missile;
        var other = new WandOfFirebolt();
        other.Collect();

        missile.Execute(hero, WandOfMagicMissile.AcDisenchant);

        Assert.Null(hero.Belongings.Weapon);

        View.ChooseItem(other);

        Assert.Equal(1, other.Level());
        Assert.Null(hero.Belongings.Weapon);
        Assert.DoesNotContain(missile, hero.Belongings.Backpack.Items);
    }
    
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Disenchant_Cancelled_PutsTheWandBack(bool equipped)
    {
        var hero = Place(HeroClass.Mage);
        var missile = new WandOfMagicMissile();
        missile.Upgrade();
        if (equipped)
        {
            hero.Belongings.Weapon = missile;
        }
        else
        {
            missile.Collect();
        }

        missile.Execute(hero, WandOfMagicMissile.AcDisenchant);
        View.ChooseItem(null);

        if (equipped)
        {
            Assert.Same(missile, hero.Belongings.Weapon);
        }
        else
        {
            Assert.Null(hero.Belongings.Weapon);
            Assert.Contains(missile, hero.Belongings.Backpack.Items);
        }
        Assert.Equal(1, missile.Level());
    }
}