using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Items.Food;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Features;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests;

public class ElementsIntegrationTests : DungeonFixture
{
    private static readonly string[] GrassRoom =
    [
        "###########",
        "#..,,,,,,,#",
        "#..,,F,,,,#",
        "#..,,,,,,,#",
        "###########"
    ];

    private static readonly string[] PotRoom =
    [
        "#########",
        "#PPPPPPP#",
        "#PPAPPPP#",
        "#PPPPPPP#",
        "#########"
    ];

    private static int C(int x, int y = 1) => TestLevel.At(x, y);

    [Fact]
    public void FireTrapInAGrassRoom_BurnsItToEmbersThroughTheScheduler()
    {
        LoadLevel(GrassRoom);
        var hero = PlaceHero(C(1, 2));
        hero.Sprite = new FakeCharView();
        hero.HP = hero.HT = 1000;
        Actor.Process();

        Dungeon.Level.Press(C(5, 2), hero);
        Assert.True(Dungeon.Level.Blobs.ContainsKey(typeof(Fire)));
        Assert.Equal(Terrain.InactiveTrap, Dungeon.Level.Map[C(5, 2)]);

        var grass = new List<int>();
        for (var y = 1; y <= 3; y++)
        for (var x = 3; x <= 9; x++)
            if (C(x, y) != C(5, 2))
                grass.Add(C(x, y));

        var rests = 0;
        while (rests < 200 && grass.Any(c => Dungeon.Level.Map[c] != Terrain.Embers))
        {
            hero.Rest(false);
            Actor.Process();
            rests++;
        }

        Assert.All(grass, c => Assert.Equal(Terrain.Embers, Dungeon.Level.Map[c]));
        Assert.True(hero.IsAlive());
    }

    [Fact]
    public void BurningHeroCarryingMeat_EndsWithChargrilledMeat()
    {
        LoadLevel(PotRoom);
        var hero = PlaceHero(C(1));
        hero.Sprite = new FakeCharView();
        hero.HP = hero.HT = 1000;
        hero.Belongings.Backpack.Items.Clear();
        new MysteryMeat().Collect();
        Actor.Process();

        Buff.Affect<Burning>(hero).Reignite(hero);

        var rests = 0;
        while (rests < 50 && hero.Belongings.GetItem(typeof(ChargrilledMeat)) == null)
        {
            hero.Rest(false);
            Actor.Process();
            rests++;
        }

        Assert.NotNull(hero.Belongings.GetItem(typeof(ChargrilledMeat)));
        Assert.Null(hero.Belongings.GetItem(typeof(MysteryMeat)));
        Assert.True(View.Logged("mystery meat burns up!"));
    }

    [Fact]
    public void ThreeSeedsCastIntoAPot_BrewOnePotion()
    {
        LoadLevel(PotRoom);
        var hero = PlaceHero(C(1));
        hero.Sprite = new FakeCharView();
        hero.Belongings.Backpack.Items.Clear();
        var pot = C(3, 2);
        Statistics.PotionsCooked = 0;

        for (var i = 0; i < 3; i++)
        {
            var seed = new Firebloom.Seed();
            seed.Collect();
        }

        Actor.Process();

        for (var i = 0; i < 3; i++)
        {
            AlchemyPot.Operate(hero, pot);
            var selection = Assert.Single(View.ItemSelections.Skip(i));
            Assert.Equal(BagMode.Seed, selection.Mode);
            View.ChooseItem(hero.Belongings.GetItem(typeof(Firebloom.Seed)));
            hero.OnOperateComplete();
            Actor.Process();
        }

        Assert.Equal(1, Statistics.PotionsCooked);
        Assert.Null(hero.Belongings.GetItem(typeof(Firebloom.Seed)));
        Assert.Contains(Dungeon.Level.Heaps.Values, h => h.Items.Any(i => i is Potion));
        Assert.DoesNotContain(Dungeon.Level.Heaps.Values, h => h.Items.Any(i => i is Plant.Seed));
    }

    [Fact]
    public void AllTwelvePotions_CanBeLearntByDrinking()
    {
        LoadLevel(PotRoom);
        var hero = PlaceHero(C(1));
        hero.Sprite = new FakeCharView();
        hero.HP = hero.HT = 1000;
        Actor.Process();

        var all = (Type[])typeof(Potion)
            .GetField("Potions", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;
        Assert.Equal(12, all.Length);

        foreach (var type in all)
        {
            var potion = (Potion)Activator.CreateInstance(type)!;
            // Learning eleven leaves one unknown class, which the status handler then counts as known (the Java's process of elimination).
            if (type != all[^1]) Assert.False(potion.IsKnown(), type.Name);
            potion.Collect();
            potion.Execute(hero); // DRINK
            hero.OnOperateComplete();
            Assert.True(potion.IsKnown(), type.Name);
            Assert.Contains(type, Potion.GetKnown());

            // Clear what the last one left behind so the next is drunk in a clean room.
            foreach (var buff in hero.Buffs().ToList()) Buff.Detach(buff);
            Dungeon.Level.Blobs.Clear();
            hero.HP = hero.HT;
        }

        Assert.True(Potion.AllKnown());
        Assert.Empty(Potion.GetUnknown());
    }

    private static bool Connected(Level level, int from, int to)
    {
        var seen = new bool[Level.Length];
        var queue = new Queue<int>();
        queue.Enqueue(from);
        seen[from] = true;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            if (cell == to) return true;
            foreach (var offset in Level.Neighbours8)
            {
                var n = cell + offset;
                if (n < 0 || n >= Level.Length || seen[n]) continue;
                if (!Level.Passable[n] && !Level.Avoid[n] && !Level.Secret[n]) continue;
                seen[n] = true;
                queue.Enqueue(n);
            }
        }

        return false;
    }

    [Fact]
    public void GeneratedSewerLevelsWithLiveTraps_BuildCleanly()
    {
        for (var depth = 1; depth <= 4; depth++)
        {
            for (var seed = 1; seed <= 20; seed++)
            {
                Random.Seed(seed);
                Dungeon.Depth = depth;
                var level = new SewerLevel();
                level.Create();
                Dungeon.Level = level;

                var where = $"depth {depth} seed {seed}";
                Assert.Equal(Terrain.Entrance, level.Map[level.Entrance]);
                Assert.Equal(Terrain.Exit, level.Map[level.Exit]);
                Assert.True(Connected(level, level.Entrance, level.Exit), $"{where} has no path");
            }
        }
    }
}