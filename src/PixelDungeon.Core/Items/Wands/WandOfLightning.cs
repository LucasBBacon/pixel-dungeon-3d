using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Levels.Traps;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfLightning : Wand
{
    private readonly List<Char> _affected = [];

    private readonly int[] _points = new int[20];
    private int _nPoints;

    public WandOfLightning()
    {
        NameValue = "Wand of Lightning";
    }

    protected override void OnZap(int cell)
    {
        if (!CurUser.IsAlive())
        {
            Dungeon.Fail(TextUtils.Format(ResultDescriptions.Wand, NameValue, Dungeon.Depth));
            GLog.N("You kill yourself with your own wand of Lightning...");
        }
    }

    private void Hit(Char ch, int damage)
    {
        while (true)
        {
            if (damage < 1)
            {
                return;
            }

            if (ch == Dungeon.Hero)
            {
                GameScene.Shake(2, 0.3f);
            }

            _affected.Add(ch);
            ch.Damage(Levels.Level.Water[ch.Pos] && !ch.Flying
                ? damage * 2
                : damage, LightningTrap.Lightning);

            ch.Sprite.Burst(0xFFFFFFFF, 3);
            ch.Sprite.Flash();

            _points[_nPoints++] = ch.Pos;

            var ns = new List<Char>();
            foreach (var neighbour in Levels.Level.Neighbours8)
            {
                var n = Actor.FindChar(ch.Pos + neighbour);
                if (n != null && !_affected.Contains(n) && !ns.Contains(n))
                {
                    ns.Add(n);
                }
            }

            if (ns.Count > 0)
            {
                ch = ns[Utils.Random.Int(ns.Count)];
                damage = Utils.Random.Int(damage / 2, damage);
                continue;
            }

            break;
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        _nPoints = 0;
        _points[_nPoints++] = Dungeon.Hero.Pos;

        var ch = Actor.FindChar(cell);
        if (ch != null)
        {
            _affected.Clear();
            var lvl = Power();
            Hit(ch, Utils.Random.Int(5 + lvl / 2, 10 + lvl));
        }
        else
        {
            _points[_nPoints++] = cell;
            GameScene.Splash(cell, 0xFFFFFFFF, 3);
        }

        GameScene.Lightning(_points, _nPoints, callback);
    }

    public override string Desc() =>
        "This wand conjures forth deadly arcs of electricity, which deal damage " +
        "to several creatures standing close to each other.";
}