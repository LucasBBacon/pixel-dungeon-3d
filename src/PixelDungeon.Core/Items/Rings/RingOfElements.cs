using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Levels.Traps;

namespace PixelDungeon.Core.Items.Rings;

public class RingOfElements : Ring
{
    public RingOfElements()
    {
        NameValue = "Ring of Elements";
    }

    protected override RingBuff CreateBuff() => new Resistance(this);

    private static readonly HashSet<Type> Empty = [];

    private static readonly HashSet<Type> Full =
    [
        typeof(Burning),
        typeof(ToxicGas),
        typeof(Poison),
        typeof(LightningTrap.Electricity) // TODO: Warlock
        // TODO: Eye
        // TODO: Yog.BurningFist
    ];

    public override string Desc() => IsKnown()
        ? "This ring provides resistance to different elements, such as fire, " +
          "electricity, gases etc. Also it decreases duration of negative effects."
        : base.Desc();

    public class Resistance : RingBuff
    {
        public Resistance(Ring ring) : base(ring)
        {
        }

        public HashSet<Type> Resistances() =>
            Utils.Random.Int(Level + 3) >= 3
                ? Full
                : Empty;

        public float DurationFactor() => Level < 0
            ? 1
            : (2 + 0.5f * Level) / (2 + Level);
    }
}