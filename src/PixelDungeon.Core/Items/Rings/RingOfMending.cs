namespace PixelDungeon.Core.Items.Rings;

public class RingOfMending : Ring
{
    public RingOfMending()
    {
        NameValue = "Ring of Mending";
    }

    protected override RingBuff CreateBuff() => new Rejuvenation(this);

    public override string Desc() => IsKnown()
        ? "This ring increases the body's regenerative properties, allowing one to recover lost health at an accelerated rate. Degraded rings will decrease or even halt one's natural regeneration."
        : base.Desc();

    public class Rejuvenation : RingBuff
    {
        public Rejuvenation(Ring ring) : base(ring)
        {
        }
    }
}