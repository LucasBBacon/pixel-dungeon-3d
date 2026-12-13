using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Effects;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfReach : Wand
{
    private const string TxtYouNowHave = "You have magically transported {0} into your backpack";

    public WandOfReach()
    {
        NameValue = "Wand of Reach";
        HitChars = false;
    }

    protected override void OnZap(int cell)
    {
        var reach = Math.Min(Ballistica.Distance, Power() + 4);

        var mapUpdated = false;
        for (var i = 1; i < reach; i++)
        {
            var c = Ballistica.Trace[i];

            var before = Dungeon.Level.Map[c];

            var ch = Actor.FindChar(c);
            if (ch != null)
            {
                Actor.AddDelayed(new Swap(CurUser, ch), -1);
                break;
            }

            var heap = Dungeon.Level.Heaps.GetValueOrDefault(c);
            if (heap != null)
            {
                switch (heap.Type)
                {
                    case HeapType.Heap:
                        Transport(heap);
                        break;
                    case HeapType.Chest:
                    case HeapType.Mimic:
                    case HeapType.Tomb:
                    case HeapType.Skeleton:
                        heap.Open(CurUser);
                        break;
                    default:
                        break;
                }

                break;
            }

            Dungeon.Level.Press(c, null);
            if (before == Terrain.OpenDoor)
            {
                Levels.Level.Set(c, Terrain.Door);
                GameScene.UpdateMap(c);
            }
            else if (Levels.Level.Water[c])
            {
                GameScene.Ripple(c);
            }

            mapUpdated = mapUpdated || Dungeon.Level.Map[c] != before;
        }

        if (mapUpdated)
        {
            Dungeon.Observe();
        }
    }

    private void Transport(Heap heap)
    {
        var item = heap.PickUp();
        if (item.DoPickUp(CurUser))
        {
            switch (item)
            {
                case Dewdrop:
                    break;
                case ScrollOfUpgrade or ScrollOfEnchantment when ((Scroll)item).IsKnown():
                case PotionOfStrength or PotionOfMight when ((Potion)item).IsKnown():
                    GLog.P(TxtYouNowHave, item.Name());
                    break;
                default:
                    GLog.I(TxtYouNowHave, item.Name());
                    break;
            }
        }
        else
        {
            Dungeon.Level.Drop(item, CurUser.Pos).Sprite.Drop();
        }
    }

    protected override void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.Force, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    public override string Desc() =>
        "This utility wand can be used to grab objects from a distance and to switch places with enemies. " +
        "Waves of magic force radiated from it will affect all cells on their way triggering traps, " +
        "trampling high vegetation, opening closed doors and closing open ones.";
}