using System.Reflection;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Tests.Levels;
using PixelDungeon.Core.Tests.View;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Tests;

public abstract class DungeonFixture : IDisposable
{
    protected sealed class SpyHero : Hero
    {
        public float TimeLeft => Cooldown();
    }

    protected static float CooldownOf(Actor actor)
    {
        var cooldown = typeof(Actor).GetMethod("Cooldown",
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (float)cooldown.Invoke(actor, null);
    }

    protected readonly RecordingGameView View;

    protected DungeonFixture()
    {
        Dungeon.Reset();
        StartScene.CurClass = HeroClass.Rogue;
        PathFinder.SetMapSize(Level.Width, Level.Height);
        Random.Seed(1);
        View = new RecordingGameView();
        GameScene.Instance = View;
        Dungeon.Hero = new Hero(); // unscheduled until PlaceHero
    }

    public void Dispose()
    {
        GameScene.Instance = NullGameView.Instance;
        StartScene.CurClass = HeroClass.Rogue;
        Dungeon.Reset();
    }

    protected TestLevel LoadLevel(params string[] rows)
    {
        var level = TestLevel.FromRows(rows);
        Dungeon.Level = level;
        return level;
    }

    protected Hero PlaceHero(int cell)
    {
        var hero = Dungeon.Hero;
        hero.Pos = cell;
        Actor.Add(hero);
        Actor.OccupyCell(hero);
        Dungeon.Observe();
        return hero;
    }
}