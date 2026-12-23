using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Poison : Weapon.Enchantment
{
    private const string TxtVenomous = "venomous {0}";

    private static readonly Glowing Purple = new(0x4400AA);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 33%
        // lvl 1 - 50%
        // lvl 2 - 60%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 3) < 2) return false;

        Buff.Affect<Actors.Buffs.Poison>(defender)
            .Set(Actors.Buffs.Poison.DurationFactor(defender) * (level + 1));

        return true;
    }

    public override Glowing Glowing() => Purple;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtVenomous, weaponName);
}