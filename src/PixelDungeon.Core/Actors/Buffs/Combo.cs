using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Actors.Buffs;

public class Combo : Buff
{
    private const string TxtCombo = "{0} hit combo!";

    public int Count = 0;

    public override int Icon() => BuffIndicator.Combo;

    public override string ToString() => "Combo";

    public int Hit(Char enemy, int damage)
    {
        Count++;

        if (Count >= 3)
        {
            // TODO: Badges.validateMasteryCombo(count)

            GLog.P(TxtCombo, Count);
            Postpone(1.41f - Count / 10f);
            return (int)(damage * (Count - 2) / 5f);
        }
        else
        {
            Postpone(1.1f);
            return 0;
        }
    }

    protected override bool Act()
    {
        Detach();
        return true;
    }
}