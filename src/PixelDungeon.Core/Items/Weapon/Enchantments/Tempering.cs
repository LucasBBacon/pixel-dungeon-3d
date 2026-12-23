using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Tempering : Weapon.Enchantment
{
    private const string TxtTempered = "tempered {0}";

    private static readonly Glowing Gray = new(0xCC8888);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        weapon.Polish();
        return true;
    }

    public override Glowing Glowing() => Gray;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtTempered, weaponName);
}