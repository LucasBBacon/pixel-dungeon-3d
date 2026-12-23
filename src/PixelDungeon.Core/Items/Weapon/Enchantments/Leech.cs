using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon.Enchantments;

public class Leech : Weapon.Enchantment
{
    private const string TxtVampiric = "vampiric {0}";

    private static readonly Glowing Red = new(0x660022);

    public override bool Proc(Weapon weapon, Char attacker, Char defender, int damage)
    {
        var level = Math.Max(0, weapon.EffectiveLevel());

        // lvl 0 - 33%
        // lvl 1 - 43%
        // lvl 2 - 50%
        var maxValue = damage * (level + 2) / (level + 6);
        var effValue = Math.Min(Utils.Random.IntRange(0, maxValue), attacker.HT - attacker.HP);

        if (effValue <= 0) return false;

        attacker.HP += effValue;
        attacker.Sprite.Burst(0xFF33FF33, 1);
        attacker.Sprite.ShowStatus(StatusColor.Positive, effValue.ToString());

        return true;
    }

    public override Glowing Glowing() => Red;

    public override string Name(string weaponName) => Utils.TextUtils.Format(TxtVampiric, weaponName);
}