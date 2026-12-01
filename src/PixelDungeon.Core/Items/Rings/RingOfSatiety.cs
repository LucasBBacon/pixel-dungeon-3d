namespace PixelDungeon.Core.Items.Rings;

public class RingOfSatiety : Ring
{
    public RingOfSatiety()
    {
        NameValue = "Ring of Satiety";
    }

    protected override RingBuff CreateBuff() => new Satiety(this);

    public override string Desc() => IsKnown()
        ? "Wearing this ring you can go without food longer. Degraded rings of satiety will cause the opposite effect."
        : base.Desc();

    public class Satiety : RingBuff
    {
        public Satiety(Ring ring) : base(ring)
        {
        }
    }
}