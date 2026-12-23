using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Horror : Weapon.Enchantment
{
    private const string TxtEldritch = "eldritch {0}";

    private static readonly Glowing Grey = new(0x222222);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 20%
        // lvl 1 - 33%
        // lvl 2 - 43%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 5) < 4) return false;

        if (defender == Dungeon.Hero)
        {
            Buff.Affect<Vertigo>(defender, Vertigo.Duration(defender));
        }
        else
        {
            Buff.Affect<Terror>(defender, Terror.Duration).Object = attacker.Id();
        }

        return true;
    }

    public override Glowing Glowing() => Grey;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtEldritch, weaponName);
}