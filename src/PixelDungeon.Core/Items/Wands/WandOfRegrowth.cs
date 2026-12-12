using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfRegrowth : Wand
{
    public WandOfRegrowth()
    {
        NameValue = "Wand of Regrowth";
    }

    protected override void OnZap(int cell)
    {
        for (var i = 1; i < Ballistica.Distance - 1; i++)
        {
            var p = Ballistica.Trace[i];
            var c = Dungeon.Level.Map[p];
            if (c is not (Terrain.Empty or Terrain.Embers or Terrain.EmptyDeco)) continue;
            Levels.Level.Set(p, Terrain.Grass);
            GameScene.UpdateMap(p);
            if (Dungeon.Visible[p])
            {
                GameScene.DiscoverTile(p, c);
            }
        }

        var target = Dungeon.Level.Map[cell];
        if (target is Terrain.Empty or Terrain.Embers or Terrain.EmptyDeco or Terrain.Grass or Terrain.HighGrass)
        {
            GameScene.Add(Blob.Seed<Regrowth>(cell, (Power() + 2) * 20));
        }
        else
        {
            GLog.I("nothing happened");
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Foliage, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "\"When life ceases new life always begins to grow... The eternal cycle always remains!\"";
}