using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Weapon;
using PixelDungeon.Core.Items.Weapon.Enchantments;
using PixelDungeon.Core.Items.Weapon.Melee;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items.Enchant;

public class EnchantProbe : TestWeapon
{
    public Enchantment Current => EnchantmentValue;
}

public class SpyEnchantment : Weapon.Enchantment
{
    public bool LevelKnownAtProc;
    public int DurabilityAtProc;
    public int Procs;

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        Procs++;
        LevelKnownAtProc = weapon.LevelKnown;
        DurabilityAtProc = weapon.Durability();
        return false;
    }
}

public class WeaponEnchantTests : DungeonFixture
{
    internal static readonly Type[] Types =
    [
        typeof(Fire),
        typeof(Poison),
        typeof(Death),
        typeof(Paralysis),
        typeof(Leech),
        typeof(Slow),
        typeof(Shock),
        typeof(Instability),
        typeof(Horror),
        typeof(Luck),
        typeof(Tempering)
    ];

    internal static readonly string[] Prefixes =
    [
        "blazing",
        "venomous",
        "grim",
        "stunning",
        "vampiric",
        "chilling",
        "shocking",
        "unstable",
        "eldritch",
        "lucky",
        "tempered"
    ];

    private const string TxtIncompatible =
        "Interaction of different types of magic has negated the enchantment on this weapon!";

    internal static int SeedWhere(Func<bool> predicate)
    {
        for (var seed = 0; seed < 200000; seed++)
        {
            Random.Seed(seed);
            if (predicate())
            {
                return seed;
            }
        }

        throw new InvalidOperationException("no seed satisfies the predicate");
    }

