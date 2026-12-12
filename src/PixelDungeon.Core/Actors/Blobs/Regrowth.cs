using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Scenes;

namespace PixelDungeon.Core.Actors.Blobs;

public class Regrowth : Blob
{
    protected override void Evolve()
    {
        base.Evolve();

        if (Volume <= 0) return;
        var mapUpdated = false;

        for (var i = 0; i < Length; i++)
        {
            if (Off[i] <= 0) continue;
            var c = Dungeon.Level.Map[i];
            var c1 = c switch
            {
                Terrain.Empty or Terrain.Embers or Terrain.EmptyDeco => Cur[i] > 9
                    ? Terrain.HighGrass
                    : Terrain.Grass,
                Terrain.Grass when Cur[i] > 9 => Terrain.HighGrass,
                _ => c
            };

            if (c1 != c)
            {
                // Kept from the Java: it sets HIGH_GRASS whatever c1 is, so regrowth always grows high grass
                Level.Set(i, Terrain.HighGrass);
                mapUpdated = true;

                GameScene.UpdateMap(i);
                if (Dungeon.Visible[i])
                {
                    GameScene.DiscoverTile(i, c);
                }
            }

            var ch = FindChar(i);
            if (ch != null)
            {
                Buff.Prolong<Roots>(ch, Tick);
            }
        }

        if (mapUpdated)
        {
            Dungeon.Observe();
        }
    }
}