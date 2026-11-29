using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Blobs;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Bags;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Scenes;

public static class GameScene
{
    public static IGameView Instance = NullGameView.Instance;

    public static void UpdateMap() => Instance.UpdateMap();
    public static void UpdateMap(int cell) => Instance.UpdateMap(cell);
    public static void DiscoverTile(int pos, int oldValue) => Instance.DiscoverTile(pos, oldValue);
    public static void AfterObserve() => Instance.AfterObserve();
    public static void Ready() => Instance.Ready();
    public static void Effect(EffectKind kind, int cell) => Instance.Effect(kind, cell);
    public static void Shake(float magnitude, float duration) => Instance.Shake(magnitude, duration);
    public static void Show(WindowRequest request) => Instance.ShowWindow(request);
    public static void SwitchLevel(InterlevelMode mode) => Instance.SwitchLevel(mode);
    public static void Add(Heap heap) => Instance.AddHeap(heap);
    public static void Discard(Heap heap) => Instance.DiscardHeap(heap);

    // GameScene.java add(Mob) and add(Mob, float) bundle level bookkeeping
    // scheduling and cell occupancy with sprite creation
    // only the last is view work, so the other 3 stay here and NullGameView can't swallow a mob
    public static void Add(Mob mob)
    {
        Dungeon.Level.Mobs.Add(mob);
        Actor.Add(mob);
        Actor.OccupyCell(mob);
        Instance.AddMob(mob);
    }

    public static void Add(Mob mob, float delay)
    {
        Dungeon.Level.Mobs.Add(mob);
        Actor.AddDelayed(mob, delay);
        Actor.OccupyCell(mob);
        Instance.AddMob(mob);
    }

    public static void GameOver() => Instance.GameOver();

    public static void PickUp(Item item) => Instance.PickUp(item);

    public static void SelectCell(ICellListener listener) => Instance.SelectCell((listener));

    // Item.cast in the java recycles a MissileSprite and resets it with this callback
    public static void Missile(int from, int to, Item item, Action onComplete) =>
        Instance.Missile(from, to, item, onComplete);

    public static void MagicMissile(MagicMissileKind kind, int from, int to, Action onComplete) =>
        Instance.MagicMissile(kind, from, to, onComplete);

    public static void DeathRay(int from, int to) => Instance.DeathRay(from, to);

    public static void Ripple(int cell) => Instance.Ripple(cell);

    public static void RefreshQuickSlots() => Instance.RefreshQuickSlots();
    public static void ShowBag(Bag bag) => Instance.ShowBag(bag); // GameScene.show(new WndBag(...)) in java

    public static void SelectItem(Action<Item> listener, BagMode mode, string title) =>
        Instance.SelectItem(listener, mode, title);

    public static void Add(Blob gas)
    {
        Actor.Add(gas);
        Instance.AddBlob(gas);
    }

    public static void Flash(uint color) => Instance.Flash(color);

    public static void Splash(int cell, uint color, int n) => Instance.Splash(cell, color, n);

    public static void Add(Plant plant) => Instance.AddPlant(plant);

    public static void Lightning(int[] cells, int length, Action onComplete)
    {
        Sample.Play(Assets.SndLightning);
        Instance.Lightning(cells, length, onComplete);
    }

    // The droppedItems loop from GameScene.create in the Java: items that fell down a chasm land on random respawn cells of the level below
    // Core owns it so it can be tested, the view calls it
    public static void LandDroppedItems()
    {
        var dropped = Dungeon.DroppedItems.GetValueOrDefault(Dungeon.Depth);
        if (dropped == null) return;

        foreach (var item in dropped)
        {
            var pos = Dungeon.Level.RandomRespawnCell();

            switch (item)
            {
                case Potion potion:
                    potion.Shatter(pos);
                    break;
                case Plant.Seed seed:
                    Dungeon.Level.PlantSeed(seed, pos);
                    break;
                default:
                    Dungeon.Level.Drop(item, pos);
                    break;
            }
        }

        Dungeon.DroppedItems.Remove(Dungeon.Depth);
    }
}