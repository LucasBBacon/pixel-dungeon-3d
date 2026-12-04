using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Sprites;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfMagicMissile : Wand
{
    // TODO: DISENCHANT action and item selector

    public WandOfMagicMissile()
    {
        NameValue = "Wand of Magic Missile";
        ImageValue = ItemSpriteSheet.WandMagicMissile;
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);
        if (ch == null) return;
        var level = Power();

        ch.Damage(Utils.Random.Int(1, 6 + level * 2), this);
        ch.Sprite.Burst(0xFF99CCFF, level / 2 + 2);

        if (ch != CurUser || ch.IsAlive()) return;
        Dungeon.Fail(TextUtils.Format(ResultDescriptions.Wand, NameValue, Dungeon.Depth));
        GLog.N("You killed yourself with your own Wand of Magic Missile...");
    }

    protected override bool IsKnown() => true;

    public override void SetKnown()
    {
    }

    protected override int InitialCharges() => 3;

    public override string Desc() =>
        "This wand launches missiles of pure magical energy, dealing moderate damage to a target creature.";
}