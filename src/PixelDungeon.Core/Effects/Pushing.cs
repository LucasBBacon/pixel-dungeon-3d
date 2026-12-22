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
        // deviation, java starts its effect only for a non-null sprite
        // port's sprite is never null
        _ch.Sprite.Slide(_from, _to, Delay, () =>
        {
            Remove(this);
            Next();
        });
        return false;
    }
}