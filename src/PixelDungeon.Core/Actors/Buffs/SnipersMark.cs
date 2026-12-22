using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Actors.Buffs;

public class SnipersMark : FlavorBuff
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

    public override int Icon() => BuffIndicator.Mark;

    public override string ToString() => "Zeroed in";
}