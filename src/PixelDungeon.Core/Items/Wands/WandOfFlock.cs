using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Mobs.Npcs;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfFlock : Wand
{
    public WandOfFlock()
    {
        NameValue = "Wand of Flock";
    }

    protected override void OnZap(int cell)
    {
        var level = Power();

        var n = level + 2;

        if (Actor.FindChar(cell) != null && Ballistica.Distance > 2)
        {
            cell = Ballistica.Trace[Ballistica.Distance - 2];
        }

        var passable = BArray.Or(Levels.Level.Passable, Levels.Level.Avoid, null);
        foreach (var actor in Actor.All())
        {
            if (actor is Char ch)
            {
                passable[ch.Pos] = false;
            }
        }

        PathFinder.BuildDistanceMap(cell, passable, n);
        var dist = 0;

        if (Actor.FindChar(cell) != null)
        {
            PathFinder.Distance[cell] = int.MaxValue;
            dist = 1;
        }

        var lifespan = level + 3;

        for (var i = 0; i < n; i++)
        {
            do
            {
                for (var j = 0; j < Levels.Level.Length; j++)
                {
                    if (PathFinder.Distance[j] == dist)
                    {
                        var sheep = new Sheep
                        {
                            Lifespan = lifespan,
                            Pos = j
                        };
                        GameScene.Add(sheep);
                        Dungeon.Level.MobPress(sheep);

                        GameScene.Splash(j, 0xFFEEEEEE, 4);

                        PathFinder.Distance[j] = int.MaxValue;

                        goto nextSheep;
                    }
                }

                dist++;
            } while (dist < n);

            nextSheep: ;
        }
    }

    public override string Desc() =>
        "A flick of this wand summons a flock of magic sheep, creating temporary impenetrable obstacle.";

    public class Sheep : Npc
    {
        private static readonly string[] Quotes = { "Baa!", "Baa?", "Baa.", "Baa..." };

        public Sheep()
        {
            Name = "sheep";
        }

        // // Faithful to the Java: Lifespan and initialized are not bundled,
        // so a restored sheep fades within two turns
        public float Lifespan;

        private bool _initialized = false;

        protected override bool Act()
        {
            if (_initialized)
            {
                HP = 0;

                Destroy();
                Sprite.Die();
            }
            else
            {
                _initialized = true;
                Spend(Lifespan + Utils.Random.Float(2));
            }

            return true;
        }

        public override void Damage(int dmg, object src)
        {
        }

        public override string Description() =>
            "This is a magic sheep. What's so magical about it? You can't kill it. " +
            "It will stand there until it magcially fades away, all the while chewing cud with a blank stare.";

        public override void Interact()
        {
            Yell(Utils.Random.Element(Quotes));
        }
    }
}