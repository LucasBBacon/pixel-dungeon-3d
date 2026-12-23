using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Death : Weapon.Enchantment
{
    private const string TxtGrim = "grim {0}";

    private static readonly Glowing Black = new(0x000000);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        // lvl 0 - 8%
        // lvl 1 - 9%
        // lvl 2 - 10%
        var level = Math.Max(0, weapon.EffectiveLevel());
        if (Utils.Random.Int(level + 100) < 92) return false;
        
        defender.Damage(defender.HP, this);
        defender.Sprite.Burst(0xFF220022, 5); // emitter().burst(ShadowParticle.UP, 5)

        if (!defender.IsAlive() && attacker is Hero)
        {
            // TODO: badges.validateGrimWeapon
        }

        return true;
    }

    public override Glowing Glowing() => Black;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtGrim, weaponName);
}