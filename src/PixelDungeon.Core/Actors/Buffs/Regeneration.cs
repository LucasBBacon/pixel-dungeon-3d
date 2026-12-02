using PixelDungeon.Core.Items.Rings;

namespace PixelDungeon.Core.Actors.Buffs;

public class Regeneration : Buff
{
    private const float RegenerationDelay = 10;

    protected override bool Act()
    {
        if (Target.IsAlive())
        {
            if (Target.HP < Target.HT && !((Hero.Hero)Target).IsStarving())
            {
                Target.HP += 1;
            }

            var bonus = Target.GetBuffs<RingOfMending.Rejuvenation>().Sum(buff => buff.Level);
            Spend((float)(RegenerationDelay / Math.Pow(1.2, bonus)));
        }
        else
        {
            Diactivate();
        }

        return true;
    }

    // Test shim, Act() is protected on Actor, tests drive one tick without scheduler's time bookkeeping
    public bool ActForTest() => Act();
}