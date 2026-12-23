using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Fire : Weapon.Enchantment
{
    private const string TxtBlazing = "blazing {0}";

    private static readonly Glowing Orange = new(0xFF4400);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 33%
        // lvl 1 - 50%
        // lvl 2 - 60%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 3) < 2) return false;

        if (Utils.Random.Int(2) == 0)
        {
            Buff.Affect<Burning>(defender).Reignite(defender);
        }

        defender.Damage(Utils.Random.Int(1, level + 2), this);

        defender.Sprite.Burst(0xFFEE7722, level + 1);

        return true;
    }

    public override Glowing Glowing() => Orange;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtBlazing, weaponName);
}