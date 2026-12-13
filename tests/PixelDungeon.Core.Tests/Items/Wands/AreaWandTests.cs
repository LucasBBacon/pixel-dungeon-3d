using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Effects;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items.Wands;

public class AreaWandTests : DungeonFixture
{
    private static readonly string[] Corridor =
    [
        "###############",
        "#.............#",
        "###############"
    ];

    // The bolt flies on to the last open cell, so these walls stop it at C(8).
    private static string[] Short(char end = '.') =>
    [
        "###############",
        "#......." + end + "#....#",
        "###############"
    ];

    private static int C(int x) => TestLevel.At(x, 1);

    private TestLevel _level;

    private SpyHero Place(string[] rows = null, int heroX = 1)
    {
        _level = LoadLevel(rows ?? Corridor);
        Dungeon.Hero = new SpyHero { HeroClass = HeroClass.Rogue };
        var hero = (SpyHero)PlaceHero(C(heroX));
        hero.Sprite = new FakeCharView();
        return hero;
    }

    private Rat AddRat(int x, int hp = 100)
    {
        var rat = new Rat { Pos = C(x), Sprite = new FakeCharView() };
        rat.HP = rat.HT = hp;
        GameScene.Add(rat, 10f);
        return rat;
    }

    private void Zap(Wand wand, Hero hero, int cell)
    {
        wand.Execute(hero, Wand.AcZap);
        View.Answer(cell);
    }

    private static void Direct(Wand wand, Hero hero, string method, params object[] args)
    {
        wand.Execute(hero, Wand.AcZap);
        typeof(Wand).Assembly
            .GetType(wand.GetType().FullName)
            .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(wand, args);
    }

    private static Wand Upgraded(Wand wand, int levels)
    {
        if (levels > 0)
        {
            wand.Upgrade(levels);
        }

        wand.Collect();
        return wand;
    }

    private static Wand Make(string name) =>
        (Wand)Activator.CreateInstance(typeof(Wand).Assembly.GetType("PixelDungeon.Core.Items.Wands." + name));

    [Theory]
    [InlineData("WandOfLightning", "Wand of Lightning",
        "This wand conjures forth deadly arcs of electricity, which deal damage to several creatures standing close to each other.")]
    [InlineData("WandOfDisintegration", "Wand of Disintegration",
        "This wand emits a beam of destructive energy, which pierces all creatures in its way. The more targets it hits, the more damage it inflicts to each of them.")]
    [InlineData("WandOfAvalanche", "Wand of Avalanche",
        "When a discharge of this wand hits a wall (or any other solid obstacle) it causes an avalanche of stones, damaging and stunning all creatures in the affected area.")]
    [InlineData("WandOfRegrowth", "Wand of Regrowth",
        "\"When life ceases new life always begins to grow... The eternal cycle always remains!\"")]
    [InlineData("WandOfFlock", "Wand of Flock",
        "A flick of this wand summons a flock of magic sheep, creating temporary impenetrable obstacle.")]
    [InlineData("WandOfReach", "Wand of Reach",
        "This utility wand can be used to grab objects from a distance and to switch places with enemies. Waves of magic force radiated from it will affect all cells on their way triggering traps, trampling high vegetation, opening closed doors and closing open ones.")]
    public void EveryAreaWand_NameAndDesc(string type, string name, string desc)
    {
        var wand = Make(type);

        Assert.Equal(name, wand.NameValue);
        Assert.Equal(desc, wand.Desc());
    }

    // ---- Lightning ----

