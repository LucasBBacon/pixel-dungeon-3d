using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Food;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Items.Weapon.Melee;
using PixelDungeon.Core.Items.Weapon.Missiles;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Features;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Actors.Subclasses;

public class SubclassBranchTests : DungeonFixture
{
    private static readonly string[] Room =
    [
        "#########",
        "#.......#",
        "#.......#",
        "#.......#",
        "#########"
    ];

    private static int C(int x, int y = 1) => TestLevel.At(x, y);

    private sealed class ArmouredDummy : Char
    {
        public int DrCalls;

        public ArmouredDummy()
        {
            HP = HT = 100;
        }

        protected override bool Act() => false;

        public override int Dr()
        {
            DrCalls++;
            return 100;
        }
    }

    private Core.Actors.Hero.Hero Place(HeroSubClass subClass)
    {
        LoadLevel(Room);
        Dungeon.Hero = new SpyHero();
        var hero = PlaceHero(C(1));
        hero.SubClass = subClass;
        hero.Sprite = new FakeCharView();
        return hero;
    }

    private static Rat PlaceRat(int cell)
    {
        var rat = new Rat { Pos = cell, Sprite = new FakeCharView() };
        Actor.Add(rat);
        Actor.OccupyCell(rat);
        return rat;
    }

    [Fact]
    public void Gladiator_MeleeHit_AddsTheCombo()
    {
        var hero = Place(HeroSubClass.Gladiator);
        hero.Belongings.Weapon = new Sword();
        var rat = PlaceRat(C(2));

        Assert.Equal(7, hero.AttackProc(rat, 7));
        Assert.Equal(7, hero.AttackProc(rat, 7));
        var third = hero.AttackProc(rat, 10); // (int)(10 * 1 / 5f) = 2

        Assert.Equal(12, third);
        Assert.Equal(3, hero.GetBuff<Combo>().Count);
    }

    [Fact]
    public void Gladiator_ThrownBoomerangOrDart_NoCombo()
    {
        var hero = Place(HeroSubClass.Gladiator);
        hero.RangedWeapon = new Dart(); // the Boomerang arrives in Task 6
        var rat = PlaceRat(C(3));

        Assert.Equal(5, hero.AttackProc(rat, 5));

        Assert.Null(hero.GetBuff<Combo>());
    }

    private static WandOfMagicMissile UpgradedWand(Core.Actors.Hero.Hero hero)
    {
        var wand = new WandOfMagicMissile();
        wand.Upgrade(); // Item.Use() only wears an item with level > 0
        hero.Belongings.Weapon = wand;
        return wand;
    }

    [Fact]
    public void Battlemage_FullWand_WearsItDown()
    {
        var hero = Place(HeroSubClass.Battlemage);
        var wand = UpgradedWand(hero);
        wand.CurCharges = wand.MaxCharges;
        var durability = wand.Durability();
        var rat = PlaceRat(C(2));

        var damage = hero.AttackProc(rat, 5);

        Assert.Equal(durability - 1, wand.Durability());
        Assert.Equal(wand.MaxCharges, wand.CurCharges);
        Assert.Equal(5 + wand.MaxCharges, damage);
    }

    [Fact]
    public void Battlemage_HitWithAChargeMissing_ChargesAndAddsCharges()
    {
        var hero = Place(HeroSubClass.Battlemage);
        var wand = UpgradedWand(hero);
        wand.CurCharges = wand.MaxCharges - 1;
        var view = (FakeCharView)hero.Sprite;
        var rat = PlaceRat(C(2));

        var damage = hero.AttackProc(rat, 5);

        Assert.Equal(wand.MaxCharges, wand.CurCharges);
        Assert.Equal(5 + wand.MaxCharges, damage);
        Assert.Contains((0xFFFFFFAAu, 15), view.BurstLog); // ScrollOfRecharging.charge
    }

    [Fact]
    public void Battlemage_HitDealingNothing_DoesNotCharge()
    {
        var hero = Place(HeroSubClass.Battlemage);
        var wand = UpgradedWand(hero);
        wand.CurCharges = wand.MaxCharges - 1;
        var rat = PlaceRat(C(2));

        var damage = hero.AttackProc(rat, 0);

        Assert.Equal(wand.MaxCharges - 1, wand.CurCharges);
        Assert.Equal(wand.MaxCharges - 1, damage);
    }

    [Fact]
    public void Battlemage_ThrowingADart_GainsSnipersMark()
    {
        var hero = Place(HeroSubClass.Battlemage);
        hero.RangedWeapon = new Dart(); // java has no break after the Battlemage case
        var rat = PlaceRat(C(3));

        hero.AttackProc(rat, 5);

        Assert.Equal(rat.Id(), hero.GetBuff<SnipersMark>().Object);
    }

