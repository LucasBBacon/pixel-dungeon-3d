using System.Collections;
using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items.Wands;

public class WandTests : DungeonFixture
{
    private static readonly string[] Woods =
    [
        "holly",
        "yew",
        "ebony",
        "cherry",
        "teak",
        "rowan",
        "willow",
        "mahogany",
        "bamboo",
        "purpleheart",
        "oak",
        "birch"
    ];

    private static readonly string[] Corridor =
    [
        "#######",
        "#.....#",
        "#######"
    ];

    private SpyHero Place(HeroClass heroClass = HeroClass.Rogue)
    {
        LoadLevel(Corridor);
        Dungeon.Hero = new SpyHero { HeroClass = heroClass };
        var hero = (SpyHero)PlaceHero(TestLevel.At(2, 1));
        hero.Sprite = new FakeCharView();
        return hero;
    }

    private static void ActOnce(Actor actor) => typeof(Actor)
        .GetMethod("Act", BindingFlags.NonPublic | BindingFlags.Instance)
        .Invoke(actor, null);

    private static List<Buff> Chargers(Char ch) => [.. ch.Buffs().Where(b => b.GetType().Name == "Charger")];

    private static int Far => TestLevel.At(5, 1);

    private void Zap(Wand wand, Hero hero, int cell)
    {
        wand.Execute(hero, Wand.AcZap);
        View.Answer(cell);
    }

    [Fact]
    public void InitWoods_GivesTheTwelveWandsDistinctWoods_AndLeavesMagicMissileOut()
    {
        Wand.InitWoods();
        var wands = new Wand[]
        {
            new WandOfTeleportation(),
            new WandOfSlowness(),
            new WandOfFirebolt(),
            new WandOfPoison(),
            new WandOfRegrowth(),
            new WandOfBlink(),
            new WandOfLightning(),
            new WandOfAmok(),
            new WandOfReach(),
            new WandOfFlock(),
            new WandOfDisintegration(),
            new WandOfAvalanche(),
        };

        var labels = wands.Select(w => w.Name().Replace(" wand", "")).ToList();
        Assert.Equal(Woods.OrderBy(w => w), labels.OrderBy(w => w));
        Assert.Equal(12, wands.Select(w => w.Image()).Distinct().Count());
        Assert.Equal("Wand of Magic Missile", new WandOfMagicMissile().Name());
        Assert.Equal(0, new ProbeWand().Image()); // not in the handler, image left alone
    }

    [Fact]
    public void Kinds_AreTwelveDistinctConcreteWandSubclasses()
    {
        var kinds = (Type[])typeof(Wand)
            .GetField("Kinds", BindingFlags.NonPublic | BindingFlags.Static)
            .GetValue(null);

        Assert.NotNull(kinds);
        Assert.Equal(12, kinds.Distinct().Count());
        Assert.All(kinds, t =>
        {
            Assert.True(t.IsSubclassOf(typeof(Wand)));
            Assert.False(t.IsAbstract);
        });
        Assert.DoesNotContain(typeof(WandOfMagicMissile), kinds);
    }

    [Fact]
    public void NewWand_HasTwoOfTwoCharges_AndUnknownStatusIsNull()
    {
        var wand = new ProbeWand();

        Assert.Equal(2, wand.MaxCharges);
        Assert.Equal(2, wand.CurCharges);
        Assert.Equal(Wand.AcZap, wand.DefaultAction);
        Assert.Null(wand.Status());
    }

    [Fact]
    public void Zap_SpendsOneChargeAndOneTurn_AndFiresABlueLightBolt()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();

        Zap(wand, hero, Far);

