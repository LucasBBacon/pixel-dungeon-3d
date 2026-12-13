using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Armor;
using PixelDungeon.Core.Items.Bags;
using PixelDungeon.Core.Items.Food;
using PixelDungeon.Core.Items.Keys;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Items.Weapon;
using PixelDungeon.Core.Items.Weapon.Melee;
using PixelDungeon.Core.Items.Weapon.Missiles;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items;

public class GeneratorTests : DungeonFixture
{
    private static readonly Type[] WeaponClasses =
    [
        typeof(Dagger),
        typeof(Knuckles),
        typeof(Quarterstaff),
        typeof(Spear),
        typeof(Mace),
        typeof(Sword),
        typeof(Longsword),
        typeof(BattleAxe),
        typeof(WarHammer),
        typeof(Glaive),
        typeof(ShortSword),
        typeof(Dart),
        typeof(Javelin),
        typeof(IncendiaryDart),
        typeof(CurareDart),
        typeof(Shuriken),
        typeof(Tamahawk)
    ];

    private static readonly float[] WeaponChances =
    [
        1,
        1,
        1,
        1,
        1,
        1,
        1,
        1,
        1,
        1,
        0,
        0,
        1,
        1,
        1,
        1,
        1
    ];

    // The ARMOR table: tiers 1 to 5 in order, each weighted 1.
    private static readonly Type[] ArmorClasses =
    [
        typeof(ClothArmor),
        typeof(LeatherArmor),
        typeof(MailArmor),
        typeof(ScaleArmor),
        typeof(PlateArmor)
    ];

    private static readonly float[] ArmorChances = [1, 1, 1, 1, 1];

    // the POTION table without Liquid Flame (15) and Frost (10), unregistered
    private static readonly Type[] PotionClasses =
    [
        typeof(PotionOfHealing),
        typeof(PotionOfExperience),
        typeof(PotionOfToxicGas),
        typeof(PotionOfParalyticGas),
        typeof(PotionOfLiquidFlame),
        typeof(PotionOfLevitation),
        typeof(PotionOfStrength),
        typeof(PotionOfMindVision),
        typeof(PotionOfPurity),
        typeof(PotionOfInvisibility),
        typeof(PotionOfMight),
        typeof(PotionOfFrost),
    ];

    private static readonly float[] PotionChances =
    [
        45,
        4,
        15,
        10,
        15,
        10,
        0,
        20,
        12,
        10,
        0,
        10
    ];

    private static readonly Type[] ScrollClasses =
    [
        typeof(ScrollOfIdentify),
        typeof(ScrollOfTeleportation),
        typeof(ScrollOfRemoveCurse),
        typeof(ScrollOfRecharging),
        typeof(ScrollOfMagicMapping),
        typeof(ScrollOfChallenge),
        typeof(ScrollOfTerror),
        typeof(ScrollOfLullaby),
        typeof(ScrollOfPsionicBlast),
        typeof(ScrollOfMirrorImage),
        typeof(ScrollOfUpgrade),
        typeof(ScrollOfEnchantment)
    ];

    private static readonly float[] ScrollChances = [30, 10, 15, 10, 15, 12, 8, 8, 4, 6, 0, 1];

    private static readonly Type[] WandClasses =
    [
        typeof(WandOfTeleportation),
        typeof(WandOfSlowness),
        typeof(WandOfFirebolt),
        typeof(WandOfRegrowth),
        typeof(WandOfPoison),
        typeof(WandOfBlink),
        typeof(WandOfLightning),
        typeof(WandOfAmok),
        typeof(WandOfReach),
        typeof(WandOfFlock),
        typeof(WandOfMagicMissile),
        typeof(WandOfDisintegration),
        typeof(WandOfAvalanche)
    ];

    private static readonly float[] WandChances = [10, 10, 15, 6, 10, 11, 15, 10, 6, 10, 0, 5, 5];

    private static readonly Type[] RingClasses =
    [
        typeof(RingOfMending),
        typeof(RingOfDetection),
        typeof(RingOfShadows),
        typeof(RingOfPower),
        typeof(RingOfHerbalism),
        typeof(RingOfAccuracy),
        typeof(RingOfEvasion),
        typeof(RingOfSatiety),
        typeof(RingOfHaste),
        typeof(RingOfElements),
        typeof(RingOfHaggler),
        typeof(RingOfThorns)
    ];

