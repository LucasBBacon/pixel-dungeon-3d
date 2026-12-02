using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Sprites;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Rings;

public class Ring : EquipableItem
{
    private const int TicksToKnow = 200;

    private const float TimeToEquip = 1f;

    private const string TxtIdentify = "you are now familiar enough with your {0} to identify it. It is {1}.";

    private const string TxtUnequipTitle = "Unequip one ring";

    private const string TxtUnequipMessage = "You can only wear two rings at a time. " +
                                             "Unequip one of your equipped rings.";

    protected RingBuff _buff;

    private int _ticksToKnow = TicksToKnow;

    private static readonly Type[] Rings =
    [
        typeof(RingOfMending),
        typeof(RingOfDetection),
        typeof(RingOfShadows),
        typeof(RingOfPower),
        typeof(RingOfHerbalism),
        typeof(RingOfAccuracy),
        typeof(RingOfEvasion),
        typeof(RingOfSatiety),
        typeof(RingOfHaste),
        typeof(RingOfHaggler),
        typeof(RingOfElements),
        typeof(RingOfThorns),
    ];

    private static readonly string[] Gems =
    [
        "diamond",
        "opal",
        "garnet",
        "ruby",
        "amethyst",
        "topaz",
        "onyx",
        "tourmaline",
        "emerald",
        "sapphire",
        "quartz",
        "agate"
    ];

    private static readonly int[] Images =
    [
        ItemSpriteSheet.RingDiamond,
        ItemSpriteSheet.RingOpal,
        ItemSpriteSheet.RingGarnet,
        ItemSpriteSheet.RingRuby,
        ItemSpriteSheet.RingAmethyst,
        ItemSpriteSheet.RingTopaz,
        ItemSpriteSheet.RingOnyx,
        ItemSpriteSheet.RingTourmaline,
        ItemSpriteSheet.RingEmerald,
        ItemSpriteSheet.RingSapphire,
        ItemSpriteSheet.RingQuartz,
        ItemSpriteSheet.RingAgate
    ];

    private static ItemStatusHandler<Ring> _handler;

    private string _gem;

    public Ring()
    {
        SyncGem();
    }

    public void SyncGem()
    {
        ImageValue = _handler.Image(this);
        _gem = _handler.Label(this);
    }

    public static void InitGems() => _handler = new ItemStatusHandler<Ring>(Rings, Gems, Images);

    public override bool DoEquip(Hero hero)
    {
        if (hero.Belongings.Ring1 != null && hero.Belongings.Ring2 != null)
        {
            var r1 = hero.Belongings.Ring1;
            var r2 = hero.Belongings.Ring2;

            GameScene.Show(new WindowRequest(TxtUnequipTitle, TxtUnequipMessage,
                [TextUtils.Capitalize(r1.ToString()), TextUtils.Capitalize(r2.ToString())],
                index =>
                {
                    Detach(hero.Belongings.Backpack);

                    var equipped = index == 0 ? r1 : r2;
                    if (equipped.DoUnequip(hero, true, false))
                    {
                        DoEquip(hero);
                    }
                    else
                    {
                        Collect(hero.Belongings.Backpack);
                    }
                }));
            return false;
        }

        if (hero.Belongings.Ring1 == null)
        {
            hero.Belongings.Ring1 = this;
        }
        else
        {
            hero.Belongings.Ring2 = this;
        }

        Detach(hero.Belongings.Backpack);

        Activate(hero);

        CursedKnown = true;
        if (Cursed)
        {
            EquipCursed(hero);
            GLog.N("your " + this + " tightens around your finger painfully");
        }

        hero.SpendAndNext(TimeToEquip);
        return true;
    }

    public void Activate(Char ch)
    {
        _buff = CreateBuff();
        _buff.AttachTo(ch);
    }

