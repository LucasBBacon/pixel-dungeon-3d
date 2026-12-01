using PixelDungeon.Core.Actors.Hero;

namespace PixelDungeon.Core.Items.Rings;

public class RingOfHaggler : Ring
{
    public RingOfHaggler()
    {
        NameValue = "Ring of Haggler";
    }

    protected override RingBuff CreateBuff() => new Haggling(this);

    public override Item Random()
    {
        Level(1);
        return this;
    }

    public override bool DoPickUp(Hero hero)
    {
        Identify();
        // TODO: Badges.validateRingOfHaggler() and Badges.validateItemLevelAquired(this)
        return base.DoPickUp(hero);
    }

    public override bool IsUpgradable() => false;

    public override void Use()
    {
    }

    public override string Desc() => IsKnown()
        ? "In fact this ring doesn't provide any magic effect, but it demonstrates " +
          "to shopkeepers and vendors, that the owner of the ring is a member of " +
          "The Thieves' Guild. Usually they are glad to give a discount in exchange " +
          "for temporary immunity guarantee. Upgrading this ring won't give any additional bonuses."
        : base.Desc();

    public class Haggling : RingBuff
    {
        public Haggling(Ring ring) : base(ring)
        {
        }
    }
}