    private static EnchantProbe Enchanted(int level, Weapon.Enchantment enchantment)
    {
        var weapon = new EnchantProbe();
        weapon.Level(level);
        weapon.Enchant(enchantment);
        return weapon;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Upgrade_WithoutEnchant_NeverLosesAtLevelZeroOrOne(int level, bool lost)
    {
        var weapon = Enchanted(level, new Fire());

        // Int(0) draws nothing; Int(1) always rolls 0 but still spends its one draw
        Random.Seed(3);
        if (level > 0)
        {
            Random.Int(level);
        }

        var next = Random.Int(1000);
        Random.Seed(3);
        weapon.Upgrade(false);

        Assert.Equal(!lost, weapon.IsEnchanted());
        Assert.False(View.Logged(TxtIncompatible));
        Assert.Equal(level + 1, weapon.Level());
        Assert.Equal(next, Random.Int(1000));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void Upgrade_WithoutEnchant_LosesOnThePredictedRoll(int level)
    {
        var seed = SeedWhere(() => Random.Int(level) > 0);
        var weapon = Enchanted(level, new Fire());

        Random.Seed(seed);
        weapon.Upgrade(false);

        Assert.False(weapon.IsEnchanted());
        Assert.Contains((TxtIncompatible, LogKind.Warning), View.Logs);
        Assert.Equal(level + 1, weapon.Level());
    }

    [Fact]
    public void Upgrade_AtLevelTwo_KeepsItOnTheOtherRoll()
    {
        var seed = SeedWhere(() => Random.Int(2) == 0);
        var weapon = Enchanted(2, new Fire());

        Random.Seed(seed);
        weapon.Upgrade(false);

        Assert.True(weapon.IsEnchanted());
        Assert.False(View.Logged(TxtIncompatible));
    }

    [Fact]
    public void Upgrade_WithEnchantOnAnEnchantedWeapon_KeepsIt()
    {
        var weapon = Enchanted(5, new Luck());
        var before = weapon.Current;

        Random.Seed(9);
        var next = Random.Int(1000);
        Random.Seed(9);
        weapon.Upgrade(true);

        Assert.Same(before, weapon.Current);
        Assert.Equal(next, Random.Int(1000)); // no roll: neither the loss roll nor a reroll
        Assert.False(View.Logged(TxtIncompatible));
    }

    [Fact]
    public void Upgrade_WithEnchantOnAPlainWeapon_Enchants()
    {
        var weapon = new EnchantProbe();

        Random.Seed(6);
        var index = Random.Chances(WeaponRolls.EnchantmentChances);
        Random.Seed(6);
        weapon.Upgrade(true);

        Assert.IsType(Types[index], weapon.Current);
    }

    [Fact]
    public void Enchant_Reroll_NeverRepeatsTheOldType()
    {
        // a seed whose first roll is Fire, so the reroll has to go round again
        var seed = SeedWhere(() => Random.Chances(WeaponRolls.EnchantmentChances) == 0);
        var weapon = Enchanted(0, new Fire());

        Random.Seed(seed);
        weapon.Enchant();

        Assert.IsNotType<Fire>(weapon.Current);
        Random.Seed(seed);
        Random.Chances(WeaponRolls.EnchantmentChances); // the repeat
        var second = Random.Chances(WeaponRolls.EnchantmentChances);
        Assert.IsType(Types[second], weapon.Current);

        for (var s = 1; s <= 200; s++)
        {
            weapon.Enchant(new Fire());
            Random.Seed(s);
            weapon.Enchant();
            Assert.IsNotType<Fire>(weapon.Current);
        }
    }

    [Fact]
    public void Enchant_FreshWeapon_DrawsExactlyOneRoll()
    {
        var weapon = new EnchantProbe();

        Random.Seed(8);
        var index = Random.Chances(WeaponRolls.EnchantmentChances);
        var next = Random.Int(1000);
        Random.Seed(8);
        weapon.Enchant();

        Assert.IsType(Types[index], weapon.Current);
        Assert.Equal(next, Random.Int(1000));
    }

    [Fact]
    public void Enchant_Null_Removes()
    {
        var weapon = Enchanted(0, new Fire());

        weapon.Enchant(null);

        Assert.False(weapon.IsEnchanted());
        Assert.Null(weapon.Glowing());
    }

    [Fact]
    public void NameInfoPriceGlow()
    {
        var plain = new ShortSword();
        var weapon = new ShortSword();
        weapon.Enchant(new Fire());

        Assert.Equal("short sword", plain.Name());
        Assert.Equal("blazing short sword", weapon.Name());
        Assert.DoesNotContain("It is enchanted.", plain.Info());
        Assert.Contains("It is enchanted.", weapon.Info());
        Assert.Equal(20, plain.Price());
        Assert.Equal(30, weapon.Price()); // 20 * 1.5 before ConsiderState
        Assert.True(weapon.IsEnchanted());
        Assert.False(plain.IsEnchanted());
        Assert.Null(plain.Glowing());
        Assert.Equal(0xFF4400, weapon.Glowing().Color);
    }

    [Fact]
    public void Info_PutsTheEnchantedLineRightAfterTheImbueText()
    {
        var weapon = new ShortSword { ImbueValue = Weapon.Imbue.Speed };
        weapon.Enchant(new Death());

        var info = weapon.Info();

        var imbue = info.IndexOf("It was balanced to make it faster. ", StringComparison.Ordinal);
        var enchanted = info.IndexOf("It is enchanted.", StringComparison.Ordinal);
        Assert.True(imbue >= 0 && enchanted == imbue + "It was balanced to make it faster. ".Length);
    }

    [Fact]
    public void SafeUpgrade_KeepsTheEnchantment()
    {
        var weapon = new ShortSword();
        weapon.Level(5);
        weapon.Enchant(new Death());

        weapon.SafeUpgrade();

        Assert.True(weapon.IsEnchanted());
        Assert.Equal("grim short sword", weapon.Name());
    }

    [Fact]
    public void Proc_EnchantmentSeesTheWeaponBeforeItWears()
    {
        var spy = new SpyEnchantment();
        var weapon = Enchanted(1, spy);
        weapon.LevelKnown = true;
        weapon.Fix();
        var full = weapon.Durability();
        LoadLevel("#####", "#...#", "#####");

        weapon.Proc(Dungeon.Hero, Dungeon.Hero, 1);

        Assert.Equal(full, spy.DurabilityAtProc); // the enchantment ran before Use()
        Assert.Equal(full - 1, weapon.Durability());
    }

    [Fact]
    public void Price_EnchantedBonusComesBeforeConsiderState()
    {
        // tier 1 base 20, level known at -2: ConsiderState divides by (1 - -2) = 3.
        // right order: ConsiderState((int)(20 * 1.5)) = 30 / 3 = 10
        // wrong order: (int)(ConsiderState(20) * 1.5) = (int)(6 * 1.5) = 9
        var weapon = new ShortSword { LevelKnown = true };
        weapon.Level(-2);
        weapon.Enchant(new Fire());

        Assert.Equal(10, weapon.Price());
    }

    [Fact]
    public void Proc_EnchantmentRunsBeforeIdentifyAndWear()
    {
        var spy = new SpyEnchantment();
        var weapon = Enchanted(0, spy);
        weapon.LevelKnown = false;
        LoadLevel("#####", "#...#", "#####");
        Dungeon.Hero = new Hero();

        for (var i = 0; i < 20; i++)
        {
            weapon.Proc(Dungeon.Hero, Dungeon.Hero, 1);
        }

        Assert.Equal(20, spy.Procs);
        Assert.False(spy.LevelKnownAtProc); // the 20th hit identified it only after the enchantment ran
        Assert.True(weapon.LevelKnown);
        Assert.True(View.Logged("You are now familiar enough with your"));
    }

    [Fact]
    public void Proc_AnUnenchantedWeapon_StillIdentifies()
    {
        var weapon = new EnchantProbe();
        LoadLevel("#####", "#...#", "#####");

        for (var i = 0; i < 20; i++)
        {
            weapon.Proc(Dungeon.Hero, Dungeon.Hero, 1);
        }

        Assert.True(weapon.LevelKnown);
    }

    [Fact]
    public void Bundle_RoundTripsTheEnchantmentType()
    {
        var weapon = Enchanted(2, new Luck());
        var bundle = new Bundle();
        bundle.Put("w", weapon);

        var restored = (EnchantProbe)bundle.Get("w");

        Assert.IsType<Luck>(restored.Current);
        Assert.Equal("lucky test weapon", restored.Name());
    }

    [Fact]
    public void Bundle_WithoutAnEnchantment_WritesNothingAndRestoresNull()
    {
        var bundle = new Bundle();
        bundle.Put("w", new EnchantProbe());

        Assert.False(bundle.GetBundle("w").Contains("enchantment"));
        var restored = (EnchantProbe)bundle.Get("w");
        Assert.Null(restored.Current);
        Assert.False(restored.IsEnchanted());
    }

    [Fact]
    public void Names_AndGlows_AreTheJavas()
    {
        (Weapon.Enchantment Enchantment, string Prefix, int? Glow)[] table =
        [
            (new Death(), "grim", 0x000000),
            (new Fire(), "blazing", 0xFF4400),
            (new Horror(), "eldritch", 0x222222),
            (new Instability(), "unstable", null),
            (new Leech(), "vampiric", 0x660022),
            (new Luck(), "lucky", 0x00FF00),
            (new Paralysis(), "stunning", 0xCCAA44),
            (new Poison(), "venomous", 0x4400AA),
            (new Shock(), "shocking", null),
            (new Slow(), "chilling", 0x0044FF),
            (new Tempering(), "tempered", 0xCC8888)
        ];

        foreach (var (enchantment, prefix, glow) in table)
        {
            Assert.Equal(prefix + " sword", enchantment.Name("sword"));
            if (glow == null)
            {
                Assert.Same(Glowing.White, enchantment.Glowing());
            }
            else
            {
                Assert.Equal(glow.Value, enchantment.Glowing().Color);
            }
        }
    }

    [Fact]
    public void Random_FollowsTheChances()
    {
        for (var s = 1; s <= 100; s++)
        {
            Random.Seed(s);
            var index = Random.Chances(WeaponRolls.EnchantmentChances);
            Random.Seed(s);

            Assert.IsType(Types[index], Weapon.Enchantment.Random());
        }
    }
}