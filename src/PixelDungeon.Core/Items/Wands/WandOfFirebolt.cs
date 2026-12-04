using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfFirebolt : Wand
{
    public WandOfFirebolt()
    {
        NameValue = "Wand of Firebolt";
    }

    protected override void OnZap(int cell)
    {
        var level = Power();

        for (var i = 1; i < Ballistica.Distance - 1; i++)
        {
            var c = Ballistica.Trace[i];
            if (Levels.Level.Flammable[c])
            {
                GameScene.Add(Blob.Seed<Fire>(c, 1));
            }
        }

        GameScene.Add(Blob.Seed<Fire>(cell, 1));

        var ch = Actor.FindChar(cell);
        if (ch == null) return;
        ch.Damage(Utils.Random.Int(1, 8 + level * level), this);
        Buff.Affect<Burning>(ch).Reignite(ch);

        ch.Sprite.Burst(0xFFEE7722, 5);

        if (ch != CurUser || ch.IsAlive()) return;
        Dungeon.Fail(TextUtils.Format(ResultDescriptions.Wand, NameValue, Dungeon.Depth));
        GLog.N("You killed yourself with your own Wand of Firebolt...");
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Fire, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "This wand unleashes bursts of magical fire. It will ignite " +
        "flammable terrain, and will damage and burn a creature it hits.";
}