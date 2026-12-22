using PixelDungeon.Core.Ui;

namespace PixelDungeon.Core.Actors.Buffs;

public class Barkskin : Buff
{
    private int _level = 0;

    protected override bool Act()
    {
        if (Target.IsAlive())
        {
            Spend(Tick);
            if (--_level <= 0)
            {
                Detach();
            }
        }
        else
        {
            Detach();
        }

        return true;
    }

    public int Level() => _level;

    public void Level(int value)
    {
        if (_level < value)
        {
            _level = value;
        }
    }

    public override int Icon() => BuffIndicator.Barkskin;

    public override string ToString() => "Barkskin";
}