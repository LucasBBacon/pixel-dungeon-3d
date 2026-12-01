namespace PixelDungeon.Core.Items.Rings;

public class RingOfHerbalism : Ring
{
    public RingOfHerbalism()
    {
        NameValue = "Ring of Herbalism";
    }

    protected override RingBuff CreateBuff() => new Herbalism(this);

    public override string Desc() => IsKnown()
        ? "This ring increases your chance to gather dew and seeds from trampled grass."
        : base.Desc();

    public class Herbalism : RingBuff
    {
        public Herbalism(Ring ring) : base(ring)
        {
        }
    }
}