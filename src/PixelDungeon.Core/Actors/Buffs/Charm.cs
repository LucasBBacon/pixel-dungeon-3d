using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Actors.Buffs;

public class Charm : FlavorBuff
{
    public int Object = 0;
    private const string ObjectTag = "object";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);
        Object = bundle.GetInt(ObjectTag);
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);
        bundle.Put(ObjectTag, Object);
    }

    public override int Icon() => BuffIndicator.Heart;

    public override string ToString() => "Charmed";

    public static float DurationFactor(Char ch)
    {
        var r = ch.GetBuff<RingOfElements.Resistance>();
        return r?.DurationFactor() ?? 1;
    }
}