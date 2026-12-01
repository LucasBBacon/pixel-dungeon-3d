using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Traps;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Tests.Items.Rings;

public class RingTests : DungeonFixture
{
    private static readonly Type[] AllRings =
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
        typeof(RingOfHaggler),
        typeof(RingOfElements),
        typeof(RingOfThorns),
    ];

    private static readonly string[] Corridor =
    [
        "#######",
        "#.....#",
        "#######"
    ];

    private SpyHero Place()
    {
        LoadLevel(Corridor);
        Dungeon.Hero = new SpyHero();
        return (SpyHero)PlaceHero(TestLevel.At(2, 1));
    }

    private static void ActOnce(Actor actor) => typeof(Actor)
        .GetMethod("Act", BindingFlags.NonPublic | BindingFlags.Instance)
        .Invoke(actor, null);

    private static string GemOf(Ring ring) => ring.Name()[..^" ring".Length];

    private static int RingsHeld(Hero hero)
    {
        var count = hero.Belongings.Backpack.Items.OfType<Ring>().Count();
        count += hero.Belongings.Ring1 != null ? 1 : 0;
        count += hero.Belongings.Ring2 != null ? 1 : 0;
        return count;
    }

    [Fact]
    public void InitGems_GivesEachOfTheTwelveRingsADistinctGemAndImage()
    {
        Ring.InitGems();
        var rings = AllRings.Select(t => (Ring)Activator.CreateInstance(t)).ToList();

        Assert.Equal(12, rings.Select(r => r.Name()).Distinct().Count());
        Assert.Equal(12, rings.Select(r => r.Image()).Distinct().Count());
        Assert.All(rings, r => Assert.EndsWith(" ring", r.Name()));
    }

    [Fact]
    public void UnknownRing_NameAndDescUseTheGem()
    {
        var ring = new RingOfAccuracy();
        var gem = GemOf(ring);

        Assert.Equal($"{gem} ring", ring.Name());
        Assert.StartsWith($"This metal band is adorned with a large {gem} gem", ring.Desc());
    }

    [Fact]
    public void DoEquip_FillsRingOneThenRingTwo_AndSpendsOneTurn()
    {
        var hero = Place();
        var first = new RingOfAccuracy();
        var second = new RingOfEvasion();
        first.Collect();
        second.Collect();

        Assert.True(first.DoEquip(hero));

        Assert.Same(first, hero.Belongings.Ring1);
        Assert.Null(hero.Belongings.Ring2);
        Assert.DoesNotContain(first, hero.Belongings.Backpack.Items);
        Assert.Equal(1f, hero.TimeLeft);
        Assert.False(hero.Ready);
        Assert.NotNull(hero.GetBuff<RingOfAccuracy.Accuracy>());

        Assert.True(second.DoEquip(hero));

        Assert.Same(first, hero.Belongings.Ring1);
        Assert.Same(second, hero.Belongings.Ring2);
        Assert.NotNull(hero.GetBuff<RingOfEvasion.Evasion>());
    }

    [Fact]
    public void DoEquip_ThirdRing_AsksWithBothRingsNames()
    {
        var hero = Place();
        var r1 = new RingOfAccuracy();
        var r2 = new RingOfEvasion();
        hero.Belongings.Ring1 = r1;
        hero.Belongings.Ring2 = r2;
        var third = new RingOfHaste();
        third.Collect();

        Assert.False(third.DoEquip(hero));

        var window = View.Windows[^1];
        Assert.Equal("Unequip one ring", window.Title);
        Assert.Equal("You can only wear two rings at a time. Unequip one of your equipped rings.", window.Body);
        Assert.Equal(new[] { TextUtils.Capitalize(r1.ToString()), TextUtils.Capitalize(r2.ToString()) },
            window.Options);
        Assert.Same(r1, hero.Belongings.Ring1);
        Assert.Same(r2, hero.Belongings.Ring2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void DoEquip_ThirdRing_ChoiceSwapsThatRing(int index)
    {
        var hero = Place();
        var r1 = new RingOfAccuracy();
        var r2 = new RingOfEvasion();
        hero.Belongings.Ring1 = r1;
        hero.Belongings.Ring2 = r2;
        r1.Activate(hero);
        r2.Activate(hero);
        var third = new RingOfHaste();
        third.Collect();

        third.DoEquip(hero);
        View.Windows[^1].OnSelect(index);

        Ring removed = index == 0 ? r1 : r2;
        Ring kept = index == 0 ? r2 : r1;
        Assert.Same(third, index == 0 ? hero.Belongings.Ring1 : hero.Belongings.Ring2);
        Assert.Same(kept, index == 0 ? hero.Belongings.Ring2 : hero.Belongings.Ring1);
        Assert.Contains(removed, hero.Belongings.Backpack.Items);
        Assert.DoesNotContain(third, hero.Belongings.Backpack.Items);
        Assert.NotNull(hero.GetBuff<RingOfHaste.Haste>());
    }

    [Fact]
    public void DoEquip_ThirdRing_WindowClosed_ChangesNothing()
    {
        var hero = Place();
        var r1 = new RingOfAccuracy();
        var r2 = new RingOfEvasion();
        hero.Belongings.Ring1 = r1;
        hero.Belongings.Ring2 = r2;
        var third = new RingOfHaste();
        third.Collect();

        third.DoEquip(hero); // the window is never answered

        Assert.Same(r1, hero.Belongings.Ring1);
        Assert.Same(r2, hero.Belongings.Ring2);
        Assert.Contains(third, hero.Belongings.Backpack.Items);
    }

    [Fact]
    public void DoEquip_ThirdRingWithAFullPack_NeverLosesARing()
    {
        foreach (var cursedChoice in new[] { false, true })
        {
            var hero = Place();
            var r1 = new RingOfAccuracy { Cursed = cursedChoice };
            var r2 = new RingOfEvasion();
            hero.Belongings.Ring1 = r1;
            hero.Belongings.Ring2 = r2;
            r1.Activate(hero);
            r2.Activate(hero);
            var third = new RingOfHaste();
            third.Collect();
            while (hero.Belongings.Backpack.Items.Count < hero.Belongings.Backpack.Size)
            {
                new TestItem().Collect();
            }

            Assert.Equal(3, RingsHeld(hero));

            third.DoEquip(hero);
            View.Windows[^1].OnSelect(0); // the first ring, cursed or not

            Assert.Equal(3, RingsHeld(hero));
        }
    }

    [Fact]
    public void DoEquip_Cursed_LogsRevealsAndCannotBeRemoved()
    {
        var hero = Place();
        var ring = new RingOfAccuracy { Cursed = true };
        ring.Collect();

        ring.DoEquip(hero);

        Assert.True(View.Logged("tightens around your finger painfully"));
        Assert.True(ring.CursedKnown);
        Assert.False(ring.DoUnequip(hero, true, true));
        Assert.Same(ring, hero.Belongings.Ring1);
    }

    [Fact]
    public void RingBuff_ReadsTheLevelAtAttach()
    {
        var hero = Place();
        var ring = new RingOfAccuracy();
        ring.Upgrade(2);
        ring.Collect();

        ring.DoEquip(hero);

        Assert.Equal(2, hero.GetBuff<RingOfAccuracy.Accuracy>().Level);
    }

    [Fact]
    public void Warrior_WearsTwoHundredTurns_IdentifiesWithTheGemNameInTheMessage()
    {
        var hero = Place();
        hero.HeroClass = HeroClass.Warrior;
        var ring = new RingOfAccuracy();
        var gem = GemOf(ring);
        ring.Collect();
        ring.DoEquip(hero);
        var buff = hero.GetBuff<RingOfAccuracy.Accuracy>();
        Assert.False(ring.IsKnown());

        for (var i = 0; i < 199; i++)
        {
            ActOnce(buff);
        }

        Assert.False(ring.IsKnown());
        Assert.False(View.Logged("to identify it"));

        ActOnce(buff);

        Assert.True(ring.IsKnown());
        Assert.True(View.Logged($"your {gem} ring to identify it. It is "));
    }

    [Fact]
    public void Rogue_PutsOnAnUnknownRing_KnowsItAtOnce()
    {
        var hero = Place();
        Assert.Equal(HeroClass.Rogue, hero.HeroClass);
        var ring = new RingOfAccuracy();
        ring.Collect();

        ring.DoEquip(hero);

        Assert.True(ring.IsKnown());
        Assert.True(View.Logged("This is a Ring of "));
    }

    [Fact]
    public void LevelTwoRing_WornATurn_LosesOneDurability()
    {
        var hero = Place();
        var ring = new RingOfAccuracy();
        ring.Upgrade(2);
        ring.Collect();
        ring.DoEquip(hero);
        var before = ring.Durability();

        ActOnce(hero.GetBuff<RingOfAccuracy.Accuracy>());

        Assert.Equal(before - 1, ring.Durability());
    }

    [Fact]
    public void BrokenRing_RenewsItsBuffAtLevelOne()
    {
        var hero = Place();
        var ring = new RingOfAccuracy();
        ring.Upgrade(3);
        ring.Collect();
        ring.DoEquip(hero);
        Assert.Equal(3, hero.GetBuff<RingOfAccuracy.Accuracy>().Level);

        while (!ring.IsBroken())
        {
            ring.Use();
        }

        Assert.Equal(1, ring.EffectiveLevel());
        Assert.Single(hero.GetBuffs<RingOfAccuracy.Accuracy>());
        Assert.Equal(1, hero.GetBuff<RingOfAccuracy.Accuracy>().Level);
    }

    [Fact]
    public void Random_LevelsOneOrTwo_CursedAboutThreeInTen()
    {
        var cursed = 0;
        for (var seed = 1; seed <= 500; seed++)
        {
            Random.Seed(seed);
            var ring = (Ring)new RingOfAccuracy().Random();

            Assert.Contains(ring.Level(), new[] { -2, -1, 1, 2 });
            Assert.Equal(ring.Level() < 0, ring.Cursed);
            if (ring.Cursed)
            {
                cursed++;
            }
        }

        Assert.InRange(cursed / 500f, 0.25f, 0.35f);
    }

    [Theory]
    [InlineData(typeof(RingOfHaggler))]
    [InlineData(typeof(RingOfThorns))]
    public void HagglerAndThorns_RandomIsLevelOne_PickupIdentifies_CannotUpgradeOrWearDown(Type type)
    {
        var hero = Place();
        for (var seed = 1; seed <= 50; seed++)
        {
            Random.Seed(seed);
            var rolledRing = (Ring)Activator.CreateInstance(type);
            Assert.NotNull(rolledRing);
            var rolled = (Ring)rolledRing.Random();
            Assert.Equal(1, rolled.Level());
            Assert.False(rolled.Cursed);
        }

        var ring = (Ring)Activator.CreateInstance(type);
        Assert.NotNull(ring);
        Assert.False(ring.IsKnown());
        ring.DoPickUp(hero);
        Assert.True(ring.IsKnown());

        Assert.False(ring.IsUpgradable());
        ring.Level(3);
        var durability = ring.Durability();
        ring.Use();
        Assert.Equal(durability, ring.Durability());

        Assert.True(ring.DoEquip(hero)); // both can be worn
    }

    [Fact]
    public void Detection_DoEquip_SearchesAtOnce()
    {
        LoadLevel(
            "#####",
            "#.S.#",
            "#####"
        );
        Dungeon.Hero = new SpyHero();
        var hero = PlaceHero(TestLevel.At(1, 1));
        hero.Awareness = 1f;
        var ring = new RingOfDetection();
        ring.Collect();

        Assert.Equal(Terrain.SecretDoor, Dungeon.Level.Map[TestLevel.At(2, 1)]);
        ring.DoEquip(hero);

        Assert.Equal(Terrain.Door, Dungeon.Level.Map[TestLevel.At(2, 1)]);
    }

    [Fact]
    public void AllKnown_NeedsTenRings()
    {
        Ring.InitGems();
        for (var i = 0; i < 9; i++)
        {
            var ringInstance = (Ring)Activator.CreateInstance(AllRings[i]);
            Assert.NotNull(ringInstance);
            ringInstance.Identify();
        }

        Assert.False(Ring.AllKnown());

        var ringInstances = (Ring)Activator.CreateInstance(AllRings[9]);
        Assert.NotNull(ringInstances);
        ringInstances.Identify();

        Assert.True(Ring.AllKnown());
    }

    private Ring.RingBuff WearAtLevel(Ring ring, int level)
    {
        var hero = Place();
        if (level > 0)
        {
            ring.Upgrade(level);
        }
        else if (level < 0)
        {
            ring.Degrade(-level);
        }

        ring.Collect();
        ring.DoEquip(hero);
        return hero.GetBuff<RingOfElements.Resistance>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Elements_ResistanceRoll_AtLevelsZeroOneThree(int level)
    {
        var resistance = (RingOfElements.Resistance)WearAtLevel(new RingOfElements(), level);

        for (var seed = 1; seed <= 20; seed++)
        {
            Random.Seed(seed);
            var full = Random.Int(level + 3) >= 3;
            Random.Seed(seed);

            var set = resistance.Resistances();

            if (full)
            {
                Assert.Contains(typeof(Burning), set);
                Assert.Contains(typeof(ToxicGas), set);
                Assert.Contains(typeof(Poison), set);
                Assert.Contains(typeof(LightningTrap.Electricity), set);
            }
            else
            {
                Assert.Empty(set);
            }
        }
    }

    [Theory]
    [InlineData(-1, 1f)]
    [InlineData(0, 1f)]
    [InlineData(1, 2.5f / 3)]
    [InlineData(2, 0.75f)]
    [InlineData(3, 0.7f)]
    public void Elements_DurationFactor(int level, float expected)
    {
        var resistance = (RingOfElements.Resistance)WearAtLevel(new RingOfElements(), level);

        Assert.Equal(expected, resistance.DurationFactor(), 4);
    }

    [Fact]
    public void Ring_Bundle_RoundTripsUnfamiliarity_AndZeroBecomesTwoHundred()
    {
        var hero = Place();
        hero.HeroClass = HeroClass.Warrior;
        var ring = new RingOfAccuracy();
        ring.Collect();
        ring.DoEquip(hero);
        var buff = hero.GetBuff<RingOfAccuracy.Accuracy>();
        for (var i = 0; i < 50; i++)
        {
            ActOnce(buff);
        }

        var bundle = new Bundle();
        ring.StoreInBundle(bundle);
        Assert.Equal(150, bundle.GetInt("unfamiliarity"));

        // A stored 0 (an old save) restarts the count at 200
        bundle.Put("unfamiliarity", 0);
        var restored = new RingOfAccuracy();
        restored.RestoreFromBundle(bundle);
        restored.Activate(hero);
        var restoredBuff = hero
            .GetBuffs<RingOfAccuracy.Accuracy>()
            .First(b => b != buff);
        for (var i = 0; i < 199; i++)
        {
            ActOnce(restoredBuff);
        }

        Assert.False(restored.IsKnown());

        ActOnce(restoredBuff);

        Assert.True(restored.IsKnown());
    }

    [Fact]
    public void HeroRoundTrip_WearingTwoRings_EndsWithOneBuffPerRing()
    {
        var hero = Place();
        var accuracy = new RingOfAccuracy();
        var evasion = new RingOfEvasion();
        accuracy.Collect();
        evasion.Collect();
        accuracy.DoEquip(hero);
        evasion.DoEquip(hero);

        var bundle = new Bundle();
        hero.StoreInBundle(bundle);
        var restored = new Hero();
        restored.RestoreFromBundle(bundle);

        Assert.IsType<RingOfAccuracy>(restored.Belongings.Ring1);
        Assert.IsType<RingOfEvasion>(restored.Belongings.Ring2);
        Assert.Equal(2, restored.Buffs().OfType<Ring.RingBuff>().Count());
        Assert.Single(restored.GetBuffs<RingOfAccuracy.Accuracy>());
        Assert.Single(restored.GetBuffs<RingOfEvasion.Evasion>());
    }

    // The Java's Belongings.uncurseEquipped only clears the curse
    // resurrect() is what calls activate() on each ring again,
    // leaving the first buff in place (a faithful double attach)
    [Fact]
    public void Resurrect_ReactivatesEachRing_LeavingTwoBuffs()
    {
        var hero = Place();
        var ring = new RingOfAccuracy { Cursed = true };
        ring.Collect();
        ring.DoEquip(hero);
        Assert.Single(hero.GetBuffs<RingOfAccuracy.Accuracy>());

        hero.Belongings.Resurrect(1);

        Assert.False(ring.Cursed);
        Assert.Equal(2, hero.GetBuffs<RingOfAccuracy.Accuracy>().Count);
    }

    [Fact]
    public void UncurseEquipped_ClearsTheCurse_WithoutReactivating()
    {
        var hero = Place();
        var ring = new RingOfAccuracy { Cursed = true };
        ring.Collect();
        ring.DoEquip(hero);

        hero.Belongings.UncurseEquipped();

        Assert.False(ring.Cursed);
        Assert.Single(hero.GetBuffs<RingOfAccuracy.Accuracy>());
    }

    [Fact]
    public void EveryRing_DescIsVerbatimWhenKnown()
    {
        var expected = new Dictionary<Type, string>
        {
            [typeof(RingOfMending)] =
                "This ring increases the body's regenerative properties, allowing one to recover lost health at an accelerated rate. Degraded rings will decrease or even halt one's natural regeneration.",
            [typeof(RingOfDetection)] =
                "Wearing this ring will allow the wearer to notice hidden secrets - traps and secret doors - without taking time to search. Degraded rings of detection will dull your senses, making it harder to notice secrets even when actively searching for them.",
            [typeof(RingOfShadows)] =
                "Enemies will be less likely to notice you if you wear this ring. Degraded rings of shadows will alert enemies who might otherwise not have noticed your presence.",
            [typeof(RingOfPower)] =
                "Your wands will become more powerful in the energy field that radiates from this ring. Degraded rings of power will instead weaken your wands.",
            [typeof(RingOfHerbalism)] = "This ring increases your chance to gather dew and seeds from trampled grass.",
            [typeof(RingOfAccuracy)] = "This ring increases your chance to hit the enemy.",
            [typeof(RingOfEvasion)] = "This ring increases your chance to dodge enemy attack.",
            [typeof(RingOfSatiety)] =
                "Wearing this ring you can go without food longer. Degraded rings of satiety will cause the opposite effect.",
            [typeof(RingOfHaste)] =
                "This ring accelerates the wearer's flow of time, allowing one to perform all actions a little faster.",
            [typeof(RingOfHaggler)] =
                "In fact this ring doesn't provide any magic effect, but it demonstrates to shopkeepers and vendors, that the owner of the ring is a member of The Thieves' Guild. Usually they are glad to give a discount in exchange for temporary immunity guarantee. Upgrading this ring won't give any additional bonuses.",
            [typeof(RingOfElements)] =
                "This ring provides resistance to different elements, such as fire, electricity, gases etc. Also it decreases duration of negative effects.",
            [typeof(RingOfThorns)] =
                "Though this ring doesn't provide real thorns, an enemy that attacks you will itself be wounded by a fraction of the damage that it inflicts. Upgrading this ring won't give any additional bonuses.",
        };
        Assert.Equal(12, expected.Count);

        foreach (var (type, desc) in expected)
        {
            Ring.InitGems();
            var ring = (Ring)Activator.CreateInstance(type);
            Assert.StartsWith("This metal band", ring.Desc()); // unknown: the base text

            ring.Identify();

            Assert.Equal(desc, ring.Desc());
            Assert.Equal("Ring of " + type.Name["RingOf".Length..], ring.Name());
        }
    }

    [Fact]
    public void Info_WornCursedAndPlain_AppendTheirSentences()
    {
        var hero = Place();
        var worn = new RingOfAccuracy();
        worn.Collect();
        worn.DoEquip(hero);
        Assert.EndsWith("\n\nThe " + worn.Name() + " is on your finger.", worn.Info());

        var wornCursed = new RingOfEvasion { Cursed = true };
        wornCursed.Collect();
        wornCursed.DoEquip(hero);
        Assert.EndsWith(", and because it is cursed, you are powerless to remove it.", wornCursed.Info());

        var loose = new RingOfHaste { Cursed = true, CursedKnown = true };
        Assert.EndsWith("\n\nYou can feel a malevolent magic lurking within the " + loose.Name() + ".", loose.Info());

        var plain = new RingOfPower();
        Assert.Equal(plain.Desc(), plain.Info());
    }
}