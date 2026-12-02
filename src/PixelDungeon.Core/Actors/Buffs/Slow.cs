using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Ui;

namespace PixelDungeon.Core.Actors.Buffs;

public class Slow : FlavorBuff
{
    private const float DurationConst = 10f;

    public override int Icon() => BuffIndicator.Slow;

    public override string ToString() => "Slowed";

    public static float Duration(Char ch)
    {
        var r = ch.GetBuff<RingOfElements.Resistance>();
        return r?.DurationFactor() * DurationConst ?? DurationConst;
    }
}