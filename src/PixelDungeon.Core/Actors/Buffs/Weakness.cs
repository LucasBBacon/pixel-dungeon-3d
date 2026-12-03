using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Ui;

namespace PixelDungeon.Core.Actors.Buffs;

public class Weakness : FlavorBuff
{
    private const float DurationConst = 40f;

    public override int Icon() => BuffIndicator.Weakness;

    public override string ToString() => "Weakened";

    public override bool AttachTo(Char target)
    {
        if (!base.AttachTo(target)) return false;
        var hero = (Hero.Hero)target;
        hero.Weakened = true;
        hero.Belongings.Discharge();
        return true;
    }

    public override void Detach()
    {
        base.Detach();
        ((Hero.Hero)Target).Weakened = false;
    }

    public static float Duration(Char ch)
    {
        var r = ch.GetBuff<RingOfElements.Resistance>();
        return r?.DurationFactor() * DurationConst ?? DurationConst;
    }
}