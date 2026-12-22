using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Actors.Mobs.Npcs;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Items.Keys;
using PixelDungeon.Core.Items.Potions;
using PixelDungeon.Core.Items.Rings;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Items.Wands;
using PixelDungeon.Core.Items.Weapon.Melee;
using PixelDungeon.Core.Items.Weapon.Missiles;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Features;
using PixelDungeon.Core.Plants;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Ui;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Actors.Hero;

public class Hero : Char
{
    private const string TxtLeave = "One does not simply leave Pixel Dungeon.";

    private const string TxtLevelUp = "level up!";

    private const string TxtNewLevel =
        "Welcome to level {0}! Now you are healthier and more focused. It's easier for you to hit enemies and dodge their attacks.";

    private const string TxtYouNowHave = "You now have {0}";

    private const string TxtSomethingElse = "There is something else here";
    private const string TxtLockedChest = "This chest is locked and you don't have matching key";
    private const string TxtLockedDoor = "You don't have a matching key";
    private const string TxtNoticedSomething = "You noticed something";

    private const string TxtWait = "...";
    private const string TxtSearch = "search";

    public const int StartingStr = 10;

    private const float TimeToRest = 1f;
    private const float TimeToSearch = 2f;

    public HeroClass HeroClass = HeroClass.Rogue;
    public HeroSubClass SubClass = HeroSubClass.None;

    private int _attackSkill = 10;
    private int _defenseSkill = 5;

    public bool Ready = false;

    public HeroAction CurAction = null;
    public HeroAction LastAction = null;

    private Char _enemy;

    // TODO: Armor.Glyph
    private Item _theKey;
    public MissileWeapon RangedWeapon = null;

    public bool RestoreHealth = false;

    public Belongings Belongings;

    public int STR;
    public bool Weakened = false;

    public float Awareness;

    public int Lvl = 1;
    public int Exp;

    private List<Mob> _visibleEnemies;

    public Hero()
    {
        Name = "you";

        HP = HT = 20;
        STR = StartingStr;
        Awareness = 0.1f;

        Belongings = new Belongings(this);

        _visibleEnemies = [];
    }

    public int Str()
    {
        return Weakened ? STR - 2 : STR;
    }