    [Fact]
    public void Sniper_RangedHit_IgnoresArmourWithoutARoll()
    {
        var hero = Place(HeroSubClass.Sniper);
        hero.RangedWeapon = new Dart();
        var target = new ArmouredDummy { Pos = C(3) };
        Actor.AddDelayed(target, 100f);
        Actor.OccupyCell(target);

        var hits = 0;
        for (var seed = 1; seed <= 40; seed++)
        {
            Random.Seed(seed);
            var hp = target.HP;
            hero.Attack(target);
            if (target.HP < hp)
            {
                hits++; // a Dart does 2..4 and the dummy's 100 armor would swallow it
            }
        }

        Assert.True(hits > 0);
        Assert.Equal(0, target.DrCalls); // the Java's Random.IntRange(0, enemy.dr()) is never evaluated

        // control: without the Sniper line the same hits ask for the armor and are absorbed
        hero.SubClass = HeroSubClass.None;
        target.HP = target.HT;
        for (var seed = 1; seed <= 40; seed++)
        {
            Random.Seed(seed);
            hero.Attack(target);
        }

        Assert.True(target.DrCalls > 0);
        // (Random.IntRange(0, 100) can still roll a low dr, so HP is not asserted here)
    }

    [Fact]
    public void Sniper_MarkHalvesAThrowAtTheTarget_AndAnyThrowAtACharRemovesIt()
    {
        var hero = Place(HeroSubClass.Sniper);
        var marked = PlaceRat(C(3));
        var other = PlaceRat(C(3, 3));

        var plain = ThrowDelay(hero, marked, markObject: 0);
        var halved = ThrowDelay(hero, marked, markObject: marked.Id());
        var elsewhere = ThrowDelay(hero, other, markObject: marked.Id());

        Assert.Equal(plain / 2, halved);
        Assert.Equal(plain, elsewhere);
    }

    private float ThrowDelay(Core.Actors.Hero.Hero hero, Char target, int markObject)
    {
        Buff.Detach<SnipersMark>(hero);
        if (markObject != 0)
        {
            Buff.Affect<SnipersMark>(hero).Object = markObject;
        }

        var dart = new Dart(3);
        hero.Belongings.Backpack.Items.Add(dart);
        View.HoldMissiles = true;
        var before = ((SpyHero)Dungeon.Hero).TimeLeft;
        dart.Execute(hero, Item.AcThrow);
        View.Answer(target.Pos);
        Assert.Null(hero.GetBuff<SnipersMark>());
        View.CompleteMissile();
        View.HoldMissiles = false;
        var spent = ((SpyHero)Dungeon.Hero).TimeLeft - before;
        return spent;
    }

    [Fact]
    public void Sniper_ThrowAtAnEmptyCell_KeepsTheMark()
    {
        var hero = Place(HeroSubClass.Sniper);
        Buff.Affect<SnipersMark>(hero).Object = 99;
        var dart = new Dart(2);
        hero.Belongings.Backpack.Items.Add(dart);
        View.HoldMissiles = true;

        dart.Cast(hero, C(5, 2));
        View.CompleteMissile();

        Assert.NotNull(hero.GetBuff<SnipersMark>()); // the Java only looks at the mark when an enemy is at the cell
    }

    [Fact]
    public void Berserker_DamageBelowFortyPercent_GainsFury_NeverAtZeroHp()
    {
        var hero = Place(HeroSubClass.Berserker);
        hero.HP = hero.HT = 20;

        hero.Damage(5, this); // 15 left: above 8
        Assert.Null(hero.GetBuff<Fury>());

        hero.Damage(8, this); // 7 left
        Assert.NotNull(hero.GetBuff<Fury>());

        hero.Remove(hero.GetBuff<Fury>());
        hero.HP = 3;
        hero.Damage(3, this); // HP 0: the 0 < HP guard
        Assert.Null(hero.GetBuff<Fury>());
    }

    [Fact]
    public void Fury_MultipliesDamageByOneAndAHalf()
    {
        var hero = Place(HeroSubClass.Berserker);
        hero.STR = 20; // bare hands then roll IntRange(1, 11); the STR 10 fixture always rolls 1
        var seed = 1;
        int plain;
        while (true)
        {
            Random.Seed(seed);
            plain = hero.DamageRoll();
            if (plain >= 4)
            {
                break;
            }

            seed++;
        }

        Buff.Affect<Fury>(hero);
        Random.Seed(seed);

        Assert.Equal((int)(plain * 1.5f), hero.DamageRoll());
        Assert.True((int)(plain * 1.5f) > plain);
    }

