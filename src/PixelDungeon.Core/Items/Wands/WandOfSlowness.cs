using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfSlowness : Wand
{
    public WandOfSlowness()
    {
        NameValue = "Wand of Slowness";
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);
        if (ch != null)
        {
            Buff.Affect<Slow>(ch, Slow.Duration(ch) / 3 + Power());
        }
        else
        {
            GLog.I("nothing happened");
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Slowness, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "This wand will cause a creature to move and attack " +
        "at half its ordinary speed until the effect ends";
}