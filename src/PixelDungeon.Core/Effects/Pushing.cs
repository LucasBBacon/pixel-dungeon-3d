using PixelDungeon.Core.Actors;

namespace PixelDungeon.Core.Effects;

public sealed class Pushing : Actor
{
    private const float Delay = 0.15f;

    private readonly Char _ch;
    private readonly int _from;
    private readonly int _to;

    public Pushing(Char ch, int from, int to)
    {
        _ch = ch;
        _from = from;
        _to = to;
    }

    protected override bool Act()
    {
        // deviation, Javas null-sprite branch removed the actor and returned true
        // port's Sprite is never null (NullCharView completes at once), it always slides
        // It also reads the sprite here in Act rather than capturing it in the constructor,
        // as sprite may be assigned after construction
        _ch.Sprite.Slide(_from, _to, Delay, () =>
        {
            Remove(this);
            Next();
        });
        return false;
    }
}