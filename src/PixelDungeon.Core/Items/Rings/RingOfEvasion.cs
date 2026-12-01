namespace PixelDungeon.Core.Items.Rings;

public class RingOfEvasion : Ring
{
    public RingOfEvasion()
    {
        NameValue = "Ring of Evasion";
    }

    protected override RingBuff CreateBuff() => new Evasion(this);

    public override string Desc() => IsKnown()
        ? "This ring increases your chance to dodge enemy attack."
        : base.Desc();

    public class Evasion : RingBuff
    {
        public Evasion(Ring ring) : base(ring)
        {
        }
    }
}