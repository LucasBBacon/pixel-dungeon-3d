using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items.Weapon.Enchantments;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.View;
using BuffsNs = PixelDungeon.Core.Actors.Buffs;
using Fire = PixelDungeon.Core.Items.Weapon.Enchantments.Fire;

namespace PixelDungeon.Core.Tests.Items.Enchant;

public class EnchantmentTests : DungeonFixture
{
    private static readonly string[] Corridor =
    [
        "###############",
        "#.............#",
        "###############"
    ];

    private static int C(int x) => TestLevel.At(x, 1);

    private sealed class Roller : Char
    {
        public readonly Queue<int> Rolls = new();

        public Roller()
        {
            HP = HT = 10;
        }

        protected override bool Act() => false;

        public override int DamageRoll() => Rolls.Dequeue();
    }

    private Hero _hero;

    private Hero Place(string[] rows = null, int heroX = 1)
    {
        LoadLevel(rows ?? Corridor);
        Dungeon.Hero = new SpyHero { HeroClass = HeroClass.Rogue };
        _hero = PlaceHero(C(heroX));
        _hero.Sprite = new FakeCharView();
        return _hero;
    }

    private static Rat AddRat(int x, int hp = 100)
    {
        var rat = new Rat { Pos = C(x), Sprite = new FakeCharView() };
        rat.HP = rat.HT = hp;
        GameScene.Add(rat, 10f);
        return rat;
    }

    private static EnchantProbe Sword(int level = 0)
    {
        var weapon = new EnchantProbe();
        weapon.Level(level);
        return weapon;
    }

    private static FakeCharView Fx(Char ch) => (FakeCharView)ch.Sprite;

    // ---- Death --==

