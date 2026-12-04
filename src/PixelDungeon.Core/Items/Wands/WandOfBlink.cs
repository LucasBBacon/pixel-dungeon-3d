using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfBlink : Wand
{
    public WandOfBlink()
    {
        NameValue = "Wand of Blink";
    }

    protected override void OnZap(int cell)
    {
        var level = Power();

        if (Ballistica.Distance > level + 4)
        {
            cell = Ballistica.Trace[level + 3];
        }
        else if (Actor.FindChar(cell) != null && Ballistica.Distance > 1)
        {
            cell = Ballistica.Trace[Ballistica.Distance - 2];
        }

        CurUser.Sprite.Visible = true;
        Appear(Dungeon.Hero, cell);
        Dungeon.Observe();
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.WhiteLight, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
        CurUser.Sprite.Visible = false;
    }

    public static void Appear(Char ch, int pos)
    {
        ch.Sprite.InterruptMotion();

        ch.Move(pos);
        ch.Sprite.Place(pos);

        if (ch.Invisible == 0)
        {
            ch.Sprite.FadeIn();
        }

        ch.Sprite.Burst(0xFFFFFFFF, 3);
        Sample.Play(Assets.SndTeleport);
    }

    public override string Desc() =>
        "This wand will allow you to teleport in the chosen direction. " +
        "Creatures and inanimate obstructions will block the teleportation.";
}