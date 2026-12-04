using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfAmok : Wand
{
    public WandOfAmok()
    {
        NameValue = "Wand of Amok";
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);
        if (ch != null)
        {
            if (ch == Dungeon.Hero)
            {
                Buff.Affect<Vertigo>(ch, Vertigo.Duration(ch));
            }
            else
            {
                Buff.Affect<Amok>(ch, 3f + Power());
            }
        }
        else
        {
            GLog.I("nothing happened");
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.PurpleLight, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "The purple light from this wand will make the target run amok " +
        "attacking random creatures in its vicinity.";
}