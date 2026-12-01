namespace PixelDungeon.Core.Items.Rings;

public class RingOfAccuracy : Ring
{
    public RingOfAccuracy()
    {
        NameValue = "Ring of Accuracy";
    }

    protected override RingBuff CreateBuff() => new Accuracy(this);

    public override string Desc() => IsKnown()
        ? "This ring increases your chance to hit the enemy."
        : base.Desc();

    public class Accuracy : RingBuff
    {
        public Accuracy(Ring ring) : base(ring)
        {
        }
    }
}