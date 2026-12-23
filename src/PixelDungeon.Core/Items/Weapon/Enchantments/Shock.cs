using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Levels.Traps;
using PixelDungeon.Core.Scenes;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Shock : Weapon.Enchantment
{
    private const string TxtShocking = "shocking {0}";

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 25%
        // lvl 1 - 40%
        // lvl 2 - 50%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 4) < 3) return false;

        _points.Clear();
        _points.Add(attacker.Pos);

        _affected.Clear();
        _affected.Add(attacker);

        Hit(defender, Utils.Random.Int(1, damage / 2));

        GameScene.Lightning(_points.ToArray(), _points.Count, null);

        return true;
    }

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtShocking, weaponName);

    private readonly List<Char> _affected = [];

    // Deviation: the Java keeps a fixed int[20] and a counter
    // a List<int> never overruns
    private readonly List<int> _points = [];

    private void Hit(Char ch, int damage)
    {
        if (damage < 1)
        {
            return;
        }

        _affected.Add(ch);
        ch.Damage(Levels.Level.Water[ch.Pos] && !ch.Flying ? (int)(damage * 2) : damage, LightningTrap.Lightning);

        ch.Sprite.Burst(0xFFFFFFFF, 3);
        ch.Sprite.Flash();

        _points.Add(ch.Pos);

        // Deviation: Java collects these into HashSet, whose order is JVM's
        // we use NEIGHBOURS8 order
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
            Hit(Utils.Random.Element(ns), Utils.Random.Int(damage / 2, damage));
        }
    }
}