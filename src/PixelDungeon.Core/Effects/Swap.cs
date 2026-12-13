using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Levels;

namespace PixelDungeon.Core.Effects;

public class Swap : Actor
{
    private readonly Char _ch1;
    private readonly Char _ch2;

    private bool _done1;
    private bool _done2;

    private readonly float _delay;

    public Swap(Char ch1, Char ch2)
    {
        _ch1 = ch1;
        _ch2 = ch2;

        _delay = Level.Distance(ch1.Pos, ch2.Pos) * 0.1f;
    }

    protected override bool Act()
    {
        // Deviation: Java starts both effects in the constructor
        // null view finishes at once, which there would run Finish before the actor is added
        _ch1.Sprite.Slide(_ch1.Pos, _ch2.Pos, _delay, () => Finish(true));
        _ch2.Sprite.Slide(_ch2.Pos, _ch1.Pos, _delay, () => Finish(false));
        return false;
    }

    private void Finish(bool first)
    {
        if (first)
        {
            _done1 = true;
        }
        else
        {
            _done2 = true;
        }

        if (!_done1 || !_done2) return;
        Remove(this);
        Next();

        (_ch1.Pos, _ch2.Pos) = (_ch2.Pos, _ch1.Pos);

        if (!_ch1.Flying)
        {
            if (_ch1 is Mob mob1)
            {
                Dungeon.Level.MobPress(mob1);
            }
            else
            {
                Dungeon.Level.Press(_ch1.Pos, _ch1);
            }
        }

        if (!_ch2.Flying)
        {
            if (_ch2 is Mob mob2)
            {
                Dungeon.Level.MobPress(mob2);
            }
            else
            {
                Dungeon.Level.Press(_ch2.Pos, _ch2);
            }
        }

        if (_ch1 == Dungeon.Hero || _ch2 == Dungeon.Hero)
        {
            Dungeon.Observe();
        }
    }
}