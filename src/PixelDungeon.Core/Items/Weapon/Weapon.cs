using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Weapon.Enchantments;
using PixelDungeon.Core.Items.Weapon.Missiles;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Weapon;

public abstract class Weapon : KindOfWeapon
{
    private const int HitsToKnow = 20;

    private const string TxtIdentify = "You are now familiar enough with your {0} to identify it. It is {1}.";

    private const string TxtIncompatible =
        "Interaction of different types of magic has negated the enchantment on this weapon!";

    private const string TxtToString = "{0} :{1}";
    private const string TxtBroken = "broken {0} :{1}";

    public int Str = 10;
    public float Acu = 1;
    public float Dly = 1f;

    public enum Imbue
    {
        None,
        Speed,
        Accuracy
    }

    public Imbue ImbueValue = Imbue.None;

    private int _hitsToKnow = HitsToKnow;

    protected Enchantment EnchantmentValue;


    public override void Proc(Char attacker, Char defender, int damage)
    {
        EnchantmentValue?.Proc(this, attacker, defender, damage);

        if (!LevelKnown)
        {
            if (--_hitsToKnow <= 0)
            {
                LevelKnown = true;
                GLog.I(TxtIdentify, Name(), ToString());
                // TODO: Badges.validateItemLevelAcquired(this)
            }
        }

        Use();
    }

    private const string TagUnfamiliarity = "unfamiliarity";
    private const string TagEnchantment = "enchantment";
    private const string TagImbue = "imbue";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);
        if ((_hitsToKnow = bundle.GetInt(TagUnfamiliarity)) == 0)
        {
            _hitsToKnow = HitsToKnow;
        }

        EnchantmentValue = (Enchantment)bundle.Get(TagEnchantment);
        ImbueValue = bundle.GetEnum<Imbue>(TagImbue);
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);
        bundle.Put(TagUnfamiliarity, _hitsToKnow);
        bundle.Put(TagEnchantment, EnchantmentValue);
        bundle.Put(TagImbue, ImbueValue);
    }

    public override float AccuracyFactor(Hero hero)
    {
        var encumbrance = Str - hero.Str();

        if (this is not MissileWeapon)
            return (encumbrance > 0
                       ? (float)(Acu / Math.Pow(1.5, encumbrance))
                       : Acu) *
                   (ImbueValue == Imbue.Accuracy
                       ? 1.5f
                       : 1.0f);
        switch (hero.HeroClass)
        {
            case HeroClass.Warrior:
                encumbrance += 3;
                break;
            case HeroClass.Huntress:
                encumbrance -= 2;
                break;
            default:
                break;
        }

        return (encumbrance > 0 ? (float)(Acu / Math.Pow(1.5, encumbrance)) : Acu) *
               (ImbueValue == Imbue.Accuracy ? 1.5f : 1.0f);
    }

    public override float SpeedFactor(Hero hero)
    {
        var encumbrance = Str - hero.Str();
        if (this is MissileWeapon && hero.HeroClass == HeroClass.Huntress)
        {
            encumbrance -= 2;
        }

        return (encumbrance > 0 ? (float)(Dly * Math.Pow(1.2, encumbrance)) : Dly) *
               (ImbueValue == Imbue.Speed ? 0.6f : 1.0f);
    }

    public override int DamageRoll(Hero hero)
    {
        var damage = base.DamageRoll(hero);

        if (hero.RangedWeapon != null != (hero.HeroClass == HeroClass.Huntress)) return damage;
        var exStr = hero.Str() - Str;
        if (exStr > 0)
        {
            damage += Utils.Random.IntRange(0, exStr);
        }

        return damage;
    }

    public virtual Item Upgrade(bool enchant)
    {
        if (EnchantmentValue != null)
        {
            if (!enchant && Utils.Random.Int(Level()) > 0)
            {
                GLog.W(TxtIncompatible);
                Enchant(null);
            }
        }
        else
        {
            if (enchant)
            {
                Enchant();
            }
        }

        return base.Upgrade();
    }

    public override int MaxDurability(int lvl) => 5 * (lvl < 16 ? 16 - lvl : 1);

    public override string ToString() =>
        LevelKnown
            ? TextUtils.Format(IsBroken()
                    ? TxtBroken
                    : TxtToString,
                base.ToString(),
                Str)
            : base.ToString();

    public override string Name()
    {
        return EnchantmentValue == null
            ? base.Name()
            : EnchantmentValue.Name(base.Name());
    }

    public override Item Random()
    {
        if (!(Utils.Random.Float() < 0.4))
            return this;

        var n = 1;
        if (Utils.Random.Int(3) == 0)
        {
            n++;
            if (Utils.Random.Int(3) == 0)
            {
                n++;
            }
        }

        if (Utils.Random.Int(2) == 0)
        {
            Upgrade(n);
        }
        else
        {
            Degrade(n);
            Cursed = true;
        }

        return this;
    }

    public Weapon Enchant(Enchantment ench)
    {
        EnchantmentValue = ench;
        return this;
    }

    public Weapon Enchant()
    {
        var oldEnchantment = EnchantmentValue?.GetType();
        var ench = Enchantment.Random();
        while (ench.GetType() == oldEnchantment)
        {
            ench = Enchantment.Random();
        }

        return Enchant(ench);
    }

    public bool IsEnchanted() => EnchantmentValue != null;

    public override Glowing Glowing() => EnchantmentValue?.Glowing();

    public abstract class Enchantment : IBundlable
    {
        private static readonly Func<Enchantment>[] Enchants =
        [
            () => new Fire(),
            () => new Poison(),
            () => new Death(),
            () => new Paralysis(),
            () => new Leech(),
            () => new Slow(),
            () => new Shock(),
            () => new Instability(),
            () => new Horror(),
            () => new Luck(),
            () => new Tempering()
        ];

        private static readonly float[] Chances = [10, 10, 1, 2, 1, 2, 6, 3, 2, 2, 3];

        public abstract bool Proc(Weapon weapon, Char attacker, Char defender, int damage);

        public virtual string Name(string weaponName) => weaponName;

        public void RestoreFromBundle(Bundle bundle)
        {
        }

        public void StoreInBundle(Bundle bundle)
        {
        }

        public virtual Glowing Glowing() => View.Glowing.White;

        public static Enchantment Random() => Enchants[Utils.Random.Chances(Chances)]();
    }
}