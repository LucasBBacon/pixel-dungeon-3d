using System.Reflection;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Sprites;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Items.Wands;

public class BoltWandTests : DungeonFixture
{
    private static readonly string[] Corridor =
    [
        "###############",
        "#.............#",
        "###############"
    ];

    private static int C(int x) => TestLevel.At(x, 1);

    private TestLevel _level;

    private SpyHero Place(string[] rows = null)
    {
        _level = LoadLevel(rows ?? Corridor);
        Dungeon.Hero = new SpyHero { HeroClass = HeroClass.Rogue };
        var hero = (SpyHero)PlaceHero(C(1));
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

    private static void OnZapDirect(Wand wand, Hero hero, int cell)
    {
        wand.Execute(hero, Wand.AcZap);
        typeof(Wand)
            .GetMethod("OnZap", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(wand, [cell]);
    }

    private static Wand Make(string name) =>
        (Wand)Activator.CreateInstance(typeof(Wand).Assembly.GetType("PixelDungeon.Core.Items.Wands." + name));

    private static float Left(Poison poison) => (float)typeof(Poison)
        .GetField("Left", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
        .GetValue(poison);

    private static Wand Upgraded(Wand wand, int levels)
    {
        wand.Upgrade(levels);
        wand.Collect();
        return wand;
    }

    [Theory]
    [InlineData("WandOfMagicMissile", "Wand of Magic Missile", MagicMissileKind.BlueLight,
        "This wand launches missiles of pure magical energy, dealing moderate damage to a target creature.")]
    [InlineData("WandOfFirebolt", "Wand of Firebolt", MagicMissileKind.Fire,
        "This wand unleashes bursts of magical fire. It will ignite flammable terrain, and will damage and burn a creature it hits.")]
    [InlineData("WandOfPoison", "Wand of Poison", MagicMissileKind.Poison,
        "The vile blast of this twisted bit of wood will imbue its target with a deadly venom. A creature that is poisoned will suffer periodic damage until the effect ends. The duration of the effect increases with the level of the staff.")]
    [InlineData("WandOfSlowness", "Wand of Slowness", MagicMissileKind.Slowness,
        "This wand will cause a creature to move and attack at half its ordinary speed until the effect ends")]
    [InlineData("WandOfAmok", "Wand of Amok", MagicMissileKind.PurpleLight,
        "The purple light from this wand will make the target run amok attacking random creatures in its vicinity.")]
    [InlineData("WandOfTeleportation", "Wand of Teleportation", MagicMissileKind.ColdLight,
        "A blast from this wand will teleport a creature against its will to a random place on the current level.")]
    [InlineData("WandOfBlink", "Wand of Blink", MagicMissileKind.WhiteLight,
        "This wand will allow you to teleport in the chosen direction. Creatures and inanimate obstructions will block the teleportation.")]
    public void EveryBoltWand_NameDescAndFxKind(string type, string name, MagicMissileKind kind, string desc)
    {
        var hero = Place();
        var wand = Make(type);
        wand.Collect();

        Zap(wand, hero, C(10));

        Assert.Equal(name, wand.NameValue);
        Assert.Equal(desc, wand.Desc());
        Assert.Equal(kind, View.MagicMissiles[^1].Kind);
        Assert.Contains(View.Sounds, s => s.Id == Assets.SndZap);
    }

    [Fact]
    public void MagicMissile_IsAlwaysKnown_HasThreeCharges_DamagesOneToSixPlusTwicePower()
    {
        var hero = Place();
        var fresh = new WandOfMagicMissile();
        Assert.Equal(3, fresh.MaxCharges);
        Assert.Equal(3, fresh.CurCharges);

        var wand = Upgraded(new WandOfMagicMissile(), 2);
        var rat = AddRat(5);

        Assert.Equal("Wand of Magic Missile", wand.Name()); // known before any zap
        wand.SetKnown(); // does nothing
        Assert.Equal(ItemSpriteSheet.WandMagicMissile, wand.Image());

        Random.Seed(7);
        var expected = Random.Int(1, 6 + 2 * 2);
        Random.Seed(7);
        Zap(wand, hero, C(5));

        Assert.Equal(100 - expected, rat.HP);
        Assert.Contains(((uint)0xFF99CCFF, 2 / 2 + 2), ((FakeCharView)rat.Sprite).BurstLog);
    }

    [Fact]
    public void MagicMissile_KillingItsUser_RecordsTheWandCause()
    {
        var hero = Place();
        var wand = new WandOfMagicMissile();
        wand.Collect();
        hero.HP = 1;

        OnZapDirect(wand, hero, hero.Pos);

        Assert.False(hero.IsAlive());
        Assert.Equal(TextUtils.Format(ResultDescriptions.Wand, "Wand of Magic Missile", Dungeon.Depth),
            Dungeon.ResultDescription);
        Assert.True(View.Logged("You killed yourself with your own Wand of Magic Missile..."));
    }

    [Fact]
    public void Firebolt_SeedsFireOnFlammablePathCells_AndAlwaysAtTheTarget()
    {
        var hero = Place([
            "###############",
            "#.,.,..,......#",
            "###############"
        ]);
        var wand = new WandOfFirebolt();
        wand.Collect();

        Zap(wand, hero, C(7)); // bolt flies on to the wall, target cell C(13) last cell of the trace

        var fire = (Fire)Dungeon.Level.Blobs[typeof(Fire)];
        Assert.True(fire.Cur[C(2)] > 0);
        Assert.True(fire.Cur[C(4)] > 0);
        Assert.True(fire.Cur[C(7)] > 0);
        Assert.Equal(0, fire.Cur[C(3)]); // bare floor
        Assert.Equal(0, fire.Cur[C(5)]);
        Assert.Equal(0, fire.Cur[C(6)]);
        Assert.True(fire.Cur[C(13)] > 0); // target burns although it is bare floor
    }

    [Fact]
    public void Firebolt_DamagesAndSetsTheTargetBurning()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfFirebolt(), 0);
        var rat = AddRat(6);

        Random.Seed(3);
        var expected = Random.Int(1, 8 + 0);
        Random.Seed(3);
        Zap(wand, hero, C(6));

        Assert.Equal(100 - expected, rat.HP);
        Assert.NotNull(rat.GetBuff<Burning>());
        Assert.Contains(((uint)0xFFEE7722, 5), ((FakeCharView)rat.Sprite).BurstLog);
    }

    [Fact]
    public void Firebolt_KillingItsUser_RecordsTheWandCause()
    {
        var hero = Place();
        var wand = new WandOfFirebolt();
        wand.Collect();
        hero.HP = 1;

        OnZapDirect(wand, hero, hero.Pos);

        Assert.False(hero.IsAlive());
        Assert.Equal(TextUtils.Format(ResultDescriptions.Wand, "Wand of Firebolt", Dungeon.Depth),
            Dungeon.ResultDescription);
        Assert.True(View.Logged("You killed yourself with your own Wand of Firebolt..."));
    }

    [Fact]
    public void Poison_SetsFivePlusPowerScaledByTheFactor()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfPoison(), 2);
        var rat = AddRat(6);

