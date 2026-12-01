using PixelDungeon.Core.Actors.Hero;

namespace PixelDungeon.Core.Items.Rings;

public class RingOfThorns : Ring
{
    public RingOfThorns()
    {
        NameValue = "Ring of Thorns";
    }

    public override Item Random()
    {
        Level(1);
        return this;
    }

    public override bool DoPickUp(Hero hero)
    {
        Identify();
        // TODO: Badges.validateRingOfThorns() and Badges.validateItemLevelAquired(this)
        return base.DoPickUp(hero);
    }

    public override bool IsUpgradable() => false;

    public override void Use()
    {
    }

    protected override RingBuff CreateBuff() => new Thorns(this);

    public override string Desc() => IsKnown()
        ? "Though this ring doesn't provide real thorns, an enemy that attacks you " +
          "will itself be wounded by a fraction of the damage that it inflicts. " +
          "Upgrading this ring won't give any additional bonuses."
        : base.Desc();

    public class Thorns : RingBuff
    {
        public Thorns(Ring ring) : base(ring)
        {
        }
    }
}