    private static readonly float[] RingChances = [1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0];

    [Fact]
    public void Random_OverManySeeds_ReturnsGoldWeaponsArmourPotionsScrollsBombsAndSeeds()
    {
        Dungeon.Depth = 1;
        var seen = new HashSet<Generator.Category>();
        for (var seed = 1; seed <= 1500; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();

            var item = Generator.Random();
            switch (item)
            {
                case Gold:
                    seen.Add(Generator.Category.Gold);
                    break;
                case Weapon:
                    seen.Add(Generator.Category.Weapon);
                    break;
                case Armor:
                    seen.Add(Generator.Category.Armor);
                    break;
                case Potion:
                    seen.Add(Generator.Category.Potion);
                    break;
                case Scroll:
                    seen.Add(Generator.Category.Scroll);
                    break;
                case Bomb:
                    seen.Add(Generator.Category.Misc);
                    break;
                case Plant.Seed:
                    seen.Add(Generator.Category.Seed);
                    break;
                case Wand:
                    seen.Add(Generator.Category.Wand);
                    break;
                case Ring:
                    seen.Add(Generator.Category.Ring);
                    break;
                default:
                    Assert.Fail($"seed {seed}: {item?.GetType().Name ?? "null"}");
                    break;
            }
        }

        // Each category is at least a 2-in-181 draw, so 1500 seeds miss one with a chance below 1e-10
        Assert.Equal(9, seen.Count);
    }

    [Fact]
    public void RandomCategory_HalvesThatCategoryWeight_AndResetRestoresIt()
    {
        Generator.Reset();
        Assert.Equal(50f, Generator.CategoryProbability(Generator.Category.Gold));

        Generator.Random(Generator.Category.Gold);
        Assert.Equal(25f, Generator.CategoryProbability(Generator.Category.Gold));

        Generator.Reset();
        Assert.Equal(50f, Generator.CategoryProbability(Generator.Category.Gold));
    }

    [Fact]
    public void InterlevelRun_ResetsTheWeightsFirst()
    {
        Generator.Random(Generator.Category.Gold);
        Interlevel.Mode = InterlevelMode.None; // a mode whose body does nothing
        Interlevel.Run();
        Assert.Equal(50f, Generator.CategoryProbability(Generator.Category.Gold));
    }

    [Fact]
    public void RandomCategory_WandAndRing_RollOnlyTheirWeightedClasses()
    {
        var wands = new HashSet<Type>();
        var rings = new HashSet<Type>();
        for (var seed = 1; seed <= 2000; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            wands.Add(Generator.Random(Generator.Category.Wand).GetType());
            Generator.Reset();
            rings.Add(Generator.Random(Generator.Category.Ring).GetType());
        }

        Assert.DoesNotContain(typeof(WandOfMagicMissile), wands);
        Assert.DoesNotContain(typeof(RingOfHaggler), rings);
        Assert.DoesNotContain(typeof(RingOfThorns), rings);
        Assert.Equal(
            WandClasses.Where(t => t != typeof(WandOfMagicMissile)).OrderBy(t => t.Name),
            wands.OrderBy(t => t.Name));
        Assert.Equal(
            RingClasses.Where(t => t != typeof(RingOfHaggler) && t != typeof(RingOfThorns)).OrderBy(t => t.Name),
            rings.OrderBy(t => t.Name));
    }