        Zap(wand, hero, C(6));

        var poison = rat.GetBuff<Poison>();
        Assert.NotNull(poison);
        Assert.Equal(Poison.DurationFactor(rat) * (5 + 2), Left(poison));
    }

    [Fact]
    public void Slowness_AffectsForAThirdOfTheDurationPlusPower()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfSlowness(), 2);
        var rat = AddRat(6);

        Zap(wand, hero, C(6));

        var slow = rat.GetBuff<Slow>();
        Assert.NotNull(slow);
        Assert.Equal(Slow.Duration(rat) / 3 + 2, CooldownOf(slow));
    }

    [Fact]
    public void Amok_OnTheHero_IsVertigo_OnAMob_IsAmokThreePlusPower()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfAmok(), 2);
        var rat = AddRat(6);

        OnZapDirect(wand, hero, hero.Pos);

        var vertigo = hero.GetBuff<Vertigo>();
        Assert.NotNull(vertigo);
        Assert.Equal(Vertigo.Duration(hero), CooldownOf(vertigo));
        Assert.Null(hero.GetBuff<Amok>());

        Zap(wand, hero, C(6));

        var amok = rat.GetBuff<Amok>();
        Assert.NotNull(amok);
        Assert.Equal(3f + 2, CooldownOf(amok));
        Assert.Null(rat.GetBuff<Vertigo>());
    }

    [Fact]
    public void Teleportation_OnYourself_TeleportsAndLearnsTheWand()
    {
        var hero = Place();
        _level.RespawnCells = () => C(9);
        var wand = new WandOfTeleportation();
        wand.Collect();
        Assert.NotEqual("Wand of Teleportation", wand.Name());

        OnZapDirect(wand, hero, hero.Pos);

        Assert.Equal(C(9), hero.Pos);
        Assert.Equal("Wand of Teleportation", wand.Name());
    }

    [Fact]
    public void Teleportation_OnAMob_MovesItAndLogs()
    {
        var hero = Place();
        _level.RespawnCells = () => C(11);
        var wand = Upgraded(new WandOfTeleportation(), 0);
        var rat = AddRat(5);

        Zap(wand, hero, C(5));

        Assert.Equal(C(11), rat.Pos);
        Assert.Contains(C(11), ((FakeCharView)rat.Sprite).Placed);
        // Java logs the mob's own name, which for a Rat is "marsupial rat", not "rat".
        Assert.True(View.Logged("you teleported marsupial rat to somewhere"));
    }

    [Fact]
    public void Teleportation_NoRespawnCell_Warns()
    {
        var hero = Place();
        _level.RespawnCells = () => -1;
        var wand = Upgraded(new WandOfTeleportation(), 0);
        var rat = AddRat(5);

        Zap(wand, hero, C(5));

        Assert.Equal(C(5), rat.Pos);
        Assert.Contains(("Strong magic aura of this place prevents you from teleporting!", LogKind.Warning), View.Logs);
    }

    [Theory]
    [InlineData("WandOfPoison")]
    [InlineData("WandOfSlowness")]
    [InlineData("WandOfAmok")]
    [InlineData("WandOfTeleportation")]
    public void NothingOnTheCell_LogsNothingHappened(string type)
    {
        var hero = Place();
        var wand = Make(type);
        wand.Collect();

        Zap(wand, hero, C(8));

        Assert.True(View.Logged("nothing happened"));
    }

    [Fact]
    public void Blink_LongZap_StopsAtPowerPlusFourCells()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfBlink(), 0);

        Zap(wand, hero, C(13));

        Assert.Equal(C(4), hero.Pos); // Trace[power + 3]
        Assert.Equal(C(4), ((FakeCharView)hero.Sprite).Placed[^1]);

        var stronger = Upgraded(new WandOfBlink(), 2);
        Zap(stronger, hero, C(13));

        Assert.Equal(C(4 + 2 + 3), hero.Pos); // Trace[power + 3] from the new start
    }

    [Fact]
    public void Blink_AtAMob_LandsOneCellShort_AndShowsTheHeroAgain()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfBlink(), 0);
        AddRat(4);
        View.HoldMagicMissiles = true;

        wand.Execute(hero, Wand.AcZap);
        View.Answer(C(4));

        Assert.False(hero.Sprite.Visible); // Fx hides the user while the bolt flies
        View.CompleteMagicMissile();

        Assert.True(hero.Sprite.Visible);
        Assert.Equal(C(3), hero.Pos); // Trace[Distance - 2]
    }

    [Fact]
    public void Blink_AtAnAdjacentMob_StaysOnItsOwnCell()
    {
        var hero = Place();
        var wand = Upgraded(new WandOfBlink(), 0);
        AddRat(2);

        Zap(wand, hero, C(2));

        Assert.Equal(C(1), hero.Pos); // Distance is 2, so Trace[0], the start cell
    }

    [Theory]
    [InlineData("WandOfFirebolt")]
    [InlineData("WandOfPoison")]
    [InlineData("WandOfSlowness")]
    [InlineData("WandOfAmok")]
    [InlineData("WandOfTeleportation")]
    [InlineData("WandOfBlink")]
    public void ZappingEachOnce_TeachesItsKind(string type)
    {
        var hero = Place();
        var wand = Make(type);
        wand.Collect();
        Assert.EndsWith(" wand", wand.Name());

        Zap(wand, hero, C(10));

        Assert.Equal(wand.NameValue, wand.Name());
    }
}