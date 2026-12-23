using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Paralysis : Weapon.Enchantment
{
    private const string TxtStunning = "stunning {0}";

    private static readonly Glowing Yellow = new(0xCCAA44);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 13%
        // lvl 1 - 22%
        // lvl 2 - 30%
        var level = Math.Max(0, weapon.EffectiveLevel());

        if (Utils.Random.Int(level + 8) < 7) return false;

        Buff.Prolong<Actors.Buffs.Paralysis>(defender, Utils.Random.Float(1, 1.5f + level));

        return true;
    }

    public override Glowing Glowing() => Yellow;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtStunning, weaponName);
}