    private const string TagAttack = "attackSkill";
    private const string TagDefense = "defenseSkill";
    private const string TagStrength = "STR";
    private const string TagLevel = "lvl";
    private const string TagExperience = "exp";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);

        HeroClass = HeroClasses.RestoreInBundle(bundle);
        SubClass = HeroSubClasses.RestoreInBundle(bundle);

        _attackSkill = bundle.GetInt(TagAttack);
        _defenseSkill = bundle.GetInt(TagDefense);

        STR = bundle.GetInt(TagStrength);
        UpdateAwareness();

        Lvl = bundle.GetInt(TagLevel);
        Exp = bundle.GetInt(TagExperience);

        Belongings.RestoreFromBundle(bundle);
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);

        HeroClass.StoreInBundle(bundle);
        SubClass.StoreInBundle(bundle);

        bundle.Put(TagAttack, _attackSkill);
        bundle.Put(TagDefense, _defenseSkill);

        bundle.Put(TagStrength, STR);

        bundle.Put(TagLevel, Lvl);
        bundle.Put(TagExperience, Exp);

        Belongings.StoreInBundle(bundle);
    }

    // TODO: Preview reads level

    public string ClassName()
    {
        return SubClass == HeroSubClass.None ? HeroClass.Title() : SubClass.Title();
    }

    public void Live()
    {
        Buff.Affect<Regeneration>(this);
        Buff.Affect<Hunger>(this);
    }

    public int Tier() => Belongings.Armor?.Tier ?? 0; // belongings.armor == null ? 0 : belongings.armor.tier

    public bool Shoot(Char enemy, MissileWeapon wep)
    {
        RangedWeapon = wep;
        var result = Attack(enemy);
        RangedWeapon = null;

        return result;
    }

    public override int AttackSkill(Char target)
    {
        var bonus = GetBuffs<RingOfAccuracy.Accuracy>().Sum(buff => buff.Level);
        var accuracy = (bonus == 0) ? 1 : (float)Math.Pow(1.4, bonus);
        if (RangedWeapon != null && Level.Distance(Pos, target.Pos) == 1)
        {
            accuracy *= 0.5f;
        }

        var wep = RangedWeapon ?? Belongings.Weapon;
        if (wep != null)
        {
            return (int)(_attackSkill * accuracy * wep.AccuracyFactor(this));
        }

        return (int)(_attackSkill * accuracy);
    }

    public override int DefenseSkill(Char enemy)
    {
        var bonus = GetBuffs<RingOfEvasion.Evasion>().Sum(buff => buff.Level);
        var evasion = bonus == 0
            ? 1
            : (float)Math.Pow(1.2, bonus);

        if (Paralysed)
            evasion /= 2;

        var aEnc = Belongings.Armor != null
            ? Belongings.Armor.Str - Str()
            : 0;

        if (aEnc > 0)
            return (int)(_defenseSkill * evasion / Math.Pow(1.5, aEnc));

        if (HeroClass != HeroClass.Rogue)
            return (int)(_defenseSkill * evasion);

        if (CurAction != null && SubClass == HeroSubClass.Freerunner && !IsStarving())
            evasion *= 2;

        return (int)((_defenseSkill - aEnc) * evasion);
    }

    public override int Dr()
    {
        var dr = Belongings.Armor != null
            ? Math.Max(Belongings.Armor.Dr(), 0)
            : 0;
        var barkskin = GetBuff<Barkskin>();
        if (barkskin != null)
        {
            dr += barkskin.Level();
        }

        return dr;
    }

    public override int DamageRoll()
    {
        var wep = RangedWeapon ?? Belongings.Weapon;
        int dmg;
        if (wep != null)
        {
            dmg = wep.DamageRoll(this);
        }
        else
        {
            dmg = Str() > 10 ? Random.IntRange(1, Str() - 9) : 1;
        }

        return GetBuff<Fury>() != null
            ? (int)(dmg * 1.5f)
            : dmg;
    }

    public override float Speed()
    {
        var aEnc = Belongings.Armor != null
            ? Belongings.Armor.Str - Str()
            : 0;
        if (aEnc > 0)
        {
            return (float)(base.Speed() * Math.Pow(1.3, -aEnc));
        }
        else
        {
            var speed = base.Speed();
            return Sprite.Sprint(SubClass == HeroSubClass.Freerunner && !IsStarving())
                ? 1.6f * speed
                : speed;
        }
    }

    public float AttackDelay()
    {
        var wep = RangedWeapon ?? Belongings.Weapon;
        return wep?.SpeedFactor(this) ?? 1f;
    }

    public override void Spend(float time)
    {
        var hasteLevel = GetBuffs<RingOfHaste.Haste>().Sum(buff => buff.Level);
        base.Spend(hasteLevel == 0 ? time : (float)(time * Math.Pow(1.1, -hasteLevel)));
    }

    public void SpendAndNext(float time)
    {
        Busy();
        Spend(time);
        Next();
    }

    protected override bool Act()
    {
        base.Act();

        if (Paralysed)
        {
            CurAction = null;

            SpendAndNext(Tick);
            return false;
        }

        CheckVisibleMobs();
        AttackIndicator.UpdateState();

        if (CurAction == null)
        {
            if (RestoreHealth)
            {
                if (IsStarving() || HP >= HT)
                {
                    RestoreHealth = false;
                }
                else
                {
                    Spend(TimeToRest);
                    Next();
                    return false;
                }
            }

            MakeReady();
            return false;
        }

        RestoreHealth = false;
        Ready = false;

        return CurAction switch
        {
            HeroAction.Move move => ActMove(move),
            HeroAction.Interact interact => ActInteract(interact),
            HeroAction.Buy buy => ActBuy(buy),
            HeroAction.PickUp pickUp => ActPickUp(pickUp),
            HeroAction.OpenChest openChest => ActOpenChest(openChest),
            HeroAction.Unlock unlock => ActUnlock(unlock),
            HeroAction.Descend descend => ActDescend(descend),
            HeroAction.Ascend ascend => ActAscend(ascend),
            HeroAction.Attack attack => ActAttack(attack),
            HeroAction.Cook cook => ActCook(cook),
            _ => false
        };
    }

    public void Busy()
    {
        Ready = false;
    }

    private void MakeReady()
    {
        Sprite.Idle();
        CurAction = null;
        Ready = true;

        GameScene.Ready();
    }

    public void Interrupt()
    {
        if (IsAlive() && CurAction != null && CurAction.Dst != Pos)
        {
            LastAction = CurAction;
        }

        CurAction = null;
    }

    public void Resume()
    {
        CurAction = LastAction;
        LastAction = null;
        Act();
    }

    private bool ActMove(HeroAction.Move action)
    {
        if (GetCloser(action.Dst))
        {
            return true;
        }

        if (Dungeon.Level.Map[Pos] == Terrain.Sign)
        {
            Sign.Read(Pos);
        }

        MakeReady();
        return false;
    }

    private bool ActInteract(HeroAction.Interact action)
    {
        var npc = action.Npc;

        if (Level.Adjacent(Pos, npc.Pos))
        {
            MakeReady();
            Sprite.TurnTo(Pos, npc.Pos);
            npc.Interact();
            return false;
        }
        else
        {
            if (Level.FieldOfView[npc.Pos] && GetCloser(npc.Pos))
            {
                return true;
            }
            else
            {
                MakeReady();
                return false;
            }
        }
    }

    private bool ActBuy(HeroAction.Buy action)
    {
        // TODO: at the heap show WndTradeItem for a ForSale heap
        MakeReady();
        return false;
    }


    private bool ActCook(HeroAction.Cook action)
    {
        var dst = action.Dst;
        if (Dungeon.Visible[dst])
        {
            MakeReady();
            AlchemyPot.Operate(this, dst);
            return false;
        }

        if (GetCloser(dst))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActPickUp(HeroAction.PickUp action)
    {
        var dst = action.Dst;
        if (Pos == dst)
        {
            var heap = Dungeon.Level.Heaps.GetValueOrDefault(Pos);
            if (heap != null)
            {
                var item = heap.PickUp();
                if (item.DoPickUp(this))
                {
                    if (item is Dewdrop)
                    {
                        // do nothing
                    }
                    else
                    {
                        var important = (item is ScrollOfUpgrade or ScrollOfEnchantment && ((Scroll)item).IsKnown())
                                        || (item is PotionOfStrength or PotionOfMight && ((Potion)item).IsKnown());
                        if (important)
                        {
                            GLog.P(TxtYouNowHave, item.Name());
                        }
                        else
                        {
                            GLog.I(TxtYouNowHave, item.Name());
                        }
                    }

                    if (!heap.IsEmpty())
                    {
                        GLog.I(TxtSomethingElse);
                    }

                    CurAction = null;
                }
                else
                {
                    Dungeon.Level.Drop(item, Pos).Sprite.Drop();
                    MakeReady();
                }
            }
            else
            {
                MakeReady();
            }

            return false;
        }

        if (GetCloser(dst))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActOpenChest(HeroAction.OpenChest action)
    {
        var dst = action.Dst;
        if (Level.Adjacent(Pos, dst) || Pos == dst)
        {
            var heap = Dungeon.Level.Heaps.GetValueOrDefault(dst);
            if (heap != null && heap.Type != HeapType.Heap && heap.Type != HeapType.ForSale)
            {
                _theKey = null;

                if (heap.Type is HeapType.LockedChest or HeapType.CrystalChest)
                {
                    _theKey = Belongings.GetKey<GoldenKey>(Dungeon.Depth);

                    if (_theKey == null)
                    {
                        GLog.W(TxtLockedChest);
                        MakeReady();
                        return false;
                    }
                }

                switch (heap.Type)
                {
                    case HeapType.Tomb:
                        Sample.Play(Assets.SndTomb);
                        GameScene.Shake(1, 0.5f);
                        break;
                    case HeapType.Skeleton:
                        break;
                    case HeapType.Heap:
                    case HeapType.ForSale:
                    case HeapType.Chest:
                    case HeapType.LockedChest:
                    case HeapType.CrystalChest:
                    case HeapType.Mimic:
                    case HeapType.Hidden:
                    default:
                        Sample.Play(Assets.SndUnlock);
                        break;
                }

                Spend(Key.TimeToUnlock);
                Sprite.Operate(dst);
            }
            else
            {
                MakeReady();
            }

            return false;
        }

        if (GetCloser(dst))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActUnlock(HeroAction.Unlock action)
    {
        var doorCell = action.Dst;
        if (Level.Adjacent(Pos, doorCell))
        {
            _theKey = null;
            var door = Dungeon.Level.Map[doorCell];

            _theKey = door switch
            {
                Terrain.LockedDoor => Belongings.GetKey<IronKey>(Dungeon.Depth),
                Terrain.LockedExit => Belongings.GetKey<SkeletonKey>(Dungeon.Depth),
                _ => _theKey
            };

            if (_theKey != null)
            {
                Spend(Key.TimeToUnlock);
                Sprite.Operate(doorCell);

                Sample.Play(Assets.SndUnlock);
            }
            else
            {
                GLog.W(TxtLockedDoor);
                MakeReady();
            }

            return false;
        }

        if (GetCloser(doorCell))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActDescend(HeroAction.Descend action)
    {
        var stairs = action.Dst;
        if (Pos == stairs && Pos == Dungeon.Level.Exit)
        {
            CurAction = null;

            var hunger = GetBuff<Hunger>();
            if (hunger != null && !hunger.IsStarving())
            {
                hunger.Satisfy(-Hunger.Starving / 10);
            }

            Interlevel.Mode = InterlevelMode.Descend;
            GameScene.SwitchLevel(InterlevelMode.Descend);

            return false;
        }

        if (GetCloser(stairs))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActAscend(HeroAction.Ascend action)
    {
        var stairs = action.Dst;
        if (Pos == stairs && Pos == Dungeon.Level.Entrance)
        {
            if (Dungeon.Depth == 1)
            {
                // TODO: with amulet in belongings, win the game, delete the game, surface scene
                GameScene.Show(WindowRequest.Message(TxtLeave));
                MakeReady();
            }
            else
            {
                CurAction = null;

                var hunger = GetBuff<Hunger>();
                if (hunger != null && !hunger.IsStarving())
                {
                    hunger.Satisfy(-Hunger.Starving / 10);
                }

                Interlevel.Mode = InterlevelMode.Ascend;
                GameScene.SwitchLevel(InterlevelMode.Ascend);
            }

            return false;
        }

        if (GetCloser(stairs))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    private bool ActAttack(HeroAction.Attack action)
    {
        _enemy = action.Target;

        if (Level.Adjacent(Pos, _enemy.Pos) && _enemy.IsAlive() && !IsCharmedBy(_enemy))
        {
            Spend(AttackDelay());
            Sprite.Attack(_enemy.Pos);

            // false holds the scheduler until the view calls OnAttackComplete
            return false;
        }

        if (Level.FieldOfView[_enemy.Pos] && GetCloser(_enemy.Pos))
        {
            return true;
        }

        MakeReady();
        return false;
    }

    public void Rest(bool tillHealthy)
    {
        SpendAndNext(TimeToRest);
        if (!tillHealthy)
        {
            Sprite.ShowStatus(StatusColor.Default, TxtWait);
        }

        RestoreHealth = tillHealthy;
    }

    public override int AttackProc(Char enemy, int damage)
    {
        var wep = RangedWeapon ?? Belongings.Weapon;
        if (wep == null) return damage;
        wep.Proc(this, enemy, damage);

        switch (SubClass)
        {
            case HeroSubClass.Gladiator:
                if (wep is MeleeWeapon)
                {
                    damage += Buff.Affect<Combo>(this).Hit(enemy, damage);
                }

                break;
            case HeroSubClass.Battlemage:
                if (wep is Wand)
                {
                    var wand = (Wand)wep;
                    if (wand.CurCharges >= wand.MaxCharges)
                    {
                        wand.Use();
                    }
                    else if (damage > 0)
                    {
                        wand.CurCharges++;
                        wand.UpdateQuickslot();

                        ScrollOfRecharging.Charge(this);
                    }

                    damage += wand.CurCharges;
                }

                goto case HeroSubClass.Sniper;
            case HeroSubClass.Sniper:
                if (RangedWeapon != null)
                {
                    Buff.Prolong<SnipersMark>(this, AttackDelay() * 1.1f).Object = enemy.Id();
                }

                break;

            default:
                break;
        }

        return damage;
    }

    public override int DefenseProc(Char enemy, int damage)
    {
        var thorns = GetBuff<RingOfThorns.Thorns>();
        if (thorns != null)
        {
            var dmg = Random.IntRange(0, damage);
            if (dmg > 0)
            {
                enemy.Damage(dmg, thorns);
            }
        }

        var armor = GetBuff<Earthroot.Armor>();
        if (armor != null)
        {
            damage = armor.Absorb(damage);
        }

        if (Belongings.Armor != null)
        {
            damage = Belongings.Armor.Proc(enemy, this, damage);
        }

        return damage;
    }

    public override void Damage(int dmg, object src)
    {
        RestoreHealth = false;
        base.Damage(dmg, src);

        if (SubClass == HeroSubClass.Berserker && 0 < HP && HP <= HT * Fury.Level)
        {
            Buff.Affect<Fury>(this);
        }
    }

    private void CheckVisibleMobs()
    {
        var visible = new List<Mob>();
        var newMob = false;

        foreach (var mob in Dungeon.Level.Mobs.Where(mob => Level.FieldOfView[mob.Pos] && mob.Hostile))
        {
            visible.Add(mob);
            if (!_visibleEnemies.Contains(mob))
            {
                newMob = true;
            }
        }

        if (newMob)
        {
            Interrupt();
            RestoreHealth = false;
        }

        _visibleEnemies = visible;
    }

    public int VisibleEnemies() => _visibleEnemies.Count;

    public Mob VisibleEnemy(int index) => _visibleEnemies[index % _visibleEnemies.Count];

    private bool GetCloser(int target)
    {
        if (Rooted)
        {
            GameScene.Shake(1, 1f);
            return false;
        }

        var step = -1;
        if (Level.Adjacent(Pos, target))
        {
            if (FindChar(target) == null)
            {
                if (Level.Pit[target] && !Flying && !Chasm.JumpConfirmed)
                {
                    Chasm.HeroJump(this);
                    Interrupt();
                    return false;
                }

                if (Level.Passable[target] || Level.Avoid[target])
                {
                    step = target;
                }
            }
        }
        else
        {
            const int len = Level.Length;
            var p = Level.Passable;
            var v = Dungeon.Level.Visited;
            var m = Dungeon.Level.Mapped;
            var passable = new bool[len];
            for (var i = 0; i < len; i++)
            {
                passable[i] = p[i] && (v[i] || m[i]);
            }

            step = Dungeon.FindPath(this, Pos, target, passable, Level.FieldOfView);
        }

        if (step == -1) return false;

        var oldPos = Pos;
        Move(step);
        Sprite.Move(oldPos, Pos);
        Spend(1 / Speed());
        return true;
    }

    public bool Handle(int cell)
    {
        if (cell == -1)
        {
            return false;
        }

        Char ch;
        Heap heap;

        if (Dungeon.Level.Map[cell] == Terrain.Alchemy && cell != Pos)
        {
            CurAction = new HeroAction.Cook(cell);
        }
        else
            switch (Level.FieldOfView[cell])
            {
                case true when (ch = FindChar(cell)) is Mob:
                {
                    if (ch is Npc npc)
                    {
                        CurAction = new HeroAction.Interact(npc);
                    }
                    else
                    {
                        CurAction = new HeroAction.Attack(ch);
                    }

                    break;
                }
                case true when
                    (heap = Dungeon.Level.Heaps.GetValueOrDefault(cell)) != null &&
                    heap.Type != HeapType.Hidden:
                    CurAction = heap.Type switch
                    {
                        HeapType.Heap => new HeroAction.PickUp(cell),
                        HeapType.ForSale => heap.Size() == 1 && heap.Peek().Price() > 0
                            ? new HeroAction.Buy(cell)
                            : new HeroAction.PickUp(cell),
                        _ => new HeroAction.OpenChest(cell)
                    };
                    break;
                default:
                {
                    if (Dungeon.Level.Map[cell] == Terrain.LockedDoor ||
                        Dungeon.Level.Map[cell] == Terrain.LockedExit)
                    {
                        CurAction = new HeroAction.Unlock(cell);
                    }
                    else if (cell == Dungeon.Level.Exit)
                    {
                        CurAction = new HeroAction.Descend(cell);
                    }
                    else if (cell == Dungeon.Level.Entrance)
                    {
                        CurAction = new HeroAction.Ascend(cell);
                    }
                    else
                    {
                        CurAction = new HeroAction.Move(cell);
                        LastAction = null;
                    }

                    break;
                }
            }

        return Act();
    }

    public void EarnExp(int exp)
    {
        Exp += exp;

        var levelUp = false;
        while (Exp >= MaxExp())
        {
            Exp -= MaxExp();
            Lvl++;

            HT += 5;
            HP += 5;
            _attackSkill++;
            _defenseSkill++;

            if (Lvl < 10)
            {
                UpdateAwareness();
            }

            levelUp = true;
        }

        if (levelUp)
        {
            GLog.P(TxtNewLevel, Lvl);
            Sprite.ShowStatus(StatusColor.Positive, TxtLevelUp);
            Sample.Play(Assets.SndLevelUp);

            // TODO: Badges.ValidateLevelReached()
        }

        if (SubClass == HeroSubClass.Warlock)
        {
            var value = Math.Min(HT - HP, 1 + (Dungeon.Depth - 1) / 5);
            if (value > 0)
            {
                HP += value;
                Sprite.Burst(0xFF33FF33, 1);
            }

            // unchecked, as in the Java, a hero without a Hunger (never Live()d) would throw here
            ((Hunger)GetBuff<Hunger>()).Satisfy(10);
        }
    }

    public int MaxExp() => 5 + Lvl * 5;

    internal void UpdateAwareness() => Awareness =
        (float)(1 - Math.Pow(HeroClass == HeroClass.Rogue ? 0.85 : 0.9, (1 + Math.Min(Lvl, 9)) * 0.5));


    public bool IsStarving()
    {
        var hunger = GetBuff<Hunger>();
        return hunger != null && hunger.IsStarving();
    }

    public override void Add(Buff buff)
    {
        base.Add(buff);

        if (buff is Burning)
        {
            GLog.W("You catch fire!");
            Interrupt();
        }
        else if (buff is Paralysis)
        {
            GLog.W("You are paralysed!");
            Interrupt();
        }
        else if (buff is Poison)
        {
            GLog.W("You are poisoned!");
            Interrupt();
        }
        else if (buff is Roots)
        {
            GLog.W("You can't move!");
        }
        else if (buff is Weakness)
        {
            GLog.W("You feel weakened!");
        }
        else if (buff is Blindness)
        {
            GLog.W("You are blinded!");
        }
        else if (buff is Fury)
        {
            GLog.W("You become furious!");
            Sprite.ShowStatus(StatusColor.Positive, "furious");
        }
        else if (buff is Charm)
        {
            GLog.W("You are charmed!");
        }
        else if (buff is Cripple)
        {
            GLog.W("You are crippled!");
        }
        else if (buff is Bleeding)
        {
            GLog.W("You are bleeding!");
        }
        else if (buff is Vertigo)
        {
            GLog.W("Everything is spinning around you!");
            Interrupt();
        }

        // TODO: Ooze, Weakness warnings and interrupts
        // TODO: BuffIndicator.RefreshHero()
    }

    public override void Remove(Buff buff)
    {
        base.Remove(buff);

        // TODO: light sprite state removal, BuffIndicator.RefreshHero()
    }

    public override int Stealth() => base.Stealth() +
                                     GetBuffs<RingOfShadows.Shadows>().Sum(buff => buff.Level);

    public override void Die(object cause)
    {
        CurAction = null;

        DewVial.AutoDrink(this);
        if (IsAlive())
        {
            Sprite.Burst(0xFFFFFF66, 8);
            return;
        }

        FixTime();
        base.Die(cause);

        // TODO: an Ankh in the belongings shows WndResurrect instead of ReallyDie
        ReallyDie(cause);
    }

    public static void ReallyDie(object cause)
    {
        var length = Level.Length;
        var map = Dungeon.Level.Map;
        var visited = Dungeon.Level.Visited;
        var discoverable = Level.Discoverable;

        for (var i = 0; i < length; i++)
        {
            var terr = map[i];

            if (!discoverable[i]) continue;

            visited[i] = true;

            if ((Terrain.Flags[terr] & Terrain.Secret) == 0) continue;

            Level.Set(i, Terrain.Discover(terr));
            GameScene.UpdateMap(i);
        }

        // TODO: Bones.Leave()

        Dungeon.Observe();

        Dungeon.Hero.Belongings.Identify();

        var pos = Dungeon.Hero.Pos;

        // collections.shuffle in java which does not use the game's RNG
        // Random.Shuffle does, so seeding controls the scatter
        var shuffled = Level.Neighbours8
            .Select(ofs => pos + ofs)
            .Where(cell =>
                (Level.Passable[cell] || Level.Avoid[cell]) &&
                Dungeon.Level.Heaps.GetValueOrDefault(cell) == null)
            .ToArray();
        Random.Shuffle(shuffled);

        var items = new List<Item>(Dungeon.Hero.Belongings.Backpack.Items);
        foreach (var cell in shuffled)
        {
            if (items.Count == 0)
            {
                break;
            }

            var item = Random.Element(items);
            Dungeon.Level.Drop(item, cell).Sprite.Drop(pos);
            items.Remove(item);
        }

        GameScene.GameOver();

        if (cause is IDoom doom)
        {
            doom.OnDeath();
        }

        // TODO: Dungeon.DeleteGame(HeroClass, True)
    }

    public override void Move(int step)
    {
        base.Move(step);

        if (Flying) return;

        if (Level.Water[Pos])
        {
            Sample.Play(Assets.SndWater, Random.Float(0.8f, 1.25f));
        }
        else
        {
            Sample.Play(Assets.SndStep);
        }

        Dungeon.Level.Press(Pos, this);
    }

    public override void OnMotionComplete()
    {
        Dungeon.Observe();
        Search(false);

        base.OnMotionComplete();
    }

    public override void OnAttackComplete()
    {
        AttackIndicator.Target(_enemy);

        Attack(_enemy);

        CurAction = null;

        Invisibility.Dispel();

        base.OnAttackComplete();
    }

    public override void OnOperateComplete()
    {
        switch (CurAction)
        {
            case HeroAction.Unlock unlock:
            {
                if (_theKey != null)
                {
                    _theKey.Detach(Belongings.Backpack);
                    _theKey = null;
                }

                var doorCell = unlock.Dst;
                var door = Dungeon.Level.Map[doorCell];

                Level.Set(doorCell, door == Terrain.LockedDoor ? Terrain.Door : Terrain.UnlockedExit);
                GameScene.UpdateMap(doorCell);
                break;
            }
            case HeroAction.OpenChest openChest:
            {
                if (_theKey != null)
                {
                    _theKey.Detach(Belongings.Backpack);
                    _theKey = null;
                }

                var heap = Dungeon.Level.Heaps[openChest.Dst];
                if (heap.Type == HeapType.Skeleton)
                {
                    Sample.Play(Assets.SndBones);
                }

                heap.Open(this);
                break;
            }
        }

        CurAction = null;

        base.OnOperateComplete();
    }

    public bool Search(bool intentional)
    {
        var somethingFound = false;

        var positive = 0;
        var negative = 0;
        foreach (var bonus in GetBuffs<RingOfDetection.Detection>().Select(buff => buff.Level))
        {
            if (bonus > positive)
            {
                positive = bonus;
            }
            else if (bonus < 0)
            {
                negative += bonus;
            }
        }

        var distance = 1 + positive + negative;

        var level = intentional
            ? 2 * Awareness - Awareness * Awareness
            : Awareness;
        if (distance <= 0)
        {
            level /= 2 - distance;
            distance = 1;
        }

        var cx = Pos % Level.Width;
        var cy = Pos / Level.Width;

        var ax = cx - distance;
        if (ax < 0)
        {
            ax = 0;
        }

        var bx = cx + distance;
        if (bx >= Level.Width)
        {
            bx = Level.Width - 1;
        }

        var ay = cy - distance;
        if (ay < 0)
        {
            ay = 0;
        }

        var by = cy + distance;
        if (by >= Level.Height)
        {
            by = Level.Height - 1;
        }

        for (var y = ay; y <= by; y++)
        {
            for (int x = ax, p = ax + y * Level.Width; x <= bx; x++, p++)
            {
                if (Dungeon.Visible[p])
                {
                    if (intentional)
                    {
                        GameScene.Effect(EffectKind.CheckedCell, p);
                    }

                    if (Level.Secret[p] && (intentional || Random.Float() < level))
                    {
                        var oldValue = Dungeon.Level.Map[p];

                        GameScene.DiscoverTile(p, oldValue);
                        Level.Set(p, Terrain.Discover(oldValue));
                        GameScene.UpdateMap(p);

                        ScrollOfMagicMapping.Discover(p);

                        somethingFound = true;
                    }

                    if (intentional)
                    {
                        // TODO: a hidden heap at p is opened
                    }
                }
            }
        }

        if (intentional)
        {
            Sprite.ShowStatus(StatusColor.Default, TxtSearch);
            Sprite.Operate(Pos);
            if (somethingFound)
            {
                SpendAndNext(Random.Float() < level ? TimeToSearch : TimeToSearch * 2);
            }
            else
            {
                SpendAndNext(TimeToSearch);
            }
        }

        if (somethingFound)
        {
            GLog.W(TxtNoticedSomething);
            Sample.Play(Assets.SndSecret);
            Interrupt();
        }

        return somethingFound;
    }

    public void Resurrect(int resetLevel)
    {
        HP = HT;
        Dungeon.Gold = 0;
        Exp = 0;

        Belongings.Resurrect(resetLevel);

        Live();
    }

    public override HashSet<Type> Resistances()
    {
        var r = GetBuff<RingOfElements.Resistance>();
        return r == null ? base.Resistances() : r.Resistances();
    }

    public override HashSet<Type> Immunities()
    {
        var buff = GetBuff<GasesImmunity>();
        return buff == null ? base.Immunities() : GasesImmunity.Immunities;
    }

    public interface IDoom
    {
        void OnDeath();
    }
}