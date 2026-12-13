using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Sprites;

namespace PixelDungeon.Core.Items.Bags;

public class WandHolster : Bag
{
    public WandHolster()
    {
        NameValue = "wand holster";
        ImageValue = ItemSpriteSheet.Holder;

        Size = 12;
    }

    public override bool Grab(Item item) => item is Wand;

    public override bool Collect(Bag container)
    {
        if (!base.Collect(container)) return false;
        if (Owner == null) return true;
        foreach (var item in Items)
        {
            ((Wand)item).Charge(Owner);
        }

        return true;
    }

    protected override void OnDetach()
    {
        foreach (var item in Items)
        {
            ((Wand)item).StopCharging();
        }
    }

    public override int Price() => 50;

    public override string Info() =>
        "This slim holder is made of leather of some exotic animal. " +
        "It allows to compactly carry up to " + Size + " wands.";
}