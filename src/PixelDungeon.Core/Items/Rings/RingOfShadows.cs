namespace PixelDungeon.Core.Items.Rings;

public class RingOfShadows : Ring
{
    public RingOfShadows()
    {
        NameValue = "Ring of Shadows";
    }

    protected override RingBuff CreateBuff() => new Shadows(this);

    public override string Desc() => IsKnown()
        ? "Enemies will be less likely to notice you if you wear this ring. Degraded rings of shadows will alert enemies who might otherwise not have noticed your presence."
        : base.Desc();

    public class Shadows : RingBuff
    {
        public Shadows(Ring ring) : base(ring)
        {
        }
    }
}