    [Fact]
    public void Warlock_Kill_HealsAndSatisfies()
    {
        var hero = Place(HeroSubClass.Warlock);
        hero.Live();
        Dungeon.Depth = 11; // 1 + (11 - 1) / 5 = 3
        hero.HP = 10;
        hero.HT = 20;
        hero.GetBuff<Hunger>().Satisfy(-100);
        var level = hero.GetBuff<Hunger>().HungerLevel;

        hero.EarnExp(1);

        Assert.Equal(13, hero.HP);
        Assert.Equal(level - 10, hero.GetBuff<Hunger>().HungerLevel);
        Assert.Contains((0xFF33FF33u, 1), ((FakeCharView)hero.Sprite).BurstLog);
    }

    [Fact]
    public void Warlock_HealIsCappedAtMissingHp()
    {
        var hero = Place(HeroSubClass.Warlock);
        hero.Live();
        Dungeon.Depth = 11;
        hero.HT = 20;
        hero.HP = 19;

        hero.EarnExp(1);

        Assert.Equal(20, hero.HP);
    }

    [Fact]
    public void Warlock_PotionOfExperience_AlsoHeals()
    {
        var hero = Place(HeroSubClass.Warlock);
        hero.Live();
        Dungeon.Depth = 1;
        hero.HT = 20;
        hero.HP = 10;
        hero.GetBuff<Hunger>().Satisfy(-100);
        var hunger = hero.GetBuff<Hunger>().HungerLevel;

        new PotionOfExperience().Execute(hero, Potion.AcDrink);

        // level-up gives HT 25, HP 15; the Warlock then heals min(25 - 15, 1 + 0) = 1
        Assert.Equal(25, hero.HT);
        Assert.Equal(16, hero.HP);
        Assert.Equal(hunger - 10, hero.GetBuff<Hunger>().HungerLevel);
        Assert.Contains((0xFF33FF33u, 1), ((FakeCharView)hero.Sprite).BurstLog);
    }

    [Fact]
    public void Assassin_UnawareMob_TakesTheBonusAndAWound()
    {
        var hero = Place(HeroSubClass.Assassin);
        var rat = PlaceRat(C(2));
        // Pick a seed where Int(1, 10), IntRange(1, 10) and IntRange(0, 10) disagree, exact call is pinned
        var seed = 1;
        int bonus;
        while (true)
        {
            Random.Seed(seed);
            double r = Random.Float();
            bonus = 1 + (int)(r * 9);
            if (bonus != 1 + (int)(r * 10) && bonus != (int)(r * 11))
            {
                break;
            }

            seed++;
        }

        Random.Seed(seed);
        var damage = rat.DefenseProc(hero, 10);

        Assert.Equal(10 + bonus, damage);
        Assert.Contains((EffectKind.Wound, rat.Pos), View.Effects);
    }

    [Fact]
    public void NonAssassin_UnawareMob_TakesNoBonus()
    {
        var hero = Place(HeroSubClass.None);
        var rat = PlaceRat(C(2));

        Assert.Equal(10, rat.DefenseProc(hero, 10));
        Assert.Empty(View.Effects);
    }

    [Fact]
    public void Assassin_Swarm_TakesNoBonus()
    {
        var hero = Place(HeroSubClass.Assassin);
        var swarm = new Swarm { Pos = C(4, 2) };
        Actor.Add(swarm);
        Actor.OccupyCell(swarm);
        swarm.HP = 1; // below damage + 2: Swarm's override then returns the damage untouched

        Assert.Equal(10, swarm.DefenseProc(hero, 10));
        Assert.Empty(View.Effects);
    }

    [Fact]
    public void Warden_HighGrass_GivesBarkskinAndEightLeaves()
    {
        var hero = Place(HeroSubClass.Warden);
        hero.HT = hero.HP = 20;
        Level.Set(C(2), Terrain.HighGrass);

        HighGrass.Trample(Dungeon.Level, C(2), hero);

        Assert.Equal(20 / 3, hero.GetBuff<Barkskin>().Level());
        Assert.Equal(8, View.Splashes[^1].N);
    }

    [Fact]
    public void NonWarden_HighGrass_GivesFourLeavesAndNoBarkskin()
    {
        var hero = Place(HeroSubClass.None);
        Level.Set(C(2), Terrain.HighGrass);

        HighGrass.Trample(Dungeon.Level, C(2), hero);

        Assert.Null(hero.GetBuff<Barkskin>());
        Assert.Equal(4, View.Splashes[^1].N);
    }

    [Fact]
    public void Warden_PlantActivation_GivesBarkskin()
    {
        var hero = Place(HeroSubClass.Warden);
        hero.HT = hero.HP = 20;
        var plant = Grow(C(2));

        plant.Activate(hero);

        Assert.Equal(6, hero.GetBuff<Barkskin>().Level());
    }

    private static Plant Grow(int cell)
    {
        var plant = new Sungrass { Pos = cell };
        Dungeon.Level.Plants[cell] = plant;
        GameScene.Add(plant);
        return plant;
    }

