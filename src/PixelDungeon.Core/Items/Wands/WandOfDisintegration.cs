using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfDisintegration : Wand
{
    public WandOfDisintegration()
    {
        NameValue = "Wand of Disintegration";
        HitChars = false;
    }

    protected override void OnZap(int cell)
    {
        var terrainAffected = false;

        var level = Power();

        var maxDistance = Distance();
        Ballistica.Distance = Math.Min(Ballistica.Distance, maxDistance);

        var chars = new List<Char>();

        for (var i = 1; i < Ballistica.Distance; i++)
        {
            var c = Ballistica.Trace[i];

            Char ch;
            if ((ch = Actor.FindChar(c)) != null)
            {
                chars.Add(ch);
            }

            var terr = Dungeon.Level.Map[c];
            switch (terr)
            {
                case Terrain.Door or Terrain.Sign:
                    Dungeon.Level.Destroy(c);
                    GameScene.UpdateMap(c);
                    terrainAffected = true;
                    break;
                case Terrain.HighGrass:
                    Levels.Level.Set(c, Terrain.Grass);
                    GameScene.UpdateMap(c);
                    terrainAffected = true;
                    break;
            }

            GameScene.Splash(c, 0xFFCC33FF, Utils.Random.IntRange(1, 2));
        }

        if (terrainAffected)
        {
            Dungeon.Observe();
        }

        var lvl = level + chars.Count;
        var dmgMin = lvl;
        var dmgMax = 8 + lvl * lvl / 3;
        foreach (var ch in chars)
        {
            ch.Damage(Utils.Random.NormalIntRange(dmgMin, dmgMax), this);
            ch.Sprite.Burst(0xFFCC33FF, Utils.Random.IntRange(1, 2));
            ch.Sprite.Flash();
        }
    }

    private int Distance() => Level() + 4;

    protected override void Fx(int cell, Action callback)
    {
        cell = Ballistica.Trace[Math.Min(Ballistica.Distance, Distance()) - 1];
        GameScene.DeathRay(CurUser.Pos, cell);
        callback();
    }

    public override string Desc() =>
        "This wand emits a beam of destructive energy, which pierces all creatures in its way. " +
        "The more targets it hits, the more damage it inflicts to each of them.";
}