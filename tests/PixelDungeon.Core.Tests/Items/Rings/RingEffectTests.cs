using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Features;
using PixelDungeon.Core.Levels.Traps;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;

namespace PixelDungeon.Core.Tests.Items.Rings;

public class RingEffectTests : DungeonFixture
{
    private static readonly string[] Corridor =
    [
        "#########",
        "#.......#",
        "#########"
    ];

    private static readonly string[] SecretCorridor =
    [
        "#########",
        "#...S...#",
        "#########"
    ];

    private static readonly string[] Grass =
    [
        "###",
        "#\"#",
        "###"
    ];

    private sealed class Dummy : Char
    {
        public Dummy(int ht = 100)
        {
            HP = HT = ht;
        }

        protected override bool Act() => false;
    }

    private SpyHero Place(string[] rows = null)
    {
        LoadLevel(rows ?? Corridor);
        Dungeon.Hero = new SpyHero();
        var hero = (SpyHero)PlaceHero(TestLevel.At(1, 1));
        hero.HP = hero.HT = 100;
        return hero;
    }

    private static Dummy PlaceDummy(int cell)
    {
        var dummy = new Dummy { Pos = cell, Sprite = new FakeCharView() };
        Actor.OccupyCell(dummy);
        return dummy;
    }

    private static T Wear<T>(Hero hero, int level) where T : Ring, new()
    {
        var ring = new T();
        switch (level)
        {
            case > 0:
                ring.Upgrade(level);
                break;
            case < 0:
                ring.Degrade(-level);
                break;
        }

        ring.Activate(hero);
        return ring;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Accuracy_ScalesAttackSkillByOnePointFourToTheLevel(int level)
    {
        var hero = Place();
        var target = PlaceDummy(TestLevel.At(2, 1));
        Wear<RingOfAccuracy>(hero, level);

        Assert.Equal((int)(10 * (float)Math.Pow(1.4, level)), hero.AttackSkill(target));
    }

    [Fact]
    public void Accuracy_TwoRings_Stack()
    {
        var hero = Place();
        var target = PlaceDummy(TestLevel.At(2, 1));
        Wear<RingOfAccuracy>(hero, 1);
        Wear<RingOfAccuracy>(hero, 1);

        Assert.Equal((int)(10 * (float)Math.Pow(1.4, 2)), hero.AttackSkill(target));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Evasion_ScalesDefenseSkillByOnePointTwoToTheLevel(int level)
    {
        var hero = Place();
        hero.HeroClass = HeroClass.Rogue;
        var enemy = PlaceDummy(TestLevel.At(2, 1));
        Wear<RingOfEvasion>(hero, level);

        Assert.Equal((int)(5 * (float)Math.Pow(1.2, level)), hero.DefenseSkill(enemy));
    }

    [Fact]
    public void Haste_LevelTwo_SpendsTimeOverOnePointOneSquared()
    {
        var hero = Place();
        Wear<RingOfHaste>(hero, 2);
        var before = hero.TimeLeft;

        hero.Spend(1f);

        Assert.Equal(before + (float)(1f * Math.Pow(1.1, -2)), hero.TimeLeft);
    }

    [Fact]
    public void Haste_None_SpendsExactlyTheTime()
    {
        var hero = Place();
        var before = hero.TimeLeft;

        hero.Spend(1f);

        Assert.Equal(before + 1f, hero.TimeLeft);
    }

    [Fact]
    public void Thorns_ReflectsASeededShareBeforeEarthrootAbsorbs()
    {
        Hero hero = Place();
        var enemy = PlaceDummy(TestLevel.At(2, 1));
        Wear<RingOfThorns>(hero, 1);
        Buff.Affect<Earthroot.Armor>(hero).LevelValue = 1000;

        Random.Seed(5);
        var reflected = Random.IntRange(0, 10);
        Assert.True(reflected > 0);

        Random.Seed(5);
        var taken = hero.DefenseProc(enemy, 10);

        Assert.Equal(0, taken); // Earthroot soaked all of it
        Assert.Equal(100 - reflected, enemy.HP);
    }

    [Fact]
    public void Shadows_AddsItsLevelToStealth()
    {
        var hero = Place();
        var baseStealth = hero.Stealth();

        Wear<RingOfShadows>(hero, 2);

        Assert.Equal(baseStealth + 2, hero.Stealth());
    }

    [Fact]
    public void Detection_LevelTwo_SearchesThreeCellsOut()
    {
        Hero hero = Place(SecretCorridor);
        hero.Awareness = 1f;
        Assert.False(hero.Search(false)); // the door is three cells away

        Wear<RingOfDetection>(hero, 2);

        Assert.True(hero.Search(false));
        Assert.Equal(Terrain.Door, Dungeon.Level.Map[TestLevel.At(4, 1)]);
    }

    [Fact]
    public void Detection_Negative_HalvesTheSearchStrength()
    {
        var found = 0;
        for (var seed = 1; seed <= 40; seed++)
        {
            var hero = Place(["#####", "#.S.#", "#####"]);
            hero.Awareness = 1f;
            Wear<RingOfDetection>(hero, -1);

            Random.Seed(seed);
            var roll = Random.Float();
            Random.Seed(seed);
            var result = hero.Search(false);

            Assert.Equal(roll < 0.5f, result); // an awareness of 1 is halved to 0.5
            found += result ? 1 : 0;
        }

        Assert.InRange(found, 1, 39);
    }

    [Fact]
    public void Satiety_LevelTwo_SlowsHunger()
    {
        var hero = Place();
        hero.HeroClass = HeroClass.Warrior;
        var hunger = Buff.Affect<Hunger>(hero);
        Wear<RingOfSatiety>(hero, 2);

        hero.Spend(35f);
        Actor.Process();

        Assert.Equal(32f, hunger.HungerLevel); // four turns at STEP - 2
    }

    [Fact]
    public void Mending_LevelOne_DividesTheRegenerationDelayByOnePointTwo()
    {
        var hero = Place();
        Wear<RingOfMending>(hero, 1);
        var regen = Buff.Affect<Regeneration>(hero);
        var before = CooldownOf(regen);

        regen.ActForTest();

        Assert.Equal(before + (float)(10 / Math.Pow(1.2, 1)), CooldownOf(regen));
    }

    private static int GrassDrops(Char ch, int seeds)
    {
        var heaps = 0;
        for (var seed = 1; seed <= seeds; seed++)
        {
            Random.Seed(seed);
            Dungeon.Level.Heaps.Clear();
            HighGrass.Trample(Dungeon.Level, TestLevel.At(1, 1), ch);
            heaps += Dungeon.Level.Heaps.Count;
        }

        return heaps;
    }

    [Fact]
    public void Herbalism_RaisesTheSeedAndDewRolls()
    {
        Hero hero = Place(Grass);
        var without = GrassDrops(hero, 80);

        Wear<RingOfHerbalism>(hero, 20);
        var with = GrassDrops(hero, 80);

        Assert.True(with > without);
    }

    [Fact]
    public void Herbalism_Negative_StopsBothDrops()
    {
        var hero = Place(Grass);
        Wear<RingOfHerbalism>(hero, -2);

        Assert.Equal(0, GrassDrops(hero, 80));
    }

    [Fact]
    public void Elements_ShortensEachOfTheSevenDurationsAtLevelTwo()
    {
        var hero = Place();
        Wear<RingOfElements>(hero, 2); // (2 + 0.5 * 2) / (2 + 2) = 0.75

        Assert.Equal(0.75f * 8f, Burning.Duration(hero));
        Assert.Equal(0.75f * 5f, Frost.Duration(hero));
        Assert.Equal(0.75f * 10f, Paralysis.Duration(hero));
        Assert.Equal(0.75f * 10f, Slow.Duration(hero));
        Assert.Equal(0.75f * 10f, Vertigo.Duration(hero));
        Assert.Equal(0.75f * 40f, Weakness.Duration(hero));
        Assert.Equal(0.75f, Poison.DurationFactor(hero));
    }

    [Fact]
    public void Elements_Without_LeavesTheDurationsAlone()
    {
        Hero hero = Place();

        Assert.Equal(8f, Burning.Duration(hero));
        Assert.Equal(1f, Poison.DurationFactor(hero));
    }

    private static int FullSeed(int level)
    {
        for (var seed = 1;; seed++)
        {
            Random.Seed(seed);
            if (Random.Int(level + 3) >= 3)
            {
                return seed;
            }
        }
    }

    [Fact]
    public void Elements_ResistsBurningDamage_ButNotAFireboltWandSource()
    {
        var hero = Place();
        Wear<RingOfElements>(hero, 3);
        var seed = FullSeed(3);

        Random.Seed(seed);
        Random.Int(6);
        var cut = Random.IntRange(0, 20);

        Random.Seed(seed);
        hero.Damage(20, new Burning());
        Assert.Equal(100 - cut, hero.HP);

        hero.HP = 100;
        Random.Seed(seed);
        hero.Damage(20, new object());
        Assert.Equal(80, hero.HP);
    }

    [Fact]
    public void Elements_ResistsLightningTrapElectricity()
    {
        Hero hero = Place();
        Wear<RingOfElements>(hero, 3);
        var seed = FullSeed(3);

        Random.Seed(seed);
        Random.Int(6);
        var cut = Random.IntRange(0, 20);

        Random.Seed(seed);
        hero.Damage(20, LightningTrap.Lightning);

        Assert.Equal(100 - cut, hero.HP);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Elements_LevelZeroOrBelow_NeverRollsFull(int level)
    {
        Hero hero = Place();
        Wear<RingOfElements>(hero, level);

        for (var seed = 1; seed <= 30; seed++)
        {
            Random.Seed(seed);
            Assert.Empty(hero.Resistances());
        }
    }
}