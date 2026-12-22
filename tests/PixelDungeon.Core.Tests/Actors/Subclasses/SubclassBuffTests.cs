using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests.Actors.Subclasses;

public class SubclassBuffTests : DungeonFixture
{
    private sealed class Dummy : Char
    {
        public Dummy(int ht)
        {
            HP = HT = ht;
        }

        protected override bool Act() => false;
    }

    private Dummy PlaceDummy(int ht = 20)
    {
        LoadLevel("###", "#.#", "###");
        var dummy = new Dummy(ht) { Pos = TestLevel.At(1, 1) };
        Actor.AddDelayed(dummy, 100f);
        return dummy;
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 2)]
    [InlineData(5, 6)]
    public void Combo_Hit_ReturnsTheBonusForTheNthHit(int hits, int lastBonus)
    {
        var combo = new Combo();
        var bonus = 0;
        for (var i = 0; i < hits; i++)
        {
            bonus = combo.Hit(null, 10); // (int)(10 * (n - 2) / 5f) from the third hit on
        }

        Assert.Equal(lastBonus, bonus);
        Assert.Equal(hits, combo.Count);
    }

    [Fact]
    public void Combo_ThirdHit_LogsAndPostponesByOnePointOneOne()
    {
        var combo = new Combo();
        combo.Hit(null, 10);
        combo.Hit(null, 10);
        Assert.Equal(1.1f, CooldownOf(combo)); // postpone(1.1) from the first two hits

        combo.Hit(null, 10);

        Assert.Contains(("3 hit combo!", LogKind.Positive), View.Logs);
        Assert.Equal(1.41f - 0.3f, CooldownOf(combo));
    }

    [Fact]
    public void Fury_AboveFortyPercent_DetachesButStillSpendsATurn()
    {
        var dummy = PlaceDummy(20);
        var fury = Buff.Affect<Fury>(dummy);
        dummy.HP = 9; // 20 * 0.4 = 8: 9 is above the line
        var before = CooldownOf(fury);

        InvokeAct(fury);

        Assert.Null(dummy.GetBuff<Fury>());
        Assert.Equal(before + Actor.Tick, CooldownOf(fury)); // spend(TICK) after detach
    }

    [Fact]
    public void Fury_AtOrBelowFortyPercent_Stays()
    {
        var dummy = PlaceDummy(20);
        var fury = Buff.Affect<Fury>(dummy);
        dummy.HP = 8;

        InvokeAct(fury);

        Assert.Same(fury, dummy.GetBuff<Fury>());
    }

    [Fact]
    public void Barkskin_CountsDownAndOnlyRaises()
    {
        var dummy = PlaceDummy();
        var bark = Buff.Affect<Barkskin>(dummy);
        bark.Level(10);
        bark.Level(5);
        Assert.Equal(10, bark.Level());

        for (var i = 0; i < 9; i++)
        {
            InvokeAct(bark);
        }

        Assert.Same(bark, dummy.GetBuff<Barkskin>()); // level 1 left

        InvokeAct(bark);

        Assert.Null(dummy.GetBuff<Barkskin>());
    }
    
    [Fact]
    public void Barkskin_OnADeadTarget_Detaches()
    {
        var dummy = PlaceDummy();
        var bark = Buff.Affect<Barkskin>(dummy);
        bark.Level(10);
        dummy.HP = 0;

        InvokeAct(bark);

        Assert.Null(dummy.GetBuff<Barkskin>());
    }
    
    [Fact]
    public void SnipersMarkAndCharm_RoundTripTheirObject()
    {
        var mark = new SnipersMark { Object = 42 };
        var charm = new Charm { Object = 17 };
        var markBundle = new Bundle();
        var charmBundle = new Bundle();

        mark.StoreInBundle(markBundle);
        charm.StoreInBundle(charmBundle);
        var markBack = new SnipersMark();
        var charmBack = new Charm();
        markBack.RestoreFromBundle(markBundle);
        charmBack.RestoreFromBundle(charmBundle);

        Assert.Equal(42, markBack.Object);
        Assert.Equal(17, charmBack.Object);
    }
    
    [Fact]
    public void Charm_IsCharmedBy_MatchesTheObject()
    {
        var victim = PlaceDummy();
        var charmer = new Dummy(10) { Pos = victim.Pos };
        Actor.AddDelayed(charmer, 100f);
        var other = new Dummy(10);
        Actor.AddDelayed(other, 100f);

        Assert.False(victim.IsCharmedBy(charmer));
        Buff.Affect<Charm>(victim).Object = charmer.Id();

        Assert.True(victim.IsCharmedBy(charmer));
        Assert.False(victim.IsCharmedBy(other));
    }

    [Fact]
    public void BuffIconsAndNames()
    {
        Assert.Equal((BuffIndicator.Combo, "Combo"), (new Combo().Icon(), new Combo().ToString()));
        Assert.Equal((BuffIndicator.Fury, "Fury"), (new Fury().Icon(), new Fury().ToString()));
        Assert.Equal((BuffIndicator.Mark, "Zeroed in"), (new SnipersMark().Icon(), new SnipersMark().ToString()));
        Assert.Equal((BuffIndicator.Barkskin, "Barkskin"), (new Barkskin().Icon(), new Barkskin().ToString()));
        Assert.Equal((BuffIndicator.Heart, "Charmed"), (new Charm().Icon(), new Charm().ToString()));
    }

    [Fact]
    public void Charm_DurationFactor_IsOneWithoutAResistanceRing()
    {
        Assert.Equal(1f, Charm.DurationFactor(PlaceDummy()));
    }
    
    private static void InvokeAct(Actor actor) => typeof(Actor)
        .GetMethod("Act", BindingFlags.NonPublic | BindingFlags.Instance)
        .Invoke(actor, null);
}