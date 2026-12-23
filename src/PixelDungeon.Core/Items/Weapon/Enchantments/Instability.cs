namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Instability : Weapon.Enchantment
{
    private const string TxtUnstable = "unstable {0}";

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage) =>
        Random().Proc(weapon, attacker, defender, damage);

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtUnstable, weaponName);
}