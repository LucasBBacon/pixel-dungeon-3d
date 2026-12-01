using PixelDungeon.Core.Actors.Hero;

namespace PixelDungeon.Core.Items.Rings;

public class RingOfDetection : Ring
{
    public RingOfDetection()
    {
        NameValue = "Ring of Detection";
    }

    public override bool DoEquip(Hero hero)
    {
        if (!base.DoEquip(hero)) return false;
        Dungeon.Hero.Search(false);
        return true;
    }

    protected override RingBuff CreateBuff() => new Detection(this);

    public override string Desc() => IsKnown()
        ? "Wearing this ring will allow the wearer to notice hidden secrets - " +
          "traps and secret doors - without taking time to search. Degraded rings of detection " +
          "will dull your senses, making it harder to notice secrets even when actively searching for them."
        : base.Desc();

    public class Detection : RingBuff
    {
        public Detection(Ring ring) : base(ring)
        {
        }
    }
}