    [Fact]
    public void Death_OnItsRoll_KillsTheDefender()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(100) > 92);

        Random.Seed(seed);
        var result = new Death().Proc(Sword(), hero, rat, 1);

        Assert.True(result);
        Assert.Equal(0, rat.HP);
        Assert.False(rat.IsAlive());
        Assert.Contains((0xFF220022u, 5), Fx(rat).BurstLog);
    }

    [Fact]
    public void Death_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(100) < 92);

        Random.Seed(seed);
        var result = new Death().Proc(Sword(), hero, rat, 1);

        Assert.False(result);
        Assert.Equal(100, rat.HP);
        Assert.Empty(Fx(rat).BurstLog);
    }

    [Fact]
    public void Death_LevelRaisesTheChance()
    {
        var hero = Place();
        var rat = AddRat(3);
        // one draw that Int(105) puts at 92 or more and Int(100) does not: only the level-5 weapon fires
        var seed = WeaponEnchantTests.SeedWhere(() =>
        {
            var r = Random.Float();
            return (int)(r * 105) >= 92 && (int)(r * 100) < 92;
        });

        Random.Seed(seed);
        Assert.False(new Death().Proc(Sword(0), hero, rat, 1));
        Random.Seed(seed);
        Assert.True(new Death().Proc(Sword(5), hero, rat, 1));
    }

    // ---- Fire ----

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Fire_OnItsRoll_BurnsHalfTheTimeAndDealsOneToLPlusOne(bool burns)
    {
        var hero = Place();
        var rat = AddRat(3);
        const int level = 2;
        var seed = WeaponEnchantTests.SeedWhere(() =>
            Random.Int(level + 3) >= 2 && (Random.Int(2) == 0) == burns);
        Random.Seed(seed);
        Random.Int(level + 3);
        Random.Int(2);
        var damage = Random.Int(1, level + 2);
        Random.Seed(seed);

        var result = new Fire().Proc(Sword(level), hero, rat, 1);

        Assert.True(result);
        Assert.Equal(100 - damage, rat.HP);
        Assert.Equal(burns, rat.GetBuff<BuffsNs.Burning>() != null);
        Assert.Contains((0xFFEE7722u, level + 1), Fx(rat).BurstLog);
    }

    [Fact]
    public void Fire_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(3) < 2);

        Random.Seed(seed);
        var result = new Fire().Proc(Sword(), hero, rat, 1);

        Assert.False(result);
        Assert.Equal(100, rat.HP);
        Assert.Null(rat.GetBuff<BuffsNs.Burning>());
    }

    // ---- Horror ----

    [Fact]
    public void Horror_Hero_GetsVertigo_OtherGetsTerrorOnTheAttacker()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(5) >= 4);

        // another creature attacking the hero: Vertigo for Vertigo.Duration
        BuffsNs.Buff.Affect<BuffsNs.Vertigo>(hero, 3f);
        BuffsNs.Buff.Affect<BuffsNs.Terror>(rat, 3f);
        Random.Seed(seed);
        Assert.True(new Horror().Proc(Sword(), rat, hero, 1));
        var vertigo = hero.GetBuff<BuffsNs.Vertigo>();
        Assert.NotNull(vertigo);
        Assert.Equal(3 + BuffsNs.Vertigo.Duration(hero), CooldownOf(vertigo));
        Assert.Null(hero.GetBuff<BuffsNs.Terror>());

        // the hero attacking anything else: Terror for Terror.DURATION, remembering the attacker
        Random.Seed(seed);
        Assert.True(new Horror().Proc(Sword(), hero, rat, 1));
        var terror = rat.GetBuff<BuffsNs.Terror>();
        Assert.NotNull(terror);
        Assert.Equal(hero.Id(), terror.Object);
        Assert.Equal(3 + BuffsNs.Terror.Duration, CooldownOf(terror));
        Assert.Null(rat.GetBuff<BuffsNs.Vertigo>());
    }

    [Fact]
    public void Horror_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(5) < 4);

        Random.Seed(seed);

        Assert.False(new Horror().Proc(Sword(), hero, rat, 1));
        Assert.Null(rat.GetBuff<BuffsNs.Terror>());
    }

    // ---- Leech ----

    [Fact]
    public void Leech_HealsUpToTheMissingHp_WithAStatus()
    {
        var hero = Place();
        var rat = AddRat(3);
        hero.HT = 20;
        hero.HP = 17; // missing 3
        // damage 20 at level 0: max = 20 * 2 / 6 = 6, so a roll of 3 or more is capped at the 3 missing
        var seed = WeaponEnchantTests.SeedWhere(() => Random.IntRange(0, 6) >= 3);

        Random.Seed(seed);
        var result = new Leech().Proc(Sword(), hero, rat, 20);

        Assert.True(result);
        Assert.Equal(20, hero.HP);
        Assert.Contains((StatusColor.Positive, "3"), Fx(hero).Statuses);
        Assert.Contains((0xFF33FF33u, 1), Fx(hero).BurstLog);
    }

    [Fact]
    public void Leech_HealsTheRollWhenItIsBelowTheMissingHp()
    {
        var hero = Place();
        var rat = AddRat(3);
        hero.HT = 20;
        hero.HP = 10; // missing 10
        var seed = WeaponEnchantTests.SeedWhere(() => Random.IntRange(0, 6) == 4);

        Random.Seed(seed);
        var result = new Leech().Proc(Sword(), hero, rat, 20);

        Assert.True(result);
        Assert.Equal(14, hero.HP);
        Assert.Contains((StatusColor.Positive, "4"), Fx(hero).Statuses);
    }

    [Fact]
    public void Leech_ANothingRoll_OrAFullAttacker_ReturnsFalse()
    {
        var hero = Place();
        var rat = AddRat(3);
        hero.HT = 20;
        hero.HP = 10;
        var seed = WeaponEnchantTests.SeedWhere(() => Random.IntRange(0, 6) == 0);
        Random.Seed(seed);
        Assert.False(new Leech().Proc(Sword(), hero, rat, 20));
        Assert.Equal(10, hero.HP);

        hero.HP = 20; // nothing is missing
        Assert.False(new Leech().Proc(Sword(), hero, rat, 20));
        Assert.Empty(Fx(hero).Statuses);
    }

    // ---- Luck ----

    [Fact]
    public void Luck_TakesTheBestRoll_AndDealsTheExcess()
    {
        Place();
        var rat = AddRat(3);
        var attacker = new Roller();
        foreach (var roll in new[] { 4, 12, 7 })
        {
            attacker.Rolls.Enqueue(roll);
        }

        // level 2: i = 1..3 -> max(3, 4 - 1, 12 - 2, 7 - 3) = 10, so 10 - 3 = 7 extra
        var result = new Luck().Proc(Sword(2), attacker, rat, 3);

        Assert.True(result);
        Assert.Equal(93, rat.HP);
        Assert.Empty(attacker.Rolls);
    }

    [Fact]
    public void Luck_NoBetterRoll_DealsNothing()
    {
        Place();
        var rat = AddRat(3);
        var attacker = new Roller();
        attacker.Rolls.Enqueue(3); // 3 - 1 = 2 < 3

        Assert.False(new Luck().Proc(Sword(), attacker, rat, 3));
        Assert.Equal(100, rat.HP);
    }

    // ---- Paralysis ----

    [Fact]
    public void Paralysis_ProlongsOneToOnePointFivePlusL()
    {
        var hero = Place();
        var rat = AddRat(3);
        const int level = 1;
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(level + 8) >= 7);
        Random.Seed(seed);
        Random.Int(level + 8);
        var duration = Random.Float(1, 1.5f + level);
        Random.Seed(seed);

        BuffsNs.Buff.Prolong<BuffsNs.Paralysis>(rat, 10f);
        var result = new Paralysis().Proc(Sword(level), hero, rat, 1);

        Assert.True(result);
        var buff = rat.GetBuff<BuffsNs.Paralysis>();
        Assert.NotNull(buff);
        Assert.Equal(10f, CooldownOf(buff));
        var fresh = AddRat(4);
        Random.Seed(seed);
        new Paralysis().Proc(Sword(level), hero, fresh, 1);
        Assert.Equal(duration, CooldownOf(fresh.GetBuff<BuffsNs.Paralysis>()));
        Assert.InRange(duration, 1f, 2.5f);
    }

    [Fact]
    public void Paralysis_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(8) < 7);

        Random.Seed(seed);

        Assert.False(new Paralysis().Proc(Sword(), hero, rat, 1));
        Assert.Null(rat.GetBuff<BuffsNs.Paralysis>());
    }

    // ---- Poison ----

    [Fact]
    public void Poison_SetsDurationFactorTimesLPlusOne()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(1 + 3) >= 2);

        Random.Seed(seed);
        var result = new Poison().Proc(Sword(1), hero, rat, 1);

        Assert.True(result);
        Assert.Equal(2f, rat.GetBuff<BuffsNs.Poison>().Left); // factor 1 * (1 + 1)
    }

    [Fact]
    public void Poison_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(3) < 2);

        Random.Seed(seed);

        Assert.False(new Poison().Proc(Sword(), hero, rat, 1));
        Assert.Null(rat.GetBuff<BuffsNs.Poison>());
    }

    // ---- Slow ----

    [Fact]
    public void Slow_ProlongsOneToOnePointFivePlusL()
    {
        var hero = Place();
        var rat = AddRat(3);
        const int level = 0;
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(level + 4) >= 3);
        Random.Seed(seed);
        Random.Int(level + 4);
        var duration = Random.Float(1, 1.5f + level);
        Random.Seed(seed);

        var result = new Slow().Proc(Sword(level), hero, rat, 1);

        Assert.True(result);
        var buff = rat.GetBuff<BuffsNs.Slow>();
        Assert.NotNull(buff);
        Assert.Equal(duration, CooldownOf(buff));
    }

    [Fact]
    public void Slow_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(4) < 3);

        Random.Seed(seed);

        Assert.False(new Slow().Proc(Sword(), hero, rat, 1));
        Assert.Null(rat.GetBuff<BuffsNs.Slow>());
    }

    // ---- Tempering ----

    [Fact]
    public void Tempering_PolishesTheWeapon()
    {
        var hero = Place();
        var rat = AddRat(3);
        var weapon = Sword();
        weapon.Upgrade();
        weapon.LevelKnown = true;
        weapon.Use();
        weapon.Use();
        var worn = weapon.Durability();

        Assert.True(new Tempering().Proc(weapon, hero, rat, 1));

        Assert.Equal(worn + 1, weapon.Durability());
    }

    // ---- Shock ----

    private static string[] Water(params int[] wet)
    {
        var row = "#.............#".ToCharArray();
        foreach (var x in wet)
        {
            row[x] = '~';
        }

        return ["###############", new string(row), "###############"];
    }

    [Fact]
    public void Shock_ChainsToNeighboursInNeighbours8Order_DoublingInWater()
    {
        // defender at 5 stands in water, neighbors 4 and 6 are dry
        var hero = Place(Water(5));
        Rat defender = AddRat(5), left = AddRat(4), right = AddRat(6);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(4) >= 3);
        Random.Seed(seed);
        Random.Int(4);
        var d0 = Random.Int(1, 20 / 2);
        // NEIGHBOURS8 scans +1 before -1, so the candidates are [6, 4]
        var pick = Random.Int(2) == 0 ? right : left;
        var d1 = Random.Int(d0 / 2, d0);
        Random.Seed(seed);

        var result = new Shock().Proc(Sword(), hero, defender, 20);

        Assert.True(result);
        Assert.Equal(100 - 2 * d0, defender.HP); // in water: doubled
        Assert.Equal(100 - d1, pick.HP);
        var other = pick == right ? left : right;
        Assert.Equal(100, other.HP);
        var (cells, length) = View.Lightnings[^1];
        Assert.Equal(3, length);
        Assert.Equal(new[] { hero.Pos, C(5), pick.Pos }, cells.Take(3).ToArray());
        Assert.Contains((0xFFFFFFFFu, 3), Fx(defender).BurstLog);
        Assert.Equal(1, Fx(defender).Flashes);
    }

    [Fact]
    public void Shock_ANeighbourInWater_TakesDoubleToo()
    {
        var hero = Place(Water(4, 6));
        Rat defender = AddRat(5), left = AddRat(4), right = AddRat(6);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(4) >= 3);
        Random.Seed(seed);
        Random.Int(4);
        var d0 = Random.Int(1, 10);
        var pick = Random.Int(2) == 0 ? right : left;
        var d1 = Random.Int(d0 / 2, d0);
        Random.Seed(seed);

        new Shock().Proc(Sword(), hero, defender, 20);

        Assert.Equal(100 - d0, defender.HP);
        Assert.Equal(100 - 2 * d1, pick.HP);
    }

    [Fact]
    public void Shock_OffItsRoll_DoesNothing()
    {
        var hero = Place();
        var rat = AddRat(3);
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Int(4) < 3);

        Random.Seed(seed);

        Assert.False(new Shock().Proc(Sword(), hero, rat, 20));
        Assert.Equal(100, rat.HP);
        Assert.Empty(View.Lightnings);
    }

    [Fact]
    public void Shock_FiveAdjacentRats_HitsEachAtMostOnce()
    {
        var hero = Place(Water(4, 6));
        const int hp = 10000000;
        var rats = Enumerable.Range(3, 5).Select(x => AddRat(x, hp)).ToArray();

        for (var seed = 1; seed <= 40; seed++)
        {
            var before = rats.Select(r => r.HP).ToArray();
            var arcs = View.Lightnings.Count;
            Random.Seed(seed);
            var fired = Random.Int(4) >= 3;
            Random.Seed(seed);

            var result = new Shock().Proc(Sword(), hero, rats[2], 400);

            Assert.Equal(fired, result);
            if (!fired)
            {
                Assert.Equal(arcs, View.Lightnings.Count);
                continue;
            }

            var (cells, length) = View.Lightnings[^1];
            var struck = cells.Skip(1).Take(length - 1).ToArray();
            Assert.Equal(hero.Pos, cells[0]);
            Assert.Equal(struck.Length, struck.Distinct().Count()); // nobody is hit twice
            Assert.All(struck, cell => Assert.Contains(rats, r => r.Pos == cell));
            Assert.Equal(struck.Length, rats.Where((r, i) => r.HP < before[i]).Count()); // and nobody else is
            Assert.True(struck.Length <= 5);
        }
    }

    // ---- Instability ----

    [Fact]
    public void Instability_RunsARandomEnchantment()
    {
        var hero = Place();
        var rat = AddRat(3);
        var tempering = Array.IndexOf(WeaponEnchantTests.Types, typeof(Tempering));
        var seed = WeaponEnchantTests.SeedWhere(() => Random.Chances(WeaponRolls.EnchantmentChances) == tempering);
        var weapon = Sword();
        weapon.Upgrade();
        weapon.LevelKnown = true;
        weapon.Use();
        var worn = weapon.Durability();

        Random.Seed(seed);
        var result = new Instability().Proc(weapon, hero, rat, 1);

        Assert.True(result);
        Assert.Equal(worn + 1, weapon.Durability()); // Tempering ran, and nothing else drew
        Random.Seed(seed);
        Random.Chances(WeaponRolls.EnchantmentChances);
        var next = Random.Int(1000);
        Random.Seed(seed);
        new Instability().Proc(weapon, hero, rat, 1);
        Assert.Equal(next, Random.Int(1000));
    }

    [Fact]
    public void Instability_OverManySeeds_AlwaysTerminatesWithOneEffect()
    {
        var unstable = Array.IndexOf(WeaponEnchantTests.Types, typeof(Instability));
        var tempering = Array.IndexOf(WeaponEnchantTests.Types, typeof(Tempering));

        // seed whose rolls are Instability, Instability, Tempering:
        // recursion runs twice and ends in one effect
        var chain = WeaponEnchantTests.SeedWhere(() =>
            Random.Chances(WeaponRolls.EnchantmentChances) == unstable
            && Random.Chances(WeaponRolls.EnchantmentChances) == unstable
            && Random.Chances(WeaponRolls.EnchantmentChances) == tempering);
        var hero = Place();
        var rat = AddRat(3, 1000000);
        var weapon = Sword();
        weapon.Upgrade();
        weapon.LevelKnown = true;
        weapon.Use();
        weapon.Use();
        var worn = weapon.Durability();
        Random.Seed(chain);
        Assert.True(new Instability().Proc(weapon, hero, rat, 10));
        Assert.Equal(worn + 1, weapon.Durability());

        // 500 seeds against one big target: every call returns, so the recursion always ends
        var target = AddRat(5, 100000000);
        for (var seed = 1; seed <= 500; seed++)
        {
            Random.Seed(seed);
            var result = new Instability().Proc(Sword(), hero, target, 10);

            // type it settled on, first roll that is not Instability
            Random.Seed(seed);
            int index;
            do
            {
                index = Random.Chances(WeaponRolls.EnchantmentChances);
            } while (index == unstable);

            if (index == tempering)
            {
                Assert.True(result);
            }

            Assert.NotEqual(typeof(Instability), WeaponEnchantTests.Types[index]);
        }
    }

    // ---- Statue-only branches ----

    [Fact]
    public void StatueOnlyBranches_ThroughProc()
    {
        var hero = Place();
        var leecher = AddRat(3);
        var victim = AddRat(4);

        // Leech on a mob: attacker heals through its own sprite
        leecher.HT = 8;
        leecher.HP = 2;
        var leech = WeaponEnchantTests.SeedWhere(() => Random.IntRange(0, 6) >= 1);
        Random.Seed(leech);
        Assert.True(new Leech().Proc(Sword(), leecher, victim, 20));
        Assert.True(leecher.HP > 2);
        Assert.Single(Fx(leecher).Statuses);
        Assert.Equal(StatusColor.Positive, Fx(leecher).Statuses[0].Color);

        // Death on the hero: a Statue can wield one
        hero.HP = hero.HT = 12;
        var death = WeaponEnchantTests.SeedWhere(() => Random.Int(100) >= 92);
        Random.Seed(death);
        Assert.True(new Death().Proc(Sword(), leecher, hero, 1));
        Assert.Equal(0, hero.HP);
    }
}