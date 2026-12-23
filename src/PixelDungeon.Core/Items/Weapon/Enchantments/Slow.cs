using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Slow : Weapon.Enchantment
{
    private const string TxtChilling = "chilling {0}";

    private static readonly Glowing Blue = new(0x0044FF);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 25%
        // lvl 1 - 40%
        // lvl 2 - 50%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 4) < 3) return false;

        Buff.Prolong<Actors.Buffs.Slow>(defender, Utils.Random.Float(1, 1.5f + level));

        return true;
    }

    public override Glowing Glowing() => Blue;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtChilling, weaponName);
}