using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Luck : Weapon.Enchantment
{
    private const string TxtLucky = "lucky {0}";

    private static readonly Glowing Green = new(0x00FF00);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        var level = Math.Max(0, weapon.EffectiveLevel());

        var dmg = damage;
        for (var i = 1; i <= level + 1; i++)
        {
            dmg = Math.Max(dmg, attacker.DamageRoll() - i);
        }

        if (dmg > damage)
        {
            defender.Damage(dmg - damage, this);
            return true;
        }
        else
        {
            return false;
        }
    }

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtLucky, weaponName);

    public override Glowing Glowing() => Green;
}