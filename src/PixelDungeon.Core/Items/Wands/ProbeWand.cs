namespace PixelDungeon.Core.Items.Wands;

public class ProbeWand : Wand
{
    public readonly List<int> Zapped = [];
    public bool InvisibleAtZap;
    public int ChargesAtZap;

    protected override void OnZap(int cell)
    {
        Zapped.Add(cell);
        InvisibleAtZap = CurUser.Invisible > 0;
        ChargesAtZap = CurCharges;
    }

    public override string Desc() => "probe";
}