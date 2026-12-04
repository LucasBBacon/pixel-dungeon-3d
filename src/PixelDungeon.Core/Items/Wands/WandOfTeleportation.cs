using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfTeleportation : Wand
{
    public WandOfTeleportation()
    {
        NameValue = "Wand of Teleportation";
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);

        if (ch == CurUser)
        {
            SetKnown();
            ScrollOfTeleportation.TeleportHero(CurUser);
        }
        else if (ch != null)
        {
            var count = 10;
            int pos;
            do
            {
                pos = Dungeon.Level.RandomRespawnCell();
                if (count-- <= 0)
                {
                    break;
                }
            } while (pos == -1);

            if (pos == -1)
            {
                GLog.W(ScrollOfTeleportation.TxtNoTeleport);
            }
            else
            {
                ch.Pos = pos;
                ch.Sprite.Place(ch.Pos);
                ch.Sprite.Visible = Dungeon.Visible[pos];
                GLog.I(CurUser.Name + " teleported " + ch.Name + " to somewhere");
            }
        }
        else
        {
            GLog.I("nothing happened");
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.ColdLight, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "A blast from this wand will teleport a creature against " +
        "its will to a random place on the current level.";
}