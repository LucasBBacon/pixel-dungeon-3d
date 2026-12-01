namespace PixelDungeon.Core.Items.Rings;

public class RingOfPower : Ring
{
    public RingOfPower()
    {
        NameValue = "Ring of Power";
    }

    protected override RingBuff CreateBuff() => new Power(this);

    public override string Desc() => IsKnown()
        ? "Your wands will become more powerful in the energy field that radiates from this ring. Degraded rings of power will instead weaken your wands."
        : base.Desc();

    public class Power : RingBuff
    {
        public Power(Ring ring) : base(ring)
        {
        }
    }
}