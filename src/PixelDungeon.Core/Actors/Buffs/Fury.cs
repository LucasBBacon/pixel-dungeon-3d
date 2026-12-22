using PixelDungeon.Core.Ui;

namespace PixelDungeon.Core.Actors.Buffs;

public class Fury : Buff
{
    public static float Level = 0.4f;

    protected override bool Act()
    {
        if (Target.HP > Target.HT * Level)
        {
            Detach();
        }

        Spend(Tick);
        return true;
    }

    public override int Icon() => BuffIndicator.Fury;

    public override string ToString() => "Fury";
}