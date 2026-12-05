using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfAvalanche : Wand
{
    public WandOfAvalanche()
    {
        NameValue = "Wand of Avalanche";
        HitChars = false;
    }

    protected override void OnZap(int cell)
    {
        Sample.Play(Assets.SndRocks);

        var level = Power();

        Ballistica.Distance = Math.Min(Ballistica.Distance, 8 + level);

        var size = 1 + level / 3;
        PathFinder.BuildDistanceMap(cell, BArray.Not(Levels.Level.Solid, null), size);

        var shake = 0;
        for (var i = 0; i < Levels.Level.Length; i++)
        {
            var d = PathFinder.Distance[i];

            if (d >= int.MaxValue) continue;

            var ch = Actor.FindChar(i);
            if (ch != null)
            {
                ch.Sprite.Flash();
                ch.Damage(Utils.Random.Int(2, 6 + (size - d) * 2), this);

                if (ch.IsAlive() && Utils.Random.Int(2 + d) == 0)
                {
                    Buff.Prolong<Paralysis>(ch, Utils.Random.IntRange(2, 6));
                }
            }

            if (ch != null && ch.IsAlive())
            {
                if (ch is Mob mob)
                {
                    Dungeon.Level.MobPress(mob);
                }
                else
                {
                    Dungeon.Level.Press(i, ch);
                }
            }
            else
            {
                Dungeon.Level.Press(i, null);
            }

            if (!Dungeon.Visible[i]) continue;

            GameScene.Splash(i, 0xFF8B7D6B, 3 + (size - d));
            if (Levels.Level.Water[i])
            {
                GameScene.Ripple(i);
            }

            if (shake < size - d)
            {
                shake = size - d;
            }
        }

        GameScene.Shake(3, 0.07f * (3 + shake));

        if (CurUser.IsAlive()) return;

        Dungeon.Fail(TextUtils.Format(ResultDescriptions.Wand, NameValue, Dungeon.Depth));
        GLog.N("You killed yourself with your own Wand of Avalanche...");
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Earth, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "When a discharge of this wand hits a wall (or any other solid obstacle) it causes " +
        "an avalanche of stones, damaging and stunning all creatures in the affected area.";
}