    private static (bool Seed, bool Dew) Rolls(int seed)
    {
        Random.Seed(seed);
        var first = Random.Int(5) == 0;
        var second = Random.Int(5) == 0;
        return (first, second);
    }

    private static int SeedWith(Func<(bool Seed, bool Dew), bool> wanted)
    {
        for (var seed = 1; seed < 500; seed++)
        {
            if (wanted(Rolls(seed)))
            {
                return seed;
            }
        }

        throw new InvalidOperationException("no seed found");
    }

    [Fact]
    public void Warden_Wither_RollsTheSeedAndDewDrops()
    {
        var none = SeedWith(r => r is { Seed: false, Dew: false });
        var dewOnly = SeedWith(r => r is { Seed: false, Dew: true });

        Place(HeroSubClass.Warden);
        var plant = Grow(C(3));
        Random.Seed(none);
        plant.Wither();
        Assert.False(Dungeon.Level.Heaps.ContainsKey(C(3)));

        plant = Grow(C(3));
        Random.Seed(dewOnly);
        plant.Wither();
        Assert.IsType<Dewdrop>(Dungeon.Level.Heaps[C(3)].Peek());
    }

    [Fact]
    public void Warden_Wither_ReadsTheHeroNotTheTrampler()
    {
        var dewOnly = SeedWith(r => r is { Seed: false, Dew: true });
        Place(HeroSubClass.Warden);
        var rat = PlaceRat(C(3));
        var plant = Grow(C(3));

        Random.Seed(dewOnly);
        plant.Activate(rat); // a mob's step: the rat is no Warden, the hero is

        Assert.IsType<Dewdrop>(Dungeon.Level.Heaps[C(3)].Peek());
    }

    [Fact]
    public void Warden_Replant_AlsoWithers_AndRolls()
    {
        Place(HeroSubClass.Warden);
        var drops = 0;
        for (var seed = 1; seed <= 60; seed++)
        {
            Dungeon.Level.Heaps.Clear();
            Dungeon.Level.Plants.Clear();
            Grow(C(3));
            Random.Seed(seed);
            Dungeon.Level.PlantSeed(new Icecap.Seed(), C(3));
            if (Dungeon.Level.Heaps.ContainsKey(C(3)))
            {
                drops++;
            }
        }

        Assert.InRange(drops, 1, 59);
    }

    [Fact]
    public void NonWarden_Wither_RollsNothing()
    {
        Place(HeroSubClass.None);
        var plant = Grow(C(3));
        var dewOnly = SeedWith(r => r is { Seed: false, Dew: true });
        Random.Seed(dewOnly);

        plant.Wither();

        Assert.Empty(Dungeon.Level.Heaps);
    }

    [Fact]
    public void Carpaccio_RollOne_GivesBarkskinOfAQuarterHt()
    {
        var hero = Place(HeroSubClass.None);
        hero.Live();
        hero.HT = hero.HP = 20;
        var seed = 1;
        while (true)
        {
            Random.Seed(seed);
            if (Random.Int(5) == 1)
            {
                break;
            }

            seed++;
        }

        Random.Seed(seed);

        new FrozenCarpaccio().Execute(hero, Food.AcEat);

        Assert.Equal(5, hero.GetBuff<Barkskin>().Level());
    }

    [Fact]
    public void Freerunner_NotStarving_MovesAtOnePointSixAndCallsSprint()
    {
        var hero = Place(HeroSubClass.Freerunner);
        var view = (FakeCharView)hero.Sprite;

        var speed = hero.Speed();

        Assert.Equal(1.6f, speed);
        Assert.Equal(new[] { true }, view.Sprints);
    }

    [Fact]
    public void NonFreerunner_Unencumbered_CallsSprintFalse()
    {
        var hero = Place(HeroSubClass.Gladiator);
        var view = (FakeCharView)hero.Sprite;

        Assert.Equal(1f, hero.Speed());
        Assert.Equal(new[] { false }, view.Sprints);
    }

    [Fact]
    public void Barkskin_AddsToTheHerosDr()
    {
        var hero = Place(HeroSubClass.Warden);
        Assert.Equal(0, hero.Dr());

        Buff.Affect<Barkskin>(hero).Level(4);

        Assert.Equal(4, hero.Dr());
    }

    [Fact]
    public void HeroAdd_FuryAndCharm_LogTheirWarnings()
    {
        var hero = Place(HeroSubClass.None);

        Buff.Affect<Charm>(hero);
        Assert.Contains(("You are charmed!", LogKind.Warning), View.Logs);

        Buff.Affect<Fury>(hero);
        Assert.Contains(("You become furious!", LogKind.Warning), View.Logs);
        Assert.Contains((StatusColor.Positive, "furious"), ((FakeCharView)hero.Sprite).Statuses);
    }
}