    [Fact]
    public void RandomWand_UsesWandRandom_AndRingUsesRingRandom()
    {
        Assert.Equal(113f, WandChances.Sum());
        Assert.Equal(10f, RingChances.Sum());
        for (var seed = 1; seed <= 200; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var wand = Assert.IsType<Wand>(Generator.Random(Generator.Category.Wand), exactMatch: false);
            var afterWand = Random.Float();
            Random.Seed(seed);
            var expectedWand = (Wand)Activator.CreateInstance(WandClasses[Random.Chances(WandChances)]);
            Assert.NotNull(expectedWand);
            expectedWand.Random(); // upgrade on a 50 % roll, twice on a further 15 %
            Assert.Equal(expectedWand.GetType(), wand.GetType());
            Assert.Equal(expectedWand.Level(), wand.Level());
            Assert.Equal(Random.Float(), afterWand);

            Random.Seed(seed);
            Generator.Reset();
            var ring = Assert.IsType<Ring>(Generator.Random(Generator.Category.Ring), exactMatch: false);
            var afterRing = Random.Float();
            Random.Seed(seed);
            var expectedRing = (Ring)Activator.CreateInstance(RingClasses[Random.Chances(RingChances)]);
            Assert.NotNull(expectedRing);
            expectedRing.Random(); // a level of 1 to 3, cursed and degraded on a 30 % roll
            Assert.Equal(expectedRing.GetType(), ring.GetType());
            Assert.Equal(expectedRing.Level(), ring.Level());
            Assert.Equal(expectedRing.Cursed, ring.Cursed);
            Assert.Equal(Random.Float(), afterRing);
        }
    }

    [Fact]
    public void RandomType_BuildsRegisteredClassesOnly()
    {
        Dungeon.Depth = 1;
        var gold = Assert.IsType<Gold>(Generator.Random(typeof(Gold)));
        Assert.InRange(gold.Quantity(), 30, 59);
        Assert.Null(Generator.Random(typeof(TestItem)));
    }

    [Theory]
    [InlineData(1, 30, 59)]
    [InlineData(4, 60, 119)]
    public void GoldRandom_StaysWithinTheDepthRange(int depth, int min, int max)
    {
        Dungeon.Depth = depth;
        for (var i = 0; i < 200; i++)
        {
            Assert.InRange(new Gold().Random().Quantity(), min, max);
        }
    }

    [Fact]
    public void Order_PutsGoldInGold_AndKeysBagsAndPlainItemsInMisc()
    {
        Assert.Equal((int)Generator.Category.Gold, Generator.Order(new Gold()));
        Assert.Equal((int)Generator.Category.Misc, Generator.Order(new IronKey()));
        Assert.Equal((int)Generator.Category.Misc, Generator.Order(new Keyring()));
        Assert.Equal((int)Generator.Category.Misc, Generator.Order(new TestItem()));
    }

    [Fact]
    public void EveryRegisteredType_Constructs()
    {
        Assert.NotEmpty(Generator.RegisteredTypes);
        foreach (var type in Generator.RegisteredTypes)
        {
            Assert.IsType<Item>(Activator.CreateInstance(type), exactMatch: false);
        }
    }

    [Fact]
    public void Registry_HoldsEveryWandAndRing_AlongsideTheOtherPortedClasses()
    {
        // 1 + 17 + 5 + 3 + 2 + 12 + 12 + 1 + 8 + 13 + 12 = 86
        // TODO: boomerang
        var expected = new[] { typeof(Gold) }
            .Concat(WeaponClasses)
            .Concat(ArmorClasses)
            .Concat([
                typeof(Food),
                typeof(Pasty),
                typeof(MysteryMeat),
                typeof(ChargrilledMeat),
                typeof(FrozenCarpaccio)
            ])
            .Concat(PotionClasses)
            .Concat(ScrollClasses)
            .Concat([typeof(Bomb)])
            .Concat(WandClasses)
            .Concat(RingClasses)
            .Concat([
                typeof(Firebloom.Seed),
                typeof(Icecap.Seed),
                typeof(Sorrowmoss.Seed),
                typeof(Dreamweed.Seed),
                typeof(Sungrass.Seed),
                typeof(Earthroot.Seed),
                typeof(Fadeleaf.Seed),
                typeof(Rotberry.Seed),
            ]);

        Assert.Equal(expected.Select(t => t.FullName)
                .OrderBy(n => n, StringComparer.Ordinal),
            Generator.RegisteredTypes.Select(t => t.FullName)
                .OrderBy(n => n, StringComparer.Ordinal));
    }

