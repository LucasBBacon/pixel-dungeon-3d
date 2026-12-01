namespace PixelDungeon.Core.Items.Rings;

public class RingOfHaste : Ring
{
    public RingOfHaste()
    {
        NameValue = "Ring of Haste";
    }

    protected override RingBuff CreateBuff() => new Haste(this);

    public override string Desc() => IsKnown()
        ? "This ring accelerates the wearer's flow of time, allowing one to perform all actions a little faster."
        : base.Desc();

    public class Haste : RingBuff
    {
        public Haste(Ring ring) : base(ring)
        {
        }
    }
}