        Assert.Equal(1, wand.CurCharges);
        Assert.Equal((MagicMissileKind.BlueLight, hero.Pos, Far), View.MagicMissiles[^1]);
        Assert.Contains(View.Sounds, s => s.Id == Assets.SndZap);
        Assert.Equal(new[] { Far }, wand.Zapped);
        Assert.Equal(1f, CooldownOf(hero));
    }

    [Fact]
    public void Zap_AtYourself_RefusesWithoutSpending()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();

        Zap(wand, hero, hero.Pos);

        Assert.True(View.Logged("You can't target yourself"));
        Assert.Equal(2, wand.CurCharges);
        Assert.Empty(View.MagicMissiles);
    }

    [Fact]
    public void Zap_Empty_FizzlesSpendsATurnAndRevealsTheLevel()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();
        wand.CurCharges = 0;

        Zap(wand, hero, Far);

        Assert.True(View.Logged("your wand fizzles; it must be out of charges for now"));
        Assert.True(wand.LevelKnown);
        Assert.Equal("?/2", wand.Status());
        Assert.Equal(1f, CooldownOf(hero));
        Assert.Empty(View.MagicMissiles);
    }

    [Fact]
    public void Zap_OrderWithTheNullView_IsOnZapThenWandUsedThenDispel()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();
        GameScene.Add(new Rat { Pos = TestLevel.At(4, 1), Sprite = new FakeCharView() }, 10f); // its turn waits
        Actor.Process(); // the hero's turn lists the rat among its visible enemies
        Buff.Prolong<Invisibility>(hero, 20f);
        Assert.True(hero.Invisible > 0);
        Assert.Equal(1, hero.VisibleEnemies()); // Invisibility.Dispel only acts with an enemy in view

        Zap(wand, hero, Far);

        Assert.True(wand.InvisibleAtZap);
        Assert.Equal(2, wand.ChargesAtZap); // OnZap runs before WandUsed spends the charge
        Assert.Equal(1, wand.CurCharges);
        Assert.Null(hero.GetBuff<Invisibility>());
    }

    [Fact]
    public void Charger_AddsAChargeEveryFortyTurns()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();
        wand.CurCharges = 0;
        var charger = Assert.Single(Chargers(hero));
        Assert.Equal(40f, CooldownOf(charger));

        ActOnce(charger);

        Assert.Equal(1, wand.CurCharges);
        Assert.Equal(80f, CooldownOf(charger));

        ActOnce(charger);
        ActOnce(charger);

        Assert.Equal(2, wand.CurCharges); // never above the maximum
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Charger_Mage_RechargesEveryFortyOverRootOnePlusLevel(int level)
    {
        var hero = Place(HeroClass.Mage);
        var wand = new ProbeWand();
        wand.Upgrade(level);
        wand.Collect();

        var charger = Assert.Single(Chargers(hero));

        Assert.Equal(40f / (float)Math.Sqrt(1 + level), CooldownOf(charger));
    }

    [Fact]
    public void Wand_DroppedAndPickedUp_ResumesChargingWithOneCharger()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();
        Assert.Single(Chargers(hero));

        wand.Execute(hero, Item.AcDrop);
        Assert.Empty(Chargers(hero));

        wand.Collect();
        Assert.Single(Chargers(hero));

        wand.Collect(); // a second charge call finds the charger already there
        Assert.Single(Chargers(hero));
    }

    [Fact]
    public void Mage_EquippingAndUnequipping_KeepsExactlyOneCharger()
    {
        var hero = Place(HeroClass.Mage);
        var wand = new ProbeWand();
        wand.Collect();

        wand.DoEquip(hero);
        Assert.Single(Chargers(hero));

        wand.DoUnequip(hero, true, false);
        Assert.Single(Chargers(hero)); // OnDetach stopped it, the re-collect started a new one
        Assert.Null(hero.Belongings.Weapon);
    }

    [Fact]
    public void Upgrade_RaisesBothCounts_CappedAtNine()
    {
        var wand = new ProbeWand();

        wand.Upgrade();
        Assert.Equal((3, 3), (wand.MaxCharges, wand.CurCharges));

        wand.Upgrade(10);
        Assert.Equal((9, 9), (wand.MaxCharges, wand.CurCharges));

        wand.Degrade(8); // level 3: 2 + 3 charges
        Assert.Equal((5, 5), (wand.MaxCharges, wand.CurCharges));
    }

    [Fact]
    public void FortyUses_Identify_WithTheMessage()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();

        for (var i = 0; i < 39; i++)
        {
            wand.CurCharges = 2;
            Zap(wand, hero, Far);
        }

        Assert.False(View.Logged("You are now familiar enough with your "));
        Assert.False(wand.IsIdentified());

        wand.CurCharges = 2;
        Zap(wand, hero, Far);

        Assert.True(View.Logged("You are now familiar enough with your "));
        Assert.True(wand.IsIdentified());
        Assert.Equal("1/2", wand.Status());
    }

    [Fact]
    public void NonMage_CannotEquip_MageCan()
    {
        var hero = Place();
        var wand = new ProbeWand();

        var rogue = wand.Actions(hero);
        Assert.DoesNotContain(EquipableItem.AcEquip, rogue);
        Assert.DoesNotContain(EquipableItem.AcUnequip, rogue);
        Assert.Contains(Wand.AcZap, rogue);

        hero.HeroClass = HeroClass.Mage;
        Assert.Contains(EquipableItem.AcEquip, wand.Actions(hero));
    }

    [Theory]
    [InlineData(0, 1, 5)]
    [InlineData(3, 2, 9)]
    [InlineData(6, 3, 14)]
    public void MinAndMax_ByLevel(int level, int min, int max)
    {
        var wand = new ProbeWand();
        wand.Upgrade(level);

        Assert.Equal(min, wand.Min());
        Assert.Equal(max, wand.Max());
    }

    [Theory]
    [InlineData(2, 3)]
    [InlineData(-3, 0)]
    public void Power_WithRingOfPower_AddsItsLevel_FlooredAtZero(int ringLevel, int expected)
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Upgrade();
        wand.Collect();
        var ring = new RingOfPower();
        if (ringLevel > 0)
        {
            ring.Upgrade(ringLevel);
        }
        else
        {
            ring.Degrade(-ringLevel);
        }

        ring.Activate(hero);

        Assert.Equal(expected, wand.Power());
    }

    [Fact]
    public void Power_WithoutACharger_IgnoresTheRing()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Upgrade();
        var ring = new RingOfPower();
        ring.Upgrade(2);
        ring.Activate(hero);

        Assert.Equal(1, wand.Power());
    }

    [Fact]
    public void Info_Mage_ShowsTheAverageDamage_OrTheWeaponLine()
    {
        var hero = Place(HeroClass.Mage);
        var wand = new ProbeWand();
        wand.SetKnown();

        Assert.Equal("probe\n\nYou can use this wand as a melee weapon.", wand.Info());

        wand.Identify();
        Assert.Equal("probe\n\nWhen this wand is used as a melee weapon, its average damage is 3 points per hit.",
            wand.Info());

        hero.HeroClass = HeroClass.Warrior;
        Assert.Equal("probe", wand.Info());
    }

    [Fact]
    public void Random_UpgradesHalfTheTime_AndAgainFifteenPercentOfThat()
    {
        var levels = new HashSet<int>();
        for (var seed = 1; seed <= 400; seed++)
        {
            var wand = new ProbeWand();
            Random.Seed(seed);
            var expected = 0;
            if (Random.Float() < 0.5f)
            {
                expected = Random.Float() < 0.15f ? 2 : 1;
            }

            Random.Seed(seed);
            wand.Random();

            Assert.Equal(expected, wand.Level());
            levels.Add(expected);
        }

        Assert.Equal(3, levels.Count);
    }

    [Fact]
    public void Wand_Bundle_RoundTrips_AndZeroUnfamiliarityBecomesForty()
    {
        var wand = new ProbeWand();
        wand.Upgrade(2);
        wand.CurCharges = 1;
        wand.Identify();

        var bundle = new Bundle();
        wand.StoreInBundle(bundle);
        var restored = new ProbeWand();
        restored.RestoreFromBundle(bundle);

        Assert.Equal((4, 1), (restored.MaxCharges, restored.CurCharges));
        Assert.Equal("1/4", restored.Status());
        Assert.Equal(40, bundle.GetInt("unfamiliarity"));

        bundle.Put("unfamiliarity", 0);
        restored.RestoreFromBundle(bundle);
        var again = new Bundle();
        restored.StoreInBundle(again);
        Assert.Equal(40, again.GetInt("unfamiliarity"));

        bundle.Put("unfamiliarity", 7);
        restored.RestoreFromBundle(bundle);
        var third = new Bundle();
        restored.StoreInBundle(third);
        Assert.Equal(7, third.GetInt("unfamiliarity"));
        Assert.True(third.GetBoolean("curChargeKnown"));
    }

    [Fact]
    public void HeroRoundTrip_WithWands_EndsWithOneChargerPerWand()
    {
        var hero = Place(HeroClass.Mage);
        var held = new ProbeWand();
        var equipped = new ProbeWand();
        held.Collect();
        equipped.Collect();
        equipped.DoEquip(hero);
        Assert.Equal(2, Chargers(hero).Count);

        var bundle = new Bundle();
        hero.StoreInBundle(bundle);
        var restored = new Hero();
        restored.RestoreFromBundle(bundle);

        Assert.IsType<ProbeWand>(restored.Belongings.Weapon);
        Assert.Single(restored.Belongings.Backpack.Items.OfType<ProbeWand>());
        Assert.Equal(2, Chargers(restored).Count);
    }

    [Fact]
    public void Charge_FalseAddsOne_TrueFills_DischargeTakesOne_CountingTheEquippedWand()
    {
        var hero = Place(HeroClass.Mage);
        var equipped = new ProbeWand();
        var empty = new ProbeWand();
        var full = new ProbeWand();
        equipped.Collect();
        empty.Collect();
        full.Collect();
        equipped.DoEquip(hero);
        equipped.CurCharges = 0;
        empty.CurCharges = 1;

        Assert.Equal(2, hero.Belongings.Charge(false));
        Assert.Equal((1, 2, 2), (equipped.CurCharges, empty.CurCharges, full.CurCharges));

        Assert.Equal(1, hero.Belongings.Charge(true)); // only the equipped one is below its maximum
        Assert.Equal(2, equipped.CurCharges);

        Assert.Equal(3, hero.Belongings.Discharge());
        Assert.Equal((1, 1, 1), (equipped.CurCharges, empty.CurCharges, full.CurCharges));
    }

    [Fact]
    public void Discharge_AtZeroCharges_StaysAtZero()
    {
        var hero = Place();
        var wand = new ProbeWand();
        wand.Collect();
        wand.CurCharges = 0;

        Assert.Equal(0, hero.Belongings.Discharge());
        Assert.Equal(0, wand.CurCharges);
    }
}