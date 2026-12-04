using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfPoison : Wand
{
    public WandOfPoison()
    {
        NameValue = "Wand of Poison";
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);
        if (ch != null)
        {
            Buff.Affect<Poison>(ch).Set(Poison.DurationFactor(ch) * (5 + Power()));
        }
        else
        {
            GLog.I("nothing happened");
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Poison, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "The vile blast of this twisted bit of wood will imbue its target " +
        "with a deadly venom. A creature that is poisoned will suffer periodic " +
        "damage until the effect ends. The duration of the effect increases " +
        "with the level of the staff.";
}