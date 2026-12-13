using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;

namespace PixelDungeon.Core.Tests;

public class WandsAndRingsIntegrationTests : DungeonFixture
{
    private static readonly string[] GrassRoom =
    [
        "###############",
        "#..,,,,,,,,,,.#",
        "#..,,,,,,,,,,.#",
        "#..,,,,,,,,,,.#",
        "###############"
    ];

    private static int C(int x, int y = 1) => TestLevel.At(x, y);

    private sealed class Ticker : Char
    {
        public int Turns;

        public Ticker()
        {
            HP = HT = 1000;
        }

        protected override bool Act()
        {
            Turns++;
            Spend(1f);
            return true;
        }
    }

    private SpyHero Place(string[] rows)
    {
        LoadLevel(rows);
        Dungeon.Hero = new SpyHero { HeroClass = HeroClass.Rogue };
        var hero = (SpyHero)PlaceHero(C(1, 1));
        hero.Sprite = new FakeCharView();
        hero.HP = hero.HT = 1000;
        return hero;
    }

    private Rat AddRat(int x, int y)
    {
        var rat = new Rat { Pos = C(x, y), Sprite = new FakeCharView() };
        rat.HP = rat.HT = 1000;
        GameScene.Add(rat, 10f);
        return rat;
    }

    private void Zap(Wand wand, Hero hero, int cell)
    {
        wand.Execute(hero, Wand.AcZap);
        View.Answer(cell);
    }

    [Fact]
    public void FireboltAtARatInAGrassRoom_BurnsTheRoomThroughTheScheduler()
    {
        var hero = Place(GrassRoom);
        Actor.Process();
        var wand = new WandOfFirebolt();
        wand.Collect();
        var rat = AddRat(6, 2);

        Zap(wand, hero, C(6, 2));
        Assert.True(Dungeon.Level.Blobs.ContainsKey(typeof(Fire)));

        var grass = new List<int>();
        for (var y = 1; y <= 3; y++)
        {
            for (var x = 3; x <= 12; x++)
            {
                grass.Add(C(x, y));
            }
        }

        var rests = 0;
        while (rests < 300 && grass.Any(c => Dungeon.Level.Map[c] != Terrain.Embers))
        {
            hero.Rest(false);
            Actor.Process();
            rests++;
        }

        Assert.All(grass, c => Assert.Equal(Terrain.Embers, Dungeon.Level.Map[c]));
        Assert.True(hero.IsAlive());
    }

    [Fact]
    public void ZappingEveryWandOnce_LearnsAllTwelveKinds()
    {
        Wand.InitWoods();
        var hero = Place([
            "#####################",
            "#...................#",
            "#...................#",
            "#...................#",
            "#####################"
        ]);
        Wand[] wands =
        [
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
            new WandOfAvalanche()
        ];
        Assert.False(Wand.AllKnown());

        AddRat(15, 2);
        foreach (var wand in wands)
        {
            wand.Collect();
            hero.Pos = C(1, 2);
            Zap(wand, hero, C(15, 2));
        }

        Assert.True(Wand.AllKnown());
    }

    [Fact]
    public void HeroWearingHasteTwo_OutpacesARat()
    {
        var plain = HeroTurnsWhileATickerActs(0, 20);
        var hasty = HeroTurnsWhileATickerActs(2, 20);

        Assert.True(hasty > plain, $"hasty {hasty} should exceed plain {plain}");
    }

    private int HeroTurnsWhileATickerActs(int hasteLevel, int tickerTurns)
    {
        Dungeon.Reset();
        Random.Seed(1);
        GameScene.Instance = View;
        var hero = Place([
            "#####",
            "#...#",
            "#####",
        ]);
        if (hasteLevel > 0)
        {
            var ring = new RingOfHaste();
            ring.Upgrade(hasteLevel);
            ring.Activate(hero);
        }

        var ticker = new Ticker { Pos = C(3, 1), Sprite = new FakeCharView() };
        Actor.AddDelayed(ticker, 1f);
        Actor.Process();

        var heroTurns = 0;
        while (ticker.Turns < tickerTurns && heroTurns < 1000)
        {
            hero.Rest(false);
            Actor.Process();
            heroTurns++;
        }

        return heroTurns;
    }

    [Fact]
    public void ReachSwap_CompletesAndTheSchedulerContinues()
    {
        var hero = Place([
            "###############",
            "#.............#",
            "###############"
        ]);
        Actor.Process();
        var wand = new WandOfReach();
        wand.Collect();
        var rat = AddRat(4, 1);
        var ready = View.ReadyCount;

        Zap(wand, hero, C(12, 1));
        Actor.Process();

        Assert.Equal(C(4, 1), hero.Pos);
        Assert.Equal(C(1, 1), rat.Pos);

        for (var i = 0; i < 5; i++)
        {
            hero.Rest(false);
            Actor.Process();
        }

        Assert.True(View.ReadyCount > ready);
        Assert.True(hero.IsAlive());
    }

    [Fact]
    public void GeneratedSewerLevelsWithWandsAndRings_BuildCleanly()
    {
        var sawWandOrRing = false;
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
                foreach (var heap in level.Heaps.Values)
                {
                    Assert.True(heap.Items.Count > 0, $"{where} has an empty heap");
                    sawWandOrRing |= heap.Items.Any(i => i is Wand or Ring);
                }
            }
        }

        Assert.True(sawWandOrRing, "no seed or depth generated a wand or a ring");
    }
}