using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Effects;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;

namespace PixelDungeon.Core.Tests.Effects;

public class PushingTests : DungeonFixture
{
    private static Rat PlaceRat(int cell, FakeCharView view)
    {
        var rat = new Rat { Pos = cell, Sprite = view };
        GameScene.Add(rat);
        return rat;
    }

    private sealed class CountingActor : Actor
    {
        public int Acts;

        protected override bool Act()
        {
            Acts++;
            Remove(this);
            Next();
            return false;
        }
    }

    [Fact]
    public void Pushing_act_SlidesForPointOneFiveAndHoldsTheScheduler()
    {
        LoadLevel(
            "#####",
            "#<..#",
            "#####");
        PlaceHero(TestLevel.At(1, 1));
        var view = new FakeCharView { HoldSlides = true };
        var rat = PlaceRat(TestLevel.At(3, 1), view);
        var pushing = new Pushing(rat, TestLevel.At(2, 1), TestLevel.At(3, 1));
        Actor.AddDelayed(pushing, -1);

        Actor.Process();

        Assert.Equal(new[] { (TestLevel.At(2, 1), TestLevel.At(3, 1), 0.15f) }, view.Slides);
        Actor.Process(); // still current actor, scheduler is held
        Assert.Single(view.Slides);
    }

    [Fact]
    public void Pushing_SlideCompletes_RemovesItselfAndCallsNext()
    {
        LoadLevel(
            "#####",
            "#<..#",
            "#####");
        PlaceHero(TestLevel.At(1, 1));
        var view = new FakeCharView { HoldSlides = true };
        var rat = PlaceRat(TestLevel.At(3, 1), view);
        Actor.AddDelayed(new Pushing(rat, TestLevel.At(2, 1), TestLevel.At(3, 1)), -1);
        var after = new CountingActor();
        Actor.AddDelayed(after, -0.5f);

        Actor.Process();
        Actor.Process();
        Assert.Equal(0, after.Acts); // held while the slide runs

        view.CompleteSlides();
        Actor.Process();

        Assert.Equal(1, after.Acts); // released: Next() let the following actor run
        Assert.Single(view.Slides); // and Pushing was removed, not re-run
    }

    [Fact]
    public void Swarm_Split_TheCloneSlidesOutAtDelayMinusOne()
    {
        LoadLevel(
            "#####",
            "#<..#",
            "#...#",
            "#####");
        PlaceHero(TestLevel.At(1, 1));
        var swarm = new Swarm { Pos = TestLevel.At(2, 2), Sprite = new FakeCharView() };
        GameScene.Add(swarm);
        swarm.HP = 81;

        swarm.DefenseProc(Dungeon.Hero, 10);
        var clone = Dungeon.Level.Mobs
            .OfType<Swarm>()
            .Single(m => m != swarm);
        var view = new FakeCharView();
        clone.Sprite = view;

        Actor.Process();

        Assert.Equal(new[] { (swarm.Pos, clone.Pos, 0.15f) }, view.Slides);
    }
}