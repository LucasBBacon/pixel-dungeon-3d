using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Bags;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Sprites;
using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public abstract class Wand : KindOfWeapon
{
    private const int UsagesToKnow = 40;

    public const string AcZap = "ZAP";

    private const string TxtWood = "This thin {0} wand is warm to the touch. Who knows what it will do when used?";

    private const string TxtDamage =
        "When this wand is used as a melee weapon, its average damage is {0} points per hit.";

    private const string TxtWeapon = "You can use this wand as a melee weapon.";
    private const string TxtFizzles = "your wand fizzles; it must be out of charges for now";
    private const string TxtSelfTarget = "You can't target yourself";
    private const string TxtIdentify = "You are now familiar enough with your {0}.";

    private const float TimeToZap = 1f;

    public int MaxCharges;
    public int CurCharges;

    protected Charger CurCharger;

    private bool _curChargeKnown;

    private int _usagesToKnow = UsagesToKnow;

    protected bool HitChars = true;

    private static readonly string[] KindNames =
    [
        "WandOfTeleportation",
        "WandOfSlowness",
        "WandOfFirebolt",
        "WandOfPoison",
        "WandOfRegrowth",
        "WandOfBlink",
        "WandOfLightning",
        "WandOfAmok",
        "WandOfReach",
        "WandOfFlock",
        "WandOfDisintegration",
        "WandOfAvalanche"
    ];

    private static readonly Type[] Kinds = ResolveKinds();

    private static Type[] ResolveKinds()
    {
        var kinds = new Type[KindNames.Length];
        for (var i = 0; i < kinds.Length; i++)
        {
            kinds[i] = typeof(Wand).Assembly.GetType("PixelDungeon.Core.Items.Wands." + KindNames[i]) ??
                       typeof(int).MakeArrayType(i + 1);
        }

        return kinds;
    }

    private static readonly string[] Woods =
    [
        "holly",
        "yew",
        "ebony",
        "cherry",
        "teak",
        "rowan",
        "willow",
        "mahogany",
        "bamboo",
        "purpleheart",
        "oak",
        "birch"
    ];

    private static readonly int[] Images =
    [
        ItemSpriteSheet.WandHolly,
        ItemSpriteSheet.WandYew,
        ItemSpriteSheet.WandEbony,
        ItemSpriteSheet.WandCherry,
        ItemSpriteSheet.WandTeak,
        ItemSpriteSheet.WandRowan,
        ItemSpriteSheet.WandWillow,
        ItemSpriteSheet.WandMahogany,
        ItemSpriteSheet.WandBamboo,
        ItemSpriteSheet.WandPurpleheart,
        ItemSpriteSheet.WandOak,
        ItemSpriteSheet.WandBirch
    ];

    private static ItemStatusHandler<Wand> _handler;

    private string _wood;

    public static void InitWoods() => _handler = new ItemStatusHandler<Wand>(Kinds, Woods, Images);

    public static void Save(Bundle bundle)
    {
        // TODO: Dungeon.saveGame to call this
        _handler.Save(bundle);
    }

    public static void Restore(Bundle bundle)
    {
        _handler = new ItemStatusHandler<Wand>(Kinds, Woods, Images, bundle);
    }

    public Wand()
    {
        MaxCharges = InitialCharges();
        CurCharges = MaxCharges;

        DefaultAction = AcZap;

        try
        {
            ImageValue = _handler.Image(this);
            _wood = _handler.Label(this);
        }
        catch (KeyNotFoundException)
        {
            // wand of magic missile, not in handler
        }
    }

    public override List<string> Actions(Hero hero)
    {
        var actions = base.Actions(hero);

        if (CurCharges > 0 || !_curChargeKnown)
        {
            actions.Add(AcZap);
        }

        if (hero.HeroClass == HeroClass.Mage) return actions;

        actions.Remove(AcEquip);
        actions.Remove(AcUnequip);

        return actions;
    }

    public override bool DoUnequip(Hero hero, bool collect, bool single)
    {
        OnDetach();
        return base.DoUnequip(hero, collect, single);
    }

    public override void Activate(Hero hero) => Charge(hero);

    public override void Execute(Hero hero, string action)
    {
        if (action == AcZap)
        {
            CurUser = hero;
            CurItem = this;
            GameScene.SelectCell(Zapper);
        }
        else
        {
            base.Execute(hero, action);
        }
    }

    protected abstract void OnZap(int cell);

    public override bool Collect(Bag container)
    {
        if (!base.Collect(container)) return false;

        if (container.Owner != null)
        {
            Charge(container.Owner);
        }

        return true;
    }

    public void Charge(Char owner)
    {
        if (CurCharger == null)
        {
            (CurCharger = new Charger(this)).AttachTo(owner);
        }
    }

    protected override void OnDetach() => StopCharging();

    private void StopCharging()
    {
        if (CurCharger == null) return;
        CurCharger.Detach();
        CurCharger = null;
    }

    public int Power()
    {
        var eLevel = EffectiveLevel();
        if (CurCharger == null) return eLevel;
        var power = CurCharger.Target.GetBuff<RingOfPower.Power>();
        return power == null ? eLevel : Math.Max(eLevel + power.Level, 0);
    }

    protected virtual bool IsKnown() => _handler.IsKnown(this);

    public virtual void SetKnown()
    {
        if (!IsKnown())
        {
            _handler.Know(this);
        }

        // TODO: Badges.validateAllWandsIdentified
    }

    public override Item Identify()
    {
        SetKnown();
        _curChargeKnown = true;
        base.Identify();

        return this;
    }

    public override string ToString()
    {
        var text = base.ToString();

        var status = Status();
        if (status != null)
        {
            text += " (" + status + ")";
        }

        if (IsBroken())
        {
            text = "broken " + text;
        }

        return text;
    }

    public override string Name() => IsKnown() ? NameValue : _wood + " wand";

    public override string Info()
    {
        var info = IsKnown() ? Desc() : TextUtils.Format(TxtWood, _wood);

        if (Dungeon.Hero.HeroClass != HeroClass.Mage) return info;

        info += "\n\n";
        if (LevelKnown)
        {
            var min = Min();
            info += TextUtils.Format(TxtDamage, min + (Max() - min) / 2);
        }
        else
        {
            info += TxtWeapon;
        }

        return info;
    }

    public override bool IsIdentified() => base.IsIdentified() && IsKnown() && _curChargeKnown;

    public override string Status()
    {
        if (LevelKnown)
        {
            return (_curChargeKnown ? CurCharges.ToString() : "?") + "/" + MaxCharges;
        }

        return null;
    }

    public override Item Upgrade()
    {
        base.Upgrade();

        UpdateLevel();
        CurCharges = Math.Min(CurCharges + 1, MaxCharges);
        UpdateQuickslot();

        return this;
    }

    public override Item Degrade()
    {
        base.Degrade();
        UpdateLevel();
        UpdateQuickslot();
        return this;
    }

    public override int MaxDurability(int lvl) => 6 * (lvl < 16 ? 16 - lvl : 1);

    protected void UpdateLevel()
    {
        MaxCharges = Math.Min(InitialCharges() + Level(), 9);
        CurCharges = Math.Min(CurCharges, MaxCharges);
    }

    protected virtual int InitialCharges() => 2;

    public override int Min()
    {
        var tier = 1 + EffectiveLevel() / 3;
        return tier;
    }

    public override int Max()
    {
        var level = EffectiveLevel();
        var tier = 1 + level / 3;
        return (tier * tier - tier + 10) / 2 + level;
    }

    protected virtual void Fx(int cell, Action callback)
    {
        GameScene.MagicMissile(MagicMissileKind.BlueLight, CurUser.Pos, cell, callback);
        Sample.Play(Assets.SndZap);
    }

    private void WandUsed()
    {
        CurCharges--;
        if (!IsIdentified() && --_usagesToKnow <= 0)
        {
            Identify();
            GLog.W(TxtIdentify, Name());
        }
        else
        {
            UpdateQuickslot();
        }

        Use();
        CurUser.SpendAndNext(TimeToZap);
    }

    public override Item Random()
    {
        if (!(Utils.Random.Float() < 0.5f)) return this;
        Upgrade();

        if (Utils.Random.Float() < 0.15f)
        {
            Upgrade();
        }

        return this;
    }

    public static bool AllKnown() => _handler.Known().Count == Kinds.Length;

    public override int Price() => ConsiderState(50);

    private const string UnfamiliarityTag = "unfamiliarity";
    private const string MaxChargesTag = "maxCharges";
    private const string CurChargesTag = "curCharges";
    private const string CurChargeKnownTag = "curChargeKnown";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);
        if ((_usagesToKnow = bundle.GetInt(UnfamiliarityTag)) == 0)
        {
            _usagesToKnow = UsagesToKnow;
        }

        MaxCharges = bundle.GetInt(MaxChargesTag);
        CurCharges = bundle.GetInt(CurChargesTag);
        _curChargeKnown = bundle.GetBoolean(CurChargeKnownTag);
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);
        bundle.Put(UnfamiliarityTag, _usagesToKnow);
        bundle.Put(MaxChargesTag, MaxCharges);
        bundle.Put(CurChargesTag, CurCharges);
        bundle.Put(CurChargeKnownTag, _curChargeKnown);
    }

    protected static readonly ICellListener Zapper = new ZapListener();

    private sealed class ZapListener : ICellListener
    {
        public void OnSelect(int? target)
        {
            if (target == null) return;

            if (target.Value == CurUser.Pos)
            {
                GLog.I(TxtSelfTarget);
                return;
            }

            var curWand = (Wand)CurItem;
            
            curWand.SetKnown();

            var cell = Ballistica.Cast(CurUser.Pos, target.Value, true, curWand.HitChars);
            CurUser.Sprite.Zap(cell);

            QuickSlot.Target(CurItem, Actor.FindChar(cell));

            if (curWand.CurCharges > 0)
            {
                CurUser.Busy();

                curWand.Fx(cell, () =>
                {
                    curWand.OnZap(cell);
                    curWand.WandUsed();
                });

                Invisibility.Dispel();
            }
            else
            {
                CurUser.SpendAndNext(TimeToZap);
                GLog.W(TxtFizzles);
                curWand.LevelKnown = true;
                curWand.UpdateQuickslot();
            }
        }

        public string Prompt() => "Choose direction to zap";
    }

    protected class Charger : Buff
    {
        private const float TimeToCharge = 40f;

        private readonly Wand _wand;

        public Charger(Wand wand)
        {
            _wand = wand;
        }

        public override bool AttachTo(Char target)
        {
            base.AttachTo(target);
            Delay();

            return true;
        }

        protected override bool Act()
        {
            if (_wand.CurCharges < _wand.MaxCharges)
            {
                _wand.CurCharges++;
                _wand.UpdateQuickslot();
            }

            Delay();
            return true;
        }

        protected void Delay()
        {
            var timeToCharge = ((Hero)Target).HeroClass == HeroClass.Mage
                ? TimeToCharge / (float)Math.Sqrt(1 + _wand.EffectiveLevel())
                : TimeToCharge;
            Spend(timeToCharge);
        }
    }
}