    [Fact]
    public void RandomType_BuildsTheZeroWeightKitAndLootClasses()
    {
        Assert.IsType<ShortSword>(Generator.Random(typeof(ShortSword)));
        Assert.IsType<MysteryMeat>(Generator.Random(typeof(MysteryMeat)));
        var darts = Assert.IsType<Dart>(Generator.Random(typeof(Dart)));
        Assert.InRange(darts.Quantity(), 5, 14);
        Assert.IsType<WandOfMagicMissile>(Generator.Random(typeof(WandOfMagicMissile)));
        Assert.IsType<RingOfHaggler>(Generator.Random(typeof(RingOfHaggler)));
        Assert.IsType<RingOfThorns>(Generator.Random(typeof(RingOfThorns)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void RandomWeapon_RollsTowClassesThenTwoItems_AndKeepsStrictlyCloserStrength(int potionsOfStrength)
    {
        Dungeon.PotionOfStrength = potionsOfStrength;
        Dungeon.Hero.STR = 25;
        var curStr = Hero.StartingStr + potionsOfStrength;
        var firstCloser = 0;
        var secondCloser = 0;
        var ties = 0;

        for (var seed = 1; seed <= 300; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var result = Generator.Random(Generator.Category.Weapon);
            var nextAfterGenerator = Random.Float();

            Random.Seed(seed);
            var first = (Weapon)Activator.CreateInstance(WeaponClasses[Random.Chances(WeaponChances)]);
            var second = (Weapon)Activator.CreateInstance(WeaponClasses[Random.Chances(WeaponChances)]);
            Assert.NotNull(first);
            Assert.NotNull(second);
            first.Random();
            second.Random();
            var nextAfterReplay = Random.Float();

            var d1 = Math.Abs(curStr - first.Str);
            var d2 = Math.Abs(curStr - second.Str);
            var expected = d1 < d2 ? first : second;
            if (d1 < d2)
            {
                firstCloser++;
            }
            else if (d1 > d2)
            {
                secondCloser++;
            }
            else
            {
                ties++;
            }

            var weapon = Assert.IsType<Weapon>(result, exactMatch: false);
            Assert.True(expected.GetType() == weapon.GetType(),
                $"seed {seed}: expected a {expected.GetType().Name}, got a {weapon.GetType().Name}");
            Assert.Equal(expected.Str, weapon.Str);
            Assert.Equal(expected.Level(), weapon.Level());
            Assert.Equal(expected.Cursed, weapon.Cursed);
            Assert.Equal(expected.Quantity(), weapon.Quantity());
            Assert.Equal(nextAfterReplay, nextAfterGenerator);
        }

        // All three branches occur, two same-STR classes (Dagger and Knuckles, say) tie on most rolls.
        Assert.True(firstCloser > 0 && secondCloser > 0 && ties > 0,
            $"first closer {firstCloser}, second closer {secondCloser}, ties {ties}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void RandomArmor_RollsTwoClassesThenTwoItems_AndKeepsTheStrictlyCloserStrength(int potionsOfStrength)
    {
        Dungeon.PotionOfStrength = potionsOfStrength;
        Dungeon.Hero.STR = 25;
        var curStr = Hero.StartingStr + potionsOfStrength;
        var firstCloser = 0;
        var secondCloser = 0;
        var ties = 0;

        for (var seed = 1; seed <= 300; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var result = Generator.Random(Generator.Category.Armor);
            var nextAfterGenerator = Random.Float();

            Random.Seed(seed);
            var tier1 = Random.Chances(ArmorChances) + 1; // ArmorClasses is ordered by tier
            var tier2 = Random.Chances(ArmorChances) + 1;
            var level1 = ArmorRolls.ReplayArmorRandom(out _);
            var level2 = ArmorRolls.ReplayArmorRandom(out _);
            var nextAfterReplay = Random.Float();

            var str1 = 7 + tier1 * 2 - level1;
            var str2 = 7 + tier2 * 2 - level2;
            var d1 = Math.Abs(curStr - str1);
            var d2 = Math.Abs(curStr - str2);
            var keepFirst = d1 < d2; // a tie keeps the second
            if (d1 < d2)
            {
                firstCloser++;
            }
            else if (d1 > d2)
            {
                secondCloser++;
            }
            else
            {
                ties++;
            }

            var armour = Assert.IsType<Armor>(result, exactMatch: false);
            var level = keepFirst ? level1 : level2;
            Assert.Equal(ArmorClasses[(keepFirst ? tier1 : tier2) - 1], armour.GetType());
            Assert.Equal(keepFirst ? str1 : str2, armour.Str);
            Assert.Equal(level, armour.Level());
            Assert.Equal(level < 0, armour.Cursed);
            Assert.Equal(nextAfterReplay, nextAfterGenerator);
        }

        Assert.True(firstCloser > 0 && secondCloser > 0 && ties > 0,
            $"first closer {firstCloser}, second closer {secondCloser}, ties {ties}");
    }

    [Fact]
    public void RandomCategory_Food_RollsARationOrAPasty_AndNeverMysteryMeat()
    {
        Type[] foodClasses = [typeof(Food), typeof(Pasty), typeof(MysteryMeat)];
        var rations = 0;
        var pasties = 0;

        for (var seed = 1; seed <= 200; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var result = Generator.Random(Generator.Category.Food);
            var nextAfterGenerator = Random.Float();

            Random.Seed(seed);
            var expected = foodClasses[Random.Chances([4, 1, 0])];
            var nextAfterReplay = Random.Float();

            Assert.NotNull(result);
            Assert.Equal(expected, result.GetType());
            Assert.Equal(nextAfterReplay, nextAfterGenerator);
            if (result.GetType() == typeof(Food))
            {
                rations++;
            }

            if (result.GetType() == typeof(Pasty))
            {
                pasties++;
            }
        }

        Assert.Equal(200, rations + pasties);
        Assert.InRange(pasties, 1, 199);
    }

    [Fact]
    public void RandomCategory_Potion_RollsOverTheRegisteredPotionsInTableOrder()
    {
        for (var seed = 1; seed <= 200; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var result = Generator.Random(Generator.Category.Potion);
            var nextAfterGenerator = Random.Float();

            Random.Seed(seed);
            var expected = PotionClasses[Random.Chances(PotionChances)];
            var nextAfterReplay = Random.Float();

            Assert.Equal(expected, result.GetType());
            Assert.Equal(nextAfterReplay, nextAfterGenerator);
        }
    }

    [Fact]
    public void RandomCategory_Scroll_RollsOverAllTwelveScrollsInTableOrder()
    {
        for (var seed = 1; seed <= 200; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var result = Generator.Random(Generator.Category.Scroll);
            var nextAfterGenerator = Random.Float();

            Random.Seed(seed);
            var expected = ScrollClasses[Random.Chances(ScrollChances)];
            var nextAfterReplay = Random.Float();

            Assert.Equal(expected, result.GetType());
            Assert.Equal(nextAfterReplay, nextAfterGenerator);
        }
    }

    [Fact]
    public void RandomType_BuildsTheZeroWeightQuotaClasses_ButNotTheUnregisteredPotions()
    {
        Assert.IsType<PotionOfStrength>(Generator.Random(typeof(PotionOfStrength)));
        Assert.IsType<PotionOfMight>(Generator.Random(typeof(PotionOfMight)));
        Assert.IsType<ScrollOfUpgrade>(Generator.Random(typeof(ScrollOfUpgrade)));
        Assert.IsType<PotionOfLiquidFlame>(Generator.Random(typeof(PotionOfLiquidFlame)));
        Assert.IsType<PotionOfFrost>(Generator.Random(typeof(PotionOfFrost)));
    }

    [Fact]
    public void Random_Potion_NowRollsAllTwelveClasses()
    {
        Assert.Equal(12, PotionClasses.Length);
        Assert.Equal(151f, PotionChances.Sum());
        var seen = new HashSet<Type>();
        for (var seed = 1; seed <= 400; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            seen.Add(Generator.Random(Generator.Category.Potion).GetType());
        }

        Assert.Contains(typeof(PotionOfLiquidFlame), seen);
        Assert.Contains(typeof(PotionOfFrost), seen);
        Assert.DoesNotContain(typeof(PotionOfStrength), seen); // weight 0
        Assert.DoesNotContain(typeof(PotionOfMight), seen);
    }

    [Fact]
    public void Random_Misc_IsAlwaysABomb()
    {
        for (var seed = 1; seed <= 50; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var bomb = Assert.IsType<Bomb>(Generator.Random(Generator.Category.Misc));
            Assert.InRange(bomb.Quantity(), 1, 3);
        }
    }

    [Fact]
    public void Registry_GivesTheMeats_ButNoTableRollsThem()
    {
        Assert.IsType<ChargrilledMeat>(Generator.Random(typeof(ChargrilledMeat)));
        Assert.IsType<FrozenCarpaccio>(Generator.Random(typeof(FrozenCarpaccio)));
        Assert.Contains(typeof(ChargrilledMeat), Generator.RegisteredTypes);
        Assert.Contains(typeof(FrozenCarpaccio), Generator.RegisteredTypes);
        for (var seed = 1; seed <= 300; seed++)
        {
            Random.Seed(seed);
            Generator.Reset();
            var food = Generator.Random(Generator.Category.Food);
            Assert.False(food is ChargrilledMeat or FrozenCarpaccio, $"seed {seed}");
            var any = Generator.Random();
            Assert.False(any is ChargrilledMeat or FrozenCarpaccio, $"seed {seed}");
        }
    }

    [Fact]
    public void GoldDoPickUp_AddsToTheTotals_ShowsTheValue_AndStaysOutOfTheBackpack()
    {
        LoadLevel(
            "###",
            "#.#",
            "###"
        );
        var hero = PlaceHero(TestLevel.At(1, 1));
        var view = new FakeCharView();
        hero.Sprite = view;

        Assert.True(new Gold(45).DoPickUp(hero));

        Assert.Equal(45, Dungeon.Gold);
        Assert.Equal(45, Statistics.GoldCollected);
        Assert.Contains((StatusColor.Neutral, "+45"), view.Statuses);
        Assert.IsType<Gold>(View.PickedUp[0]);
        Assert.Empty(hero.Belongings.Backpack.Items);
        Assert.Contains(View.Sounds, s => s.Id == Assets.SndGold);
    }

    [Fact]
    public void Gold_InfoAndBundle_FollowTheQuantity()
    {
        Assert.Equal("One gold coin. Collect gold coins to spend them later in a shop.", new Gold(1).Info());
        Assert.Equal("A pile of 7 gold coins. Collect gold coins to spend them later in a shop.", new Gold(7).Info());

        var bundle = new Bundle();
        bundle.Put("gold", new Gold(33));
        Assert.Equal(33, ((Gold)bundle.Get("gold")).Quantity());
    }

    private sealed class SureGnoll : Gnoll
    {
        public SureGnoll()
        {
            LootChance = 1f;
        }
    }

    [Fact]
    public void GnollDeath_WithinTheHeroLevelGate_DropsGoldWithAHop()
    {
        LoadLevel(
            "#####",
            "#...#",
            "#####"
        );
        PlaceHero(TestLevel.At(1, 1));
        Dungeon.Depth = 1;
        var gnoll = new SureGnoll { Pos = TestLevel.At(3, 1), Sprite = new FakeCharView() };
        GameScene.Add(gnoll);

        gnoll.Die(Dungeon.Hero);

        var heap = Dungeon.Level.Heaps[TestLevel.At(3, 1)];
        Assert.InRange(Assert.IsType<Gold>(heap.Peek()).Quantity(), 30, 59);
        Assert.Equal(1, ((FakeHeapView)heap.Sprite).Drops);
    }

    [Fact]
    public void GnollDeath_ToAHeroAboveMaxLvlPlusTwo_DoesNothing()
    {
        LoadLevel(
            "#####",
            "#...#",
            "#####"
        );
        PlaceHero(TestLevel.At(1, 1));
        Dungeon.Hero.Lvl = 11; // GnollMaxLvl = 8
        var gnoll = new SureGnoll { Pos = TestLevel.At(3, 1), Sprite = new FakeCharView() };
        GameScene.Add(gnoll);

        gnoll.Die(Dungeon.Hero);

        Assert.Empty(Dungeon.Level.Heaps);
    }
}