    [Fact]
    public void Lightning_ChainsThroughThreeAdjacentRats_HalvingAtMost()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfLightning(), 0);
        Rat a = AddRat(5), b = AddRat(6), c = AddRat(7);

        Random.Seed(11);
        var d0 = Random.Int(5, 10);
        Random.Int(1);
        var d1 = Random.Int(d0 / 2, d0);
        Random.Int(1);
        var d2 = Random.Int(d1 / 2, d1);
        Random.Seed(11);
        Zap(wand, hero, C(5));

        Assert.True(d1 <= d0 && d2 <= d1);
        Assert.Equal(100 - d0, a.HP);
        Assert.Equal(100 - d1, b.HP);
        Assert.Equal(100 - d2, c.HP);
        var (cells, length) = View.Lightnings[^1];
        Assert.Equal(4, length);
        Assert.Equal(new[] { hero.Pos, C(5), C(6), C(7) }, cells.Take(4).ToArray());
        Assert.Equal(1, ((FakeCharView)a.Sprite).Flashes);
        Assert.Contains((0xFFFFFFFF, 3), ((FakeCharView)a.Sprite).BurstLog);
    }

    [Fact]
    public void Lightning_TargetInWater_TakesDoubleDamage()
    {
        var hero = Place([
            "###############",
            "#....~........#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfLightning(), 0);
        var rat = AddRat(5);

        Random.Seed(4);
        var d0 = Random.Int(5, 10);
        Random.Seed(4);
        Zap(wand, hero, C(5));

        Assert.Equal(100 - 2 * d0, rat.HP);
    }

    [Fact]
    public void Lightning_IsResistedByTheRingOfElements()
    {
        var hero = Place();
        hero.HP = hero.HT = 100;
        var ring = new RingOfElements();
        ring.Upgrade(3);
        ring.Activate(hero);
        var wand = Upgraded(new WandOfLightning(), 0);

        var seed = 1;
        int cut;
        while (true)
        {
            Random.Seed(seed);
            var d0 = Random.Int(5, 10);
            if (Random.Int(6) >= 3)
            {
                cut = Random.IntRange(0, d0);
                break;
            }

            seed++;
        }

        Random.Seed(seed);
        Direct(wand, hero, "Fx", hero.Pos, (Action)(() => { }));

        Assert.Equal(100 - cut, hero.HP);
    }

    [Fact]
    public void Lightning_NoTarget_ArcsToTheCellWithSparks()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfLightning(), 0);

        Zap(wand, hero, C(6));

        var (cells, length) = View.Lightnings[^1];
        Assert.Equal(2, length);
        Assert.Equal(hero.Pos, cells[0]);
        Assert.Contains((cells[1], 0xFFFFFFFFu, 3), View.Splashes);
        Assert.Equal(1, wand.MaxCharges - wand.CurCharges);
    }

    [Fact]
    public void Lightning_StrikingTheHero_Shakes()
    {
        var hero = Place();
        hero.HP = hero.HT = 100;
        var wand = Upgraded(new WandOfLightning(), 0);

        Direct(wand, hero, "Fx", hero.Pos, (Action)(() => { }));

        Assert.Contains((2f, 0.3f), View.Shakes);
        Assert.Equal(1, ((FakeCharView)hero.Sprite).Flashes);
    }

    [Fact]
    public void Disintegration_HitsEveryCharacterOnTheBeam_WithSharedDamage()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfDisintegration(), 0); // beam length 4: cells 2, 3, 4
        Rat a = AddRat(2), b = AddRat(4), beyond = AddRat(6);

        Random.Seed(9);
        for (var i = 0; i < 3; i++)
        {
            Random.IntRange(1, 2);
        }

        const int lvl = 0 + 2; // power + the two characters struck
        var da = Random.NormalIntRange(lvl, 8 + lvl * lvl / 3);
        Random.IntRange(1, 2);
        var db = Random.NormalIntRange(lvl, 8 + lvl * lvl / 3);
        Random.Seed(9);
        Zap(wand, hero, C(8));

        Assert.Equal(100 - da, a.HP);
        Assert.Equal(100 - db, b.HP);
        Assert.Equal(100, beyond.HP);
        Assert.Equal(1, ((FakeCharView)a.Sprite).Flashes);
        foreach (var x in new[] { 2, 3, 4 })
        {
            Assert.Contains(View.Splashes, s => s.Cell == C(x) && s is { Color: 0xFF900055u, N: >= 1 and <= 2 });
        }

        Assert.Contains(((FakeCharView)a.Sprite).BurstLog, b => b.Item1 == 0xFF900055u);
    }

    [Fact]
    public void Disintegration_BurnsDoorsAndSigns_CutsHighGrass_AndDrawsTheRay()
    {
        var hero = Place([
            "###############",
            "#.!\"..........#", // high grass blocks sight, so the beam ends on it
            "###############"
        ]);
        var wand = Upgraded(new WandOfDisintegration(), 2); // beam length 6

        Zap(wand, hero, C(10));

        Assert.NotEqual(Terrain.Sign, Dungeon.Level.Map[C(2)]);
        Assert.Equal(Terrain.Grass, Dungeon.Level.Map[C(3)]);
        Assert.Contains(C(2), View.UpdatedCells);
        Assert.Contains(C(3), View.UpdatedCells);
        Assert.Equal((hero.Pos, C(3)), View.DeathRays[^1]);

        // A door blocks sight too, so it is the last cell of its beam
        hero = Place([
            "###############",
            "#.+...........#",
            "###############"
        ]);
        wand = Upgraded(new WandOfDisintegration(), 2);

        Zap(wand, hero, C(10));

        Assert.NotEqual(Terrain.Door, Dungeon.Level.Map[C(2)]);
        Assert.Equal((hero.Pos, C(2)), View.DeathRays[^1]);
    }

    [Fact]
    public void Disintegration_BeamLength_IgnoresTheRingOfPower()
    {
        var hero = Place();
        var ring = new RingOfPower();
        ring.Upgrade(3);
        ring.Activate(hero);
        var wand = Upgraded(new WandOfDisintegration(), 0);
        Rat inside = AddRat(4), outside = AddRat(5);

        Zap(wand, hero, C(10));

        Assert.Equal((hero.Pos, C(4)), View.DeathRays[^1]); // Level() + 4 = 4 cells, not Power() + 4
        Assert.True(inside.HP < 100);
        Assert.Equal(100, outside.HP);
    }

    // ---- Avalanche ----

    // avalanche lands on last floor cell before wall, C(13)
    [Fact]
    public void Avalanche_RadiusGrowsWithPower()
    {
        foreach (var (power, size) in new[] { (0, 1), (2, 1), (3, 2), (5, 2) })
        {
            var hero = Place();
            var wand = Upgraded(new WandOfAvalanche(), power);
            var rats = Enumerable
                .Range(8, 6)
                .Select(x => AddRat(x))
                .ToArray(); // C(8)..C(13)

            Zap(wand, hero, C(13));

            for (var x = 8; x <= 13; x++)
            {
                var inside = 13 - x <= size;
                Assert.True(inside == rats[x - 8].HP < 100, $"power {power}: cell {x}");
            }
        }
    }

    [Fact]
    public void Avalanche_DamageFallsWithDistance_AndMayParalyse()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfAvalanche(), 3); // size 2
        Rat r11 = AddRat(11), r12 = AddRat(12), r13 = AddRat(13);

        Random.Seed(21);
        var expected = new Dictionary<int, (int Damage, bool Paralysed)>();
        foreach (var x in new[] { 11, 12, 13 })
        {
            var d = 13 - x;
            var dmg = Random.Int(2, 6 + (2 - d) * 2);
            var para = Random.Int(2 + d) == 0;
            if (para)
            {
                Random.IntRange(2, 6);
            }

            expected[x] = (dmg, para);
        }

        Random.Seed(21);
        Zap(wand, hero, C(13));

        Assert.Equal(100 - expected[11].Damage, r11.HP);
        Assert.Equal(100 - expected[12].Damage, r12.HP);
        Assert.Equal(100 - expected[13].Damage, r13.HP);
        Assert.Equal(expected[11].Paralysed, r11.GetBuff<Paralysis>() != null);
        Assert.Equal(expected[12].Paralysed, r12.GetBuff<Paralysis>() != null);
        Assert.Equal(expected[13].Paralysed, r13.GetBuff<Paralysis>() != null);
        Assert.Contains(View.Sounds, s => s.Id == Assets.SndRocks);
    }

    [Fact]
    public void Avalanche_PressesEmptyCells()
    {
        var hero = Place([
            "###############",
            "#...........T.#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfAvalanche(), 0);

        Zap(wand, hero, C(13));

        Assert.Contains(View.AddedBlobs, b => b is ToxicGas);
    }

    [Fact]
    public void Avalanche_ShakesOnce_WithTheLargestVisibleRing()
    {
        var hero = Place([
            "###############",
            "#...........~.#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfAvalanche(), 3); // size 2
        foreach (var x in new[] { 11, 12, 13 })
        {
            Dungeon.Visible[C(x)] = true;
        }

        Zap(wand, hero, C(13));

        Assert.Single(View.Shakes);
        Assert.Equal((3f, 0.07f * (3 + 2)), View.Shakes[0]);
        Assert.Contains((C(13), 0xFF888877u, 3 + 2), View.Splashes);
        Assert.Contains((C(11), 0xFF888877u, 3 + 0), View.Splashes);
        Assert.Contains(C(12), View.Ripples);
        Assert.DoesNotContain(C(10), View.Ripples);
    }

    [Fact]
    public void Avalanche_KillsItsUser_RecordsTheWandCause()
    {
        var hero = Place(heroX: 12);
        hero.HP = 1;
        var wand = Upgraded(new WandOfAvalanche(), 0);

        Zap(wand, hero, C(13)); // the avalanche lands beside the hero, inside its radius

        Assert.False(hero.IsAlive());
        Assert.Equal(TextUtils.Format(ResultDescriptions.Wand, "Wand of Avalanche", Dungeon.Depth),
            Dungeon.ResultDescription);
        Assert.True(View.Logged("You killed yourself with your own Wand of Avalanche..."));
    }

    // ---- Regrowth ----

    private static void Act(Actor actor) =>
        typeof(Actor)
            .GetMethod("Act", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(actor, null);

    [Fact]
    public void Regrowth_PathFloorBecomesGrass_AndTHeTargetSeedsTheBlob()
    {
        var hero = Place(Short());
        var wand = Upgraded(new WandOfRegrowth(), 0);

        Zap(wand, hero, C(8));

        foreach (var x in new[] { 2, 3, 4, 5, 6, 7 })
        {
            Assert.Equal(Terrain.Grass, Dungeon.Level.Map[C(x)]);
            Assert.Contains(C(x), View.UpdatedCells);
        }

        Assert.Equal(Terrain.Empty, Dungeon.Level.Map[C(8)]);
        var blob = (Regrowth)Dungeon.Level.Blobs[typeof(Regrowth)];
        Assert.Equal((0 + 2) * 20, blob.Cur[C(8)]);
        Assert.Contains(View.AddedBlobs, b => b is Regrowth);
    }

    [Fact]
    public void Regrowth_OnWater_LogsNothingHappened()
    {
        var hero = Place(Short('~'));
        var wand = Upgraded(new WandOfRegrowth(), 0);

        Zap(wand, hero, C(8)); // water: not a cell regrowth takes

        Assert.True(View.Logged("nothing happened"));
        Assert.DoesNotContain(View.AddedBlobs, b => b is Regrowth);
    }

    [Fact]
    public void RegrowthBlob_AlwaysGrowsHighGrass_EvenBelowTen()
    {
        Place();
        GameScene.Add(Blob.Seed<Regrowth>(C(5), 6)); // 6 is not above 9, so the Java's c1 is GRASS

        Act((Regrowth)Dungeon.Level.Blobs[typeof(Regrowth)]);

        Assert.Equal(Terrain.HighGrass, Dungeon.Level.Map[C(5)]);
        Assert.Equal(Terrain.HighGrass, Dungeon.Level.Map[C(4)]);
    }

    [Fact]
    public void RegrowthBlob_RootsACharacterEachTurn()
    {
        Place();
        var rat = AddRat(5);
        GameScene.Add(Blob.Seed<Regrowth>(C(5), 30));

        Act((Regrowth)Dungeon.Level.Blobs[typeof(Regrowth)]);

        Assert.NotNull(rat.GetBuff<Roots>());
        Assert.True(rat.Rooted);
    }

    [Fact]
    public void Regrowth_Bundle_RoundTrips()
    {
        Place();
        var blob = new Regrowth();
        blob.Seed(C(3), 9);
        var bundle = new Bundle();

        bundle.Put("gas", blob);
        var restored = (Regrowth)bundle.Get("gas");

        Assert.Equal(9, restored.Cur[C(3)]);
        Assert.Equal(9, restored.Volume);
        Assert.Null(restored.TileDesc());
    }

    // ---- Flock ----

    private static List<WandOfFlock.Sheep> Sheep() =>
        Dungeon.Level.Mobs
            .OfType<WandOfFlock.Sheep>()
            .OrderBy(s => s.Pos)
            .ToList();

    [Fact]
    public void Flock_PlacesPowerPlusTwoSheep_NearestFirst()
    {
        var hero = Place(Short());
        var wand = Upgraded(new WandOfFlock(), 1); // n = 3, lifespan 4

        Zap(wand, hero, C(8));

        Assert.Equal(new[] { C(6), C(7), C(8) }, Sheep().Select(s => s.Pos).ToArray());
        Assert.All(Sheep(), s => Assert.Equal(4f, s.Lifespan));
        Assert.Equal(3, View.AddedMobs.Count(m => m is WandOfFlock.Sheep));
        Assert.Contains((C(8), 0xFFEEEEEEu, 4), View.Splashes);
        Assert.Contains((C(7), 0xFFEEEEEEu, 4), View.Splashes);
    }

    [Fact]
    public void Flock_AtAMob_StartsOneRingOut()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfFlock(), 1); // n = 3
        AddRat(2);

        Zap(wand, hero, C(2)); // too close to step back, so the sheep start one cell out

        Assert.Equal(new[] { C(3), C(4) }, Sheep().Select(s => s.Pos).ToArray());
    }

    [Fact]
    public void Sheep_CannotBeHurt_AndFadesAfterItsLifespan()
    {
        var hero = Place(Short());
        var wand = Upgraded(new WandOfFlock(), 0); // lifespan 3
        Zap(wand, hero, C(8));
        var sheep = Sheep()[0];
        sheep.Sprite = new FakeCharView();

        sheep.Damage(50, this);
        Assert.Equal(1, sheep.HP);

        Act(sheep);
        Assert.InRange(CooldownOf(sheep), 3f, 5f);
        Assert.Equal(1, sheep.HP);

        Act(sheep);

        Assert.Equal(0, sheep.HP);
        Assert.DoesNotContain(sheep, Dungeon.Level.Mobs);
        Assert.True(((FakeCharView)sheep.Sprite).Died);
    }

    [Fact]
    public void Sheep_Interact_Baas()
    {
        Place();
        var sheep = new WandOfFlock.Sheep();

        sheep.Interact();

        Assert.Contains(["Baa!", "Baa?", "Baa.", "Baa..."], q => View.Logged("sheep: \"" + q + "\""));
        Assert.StartsWith("This is a magic sheep.", sheep.Description());
        Assert.Equal("sheep", sheep.Name);
    }

    [Fact]
    public void Flock_SheepOnAFireTrap_SpringsItAndSurvives()
    {
        var hero = Place([
            "###############",
            "#.......F#....#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfFlock(), 0); // the first sheep stands on the trap

        Zap(wand, hero, C(8));

        Assert.Equal(Terrain.InactiveTrap, Dungeon.Level.Map[C(8)]);
        Assert.Contains(View.AddedBlobs, b => b is Fire);
        var fire = (Fire)Dungeon.Level.Blobs[typeof(Fire)];
        Assert.True(fire.Cur[C(8)] > 0);
        var sheep = Sheep().Single(s => s.Pos == C(8));
        sheep.Sprite = new FakeCharView();
        Assert.Equal(1, sheep.HP);

        Act(fire);
        Assert.Equal(1, sheep.HP);

        Act(sheep);
        Act(sheep);
        Assert.Equal(0, sheep.HP);
        Assert.DoesNotContain(sheep, Dungeon.Level.Mobs);
    }

    // ---- Swap ----

    [Fact]
    public void Swap_NullView_SwapsAndTheSchedulerMovesOn()
    {
        var hero = Place();
        var rat = AddRat(5);
        var ready = View.ReadyCount;

        Actor.AddDelayed(new Swap(hero, rat), -1);
        Actor.Process();

        Assert.Equal(C(5), hero.Pos);
        Assert.Equal(C(1), rat.Pos);
        Assert.Equal(ready, View.ReadyCount);

        Actor.Process();

        Assert.True(View.ReadyCount > ready);
    }

    [Fact]
    public void Swap_HeldSlides_WaitsUntilBothFinish()
    {
        var hero = Place();
        var rat = AddRat(5);
        var heroView = (FakeCharView)hero.Sprite;
        var ratView = (FakeCharView)rat.Sprite;
        heroView.HoldSlides = ratView.HoldSlides = true;

        Actor.AddDelayed(new Swap(hero, rat), -1);
        Actor.Process();

        Assert.Equal((C(1), C(5), 0.4f), heroView.Slides.Single());
        Assert.Equal((C(5), C(1), 0.4f), ratView.Slides.Single());
        Assert.Equal(C(1), hero.Pos);
        Actor.Process();
        Assert.Equal(C(1), hero.Pos);
        Assert.Single(heroView.Slides);

        heroView.CompleteSlides();
        Assert.Equal(C(1), hero.Pos);
        ratView.CompleteSlides();

        Assert.Equal(C(5), hero.Pos);
        Assert.Equal(C(1), rat.Pos);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Swap_BothPressTheirNewCells_UnlessFlying(bool ratFlies)
    {
        var hero = Place([
            "###############",
            "#T...F........#",
            "###############"
        ]);
        var rat = AddRat(5);
        rat.Flying = ratFlies;

        Actor.AddDelayed(new Swap(hero, rat), -1);
        Actor.Process();

        Assert.Equal(Terrain.InactiveTrap, Dungeon.Level.Map[C(5)]); // the hero pressed the fire trap
        Assert.Equal(ratFlies ? Terrain.ToxicTrap : Terrain.InactiveTrap, Dungeon.Level.Map[C(1)]);
        Assert.Contains(View.AddedBlobs, b => b is Fire);
    }

    // ---- Reach ----

    private static Heap HeapAt(int cell, Item item) => Dungeon.Level.Drop(item, cell);

    [Fact]
    public void Reach_PullsAHeapIntoPack_LoggingKnownUpgradesPositively()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfReach(), 0);
        new ScrollOfUpgrade().SetKnown();
        HeapAt(C(3), new ScrollOfUpgrade());

        Zap(wand, hero, C(12));

        Assert.False(Dungeon.Level.Heaps.ContainsKey(C(3)));
        Assert.Contains(hero.Belongings.Backpack.Items, i => i is ScrollOfUpgrade);
        Assert.Contains(View.Logs, l => l is
        {
            Kind: LogKind.Positive,
            Text: "You have magically transported Scroll of Upgrade into your backpack"
        });

        HeapAt(C(4), new Gold(7));
        Zap(wand, hero, C(12));

        Assert.Contains(View.Logs, l => l.Kind == LogKind.Info && l.Text.StartsWith("You have magically transported"));
    }

    [Fact]
    public void Reach_ADewdrop_LogsNothingAboutTheTransport()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfReach(), 0);
        HeapAt(C(3), new Dewdrop());

        Zap(wand, hero, C(12));

        Assert.False(Dungeon.Level.Heaps.ContainsKey(C(3)));
        Assert.False(View.Logged("magically transported"));
    }

    [Fact]
    public void Reach_FullPack_DropsTheItemAtTheUser()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfReach(), 0);
        hero.Belongings.Backpack.Size = hero.Belongings.Backpack.Items.Count;
        var scroll = new ScrollOfUpgrade();
        HeapAt(C(3), scroll);

        Zap(wand, hero, C(12));

        Assert.False(Dungeon.Level.Heaps.ContainsKey(C(3)));
        Assert.Contains(scroll, Dungeon.Level.Heaps[hero.Pos].Items);
        Assert.False(View.Logged("magically transported"));
    }

    [Fact]
    public void Reach_OpensAChest()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfReach(), 0);
        var chest = HeapAt(C(3), new Gold(5));
        chest.Type = HeapType.Chest;

        Zap(wand, hero, C(12));

        Assert.Equal(HeapType.Heap, chest.Type);
        Assert.Equal(C(3), chest.Pos);
    }

    [Fact]
    public void Reach_ClosesAnOpenDoor_AndOpensAClosedOne()
    {
        var hero = Place([
            "###############",
            // A closed door is solid, so the beam ends on the one it opens.
            "#./+..........#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfReach(), 0);
        var observed = View.ObserveCount;

        Zap(wand, hero, C(12));

        Assert.Equal(Terrain.Door, Dungeon.Level.Map[C(2)]);
        Assert.Equal(Terrain.OpenDoor, Dungeon.Level.Map[C(3)]);
        Assert.Contains(C(3), View.UpdatedCells);
        Assert.True(View.ObserveCount > observed);
    }
    
    [Fact]
    public void Reach_OnWater_Ripples()
    {
        var hero = Place([
            "###############",
            "#.~...........#",
            "###############"
        ]);
        var wand = Upgraded(new WandOfReach(), 0);

        Zap(wand, hero, C(12));

        Assert.Equal(new[] { C(2) }, View.Ripples.Take(1).ToArray());
    }
    
    [Fact]
    public void Reach_AtAMob_SwapsPlaces()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfReach(), 0);
        var rat = AddRat(4);

        Zap(wand, hero, C(12));
        Actor.Process();

        Assert.Equal(C(4), hero.Pos);
        Assert.Equal(C(1), rat.Pos);
    }
    
    [Theory]
    [InlineData(4, 0, true)]
    [InlineData(5, 0, false)]
    [InlineData(5, 1, true)]
    [InlineData(6, 1, false)]
    [InlineData(6, 2, true)]
    public void Reach_RangeIsPowerPlusFour(int heapX, int upgrades, bool pulled)
    {
        var hero = Place(heroX: 1);
        var wand = Upgraded(new WandOfReach(), upgrades);
        HeapAt(C(heapX), new ScrollOfUpgrade());

        Zap(wand, hero, C(12));

        // hero stands at index 0, so heap at x = 1 + i is index i
        // reach = power + 4 covers indices below it
        Assert.Equal(pulled, !Dungeon.Level.Heaps.ContainsKey(C(heapX)));
    }
}