    public override bool DoUnequip(Hero hero, bool collect, bool single)
    {
        if (!base.DoUnequip(hero, collect, single)) return false;

        if (hero.Belongings.Ring1 == this)
        {
            hero.Belongings.Ring1 = null;
        }
        else
        {
            hero.Belongings.Ring2 = null;
        }

        hero.Remove(_buff);
        _buff = null;
        return true;
    }

    public override bool IsEquipped(Hero hero) => hero.Belongings.Ring1 == this || hero.Belongings.Ring2 == this;

    public override int EffectiveLevel() => IsBroken() ? 1 : Level();

    private void RenewBuff()
    {
        if (_buff == null) return;
        var owner = _buff.Target;
        _buff.Detach();
        if ((_buff = CreateBuff()) != null)
        {
            _buff.AttachTo(owner);
        }
    }

    public override void GetBroken()
    {
        RenewBuff();
        base.GetBroken();
    }

    public override void Fix()
    {
        base.Fix();
        RenewBuff();
    }

    public override int MaxDurability(int lvl)
    {
        if (lvl <= 1)
        {
            return int.MaxValue;
        }

        return 100 * (lvl < 16 ? 16 - lvl : 1);
    }

    public bool IsKnown() => _handler.IsKnown(this);

    protected void SetKnown()
    {
        if (!IsKnown())
        {
            _handler.Know(this);
        }

        // TODO: Badges.validateAllRingsIdentified()
    }

    public override string ToString() =>
        LevelKnown && IsBroken()
            ? "broken " + base.ToString()
            : base.ToString();

    public override string Name() => IsKnown() ? NameValue : _gem + " ring";

    public override string Desc() =>
        "This metal band is adorned with a large " + _gem + " gem " +
        "that glitters in the darkness. Who knows what effect it has when worn?";

    public override string Info()
    {
        if (IsEquipped(Dungeon.Hero))
        {
            return Desc() + "\n\n" + "The " + Name() + " is on your finger" +
                   (Cursed ? ", and because it is cursed, you are powerless to remove it." : ".");
        }

        if (Cursed && CursedKnown)
        {
            return Desc() + "\n\nYou can feel a malevolent magic lurking within the " + Name() + ".";
        }

        return Desc();
    }

    public override bool IsIdentified() => base.IsIdentified() && IsKnown();

    public override Item Identify()
    {
        SetKnown();
        return base.Identify();
    }

    public override Item Random()
    {
        var lvl = Utils.Random.Int(1, 3);
        if (Utils.Random.Float() < 0.3f)
        {
            Degrade(lvl);
            Cursed = true;
        }
        else
        {
            Upgrade(lvl);
        }

        return this;
    }

    public static bool AllKnown() => _handler.Known().Count == Rings.Length - 2;

    public override int Price() => ConsiderState(80);

    protected virtual RingBuff CreateBuff() => null;

    private const string UnfamiliarityTag = "unfamiliarity";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);
        if ((_ticksToKnow = bundle.GetInt(UnfamiliarityTag)) == 0)
        {
            _ticksToKnow = TicksToKnow;
        }
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);
        bundle.Put(UnfamiliarityTag, _ticksToKnow);
    }

    public class RingBuff : Buff
    {
        private const string TxtKnown = "This is a {0}";
        private readonly Ring _ring;
        public int Level;

        public RingBuff(Ring ring)
        {
            _ring = ring;
            Level = ring.EffectiveLevel();
        }

        public override bool AttachTo(Char target)
        {
            if (target is Hero { HeroClass: HeroClass.Rogue } && !_ring.IsKnown())
            {
                _ring.SetKnown();
                GLog.I(TxtKnown, _ring.Name());
            }

            return base.AttachTo(target);
        }

        protected override bool Act()
        {
            if (!_ring.IsIdentified() && --_ring._ticksToKnow <= 0)
            {
                var gemName = _ring.Name();
                _ring.Identify();
                GLog.W(TxtIdentify, gemName, _ring.ToString());
                // TODO: Badges.validateItemLevelAcquired(ring)
            }

            _ring.Use();
            Spend(Tick);

            return true;
        }
    }
}