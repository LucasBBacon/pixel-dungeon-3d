using PixelDungeon.Core.Actors.Buffs;
using PixelDungeon.Core.Actors.Mobs;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Levels.Features;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Actors;

public abstract class Char : Actor
{
    protected const string TxtHit = "{0} hit {1}";
    protected const string TxtKill = "{0} killed you...";
    protected const string TxtDefeat = "{0} defeated {1}";

    private const string TxtYouMissed = "{0} {1} your attack";
    private const string TxtSmbMissed = "{0} {1} {2}'s attack";

    private const string TxtOutOfParalysis = "The pain snapped {0} out of paralysis";

    public int Pos = 0;

    public ICharView Sprite = NullCharView.Instance;

    public string Name = "mob";

    public int HP;
    public int HT;

    protected float BaseSpeed = 1;

    public bool Paralysed = false;
    public bool Rooted = false;
    public bool Flying = false;
    public int Invisible = 0;

    public int ViewDistance = 8;

    private readonly HashSet<Buff> _buffs = [];

    protected override bool Act()
    {
        Dungeon.Level.UpdateFieldOfView(this);
        return false;
    }

    private const string TagPos = "pos";
    private const string TagHp = "HP";
    private const string TagHt = "HT";
    private const string TagBuffs = "buffs";

    public override void RestoreFromBundle(Bundle bundle)
    {
        base.RestoreFromBundle(bundle);

        Pos = bundle.GetInt(TagPos);
        HP = bundle.GetInt(TagHp);
        HT = bundle.GetInt(TagHt);

        foreach (var b in bundle.GetCollection(TagBuffs))
        {
            ((Buff)b)?.AttachTo(this);
        }
    }

    public override void StoreInBundle(Bundle bundle)
    {
        base.StoreInBundle(bundle);

        bundle.Put(TagPos, Pos);
        bundle.Put(TagHp, HP);
        bundle.Put(TagHt, HT);
        bundle.Put(TagBuffs, _buffs);
    }

    public virtual bool Attack(Char enemy)
    {
        var visibleFight = Dungeon.Visible[Pos] || Dungeon.Visible[enemy.Pos];

        if (Hit(this, enemy, false))
        {
            if (visibleFight)
            {
                GLog.I(TxtHit, Name, enemy.Name);
            }

            var dr = this is Hero.Hero { RangedWeapon: not null, SubClass: Hero.HeroSubClass.Sniper }
                ? 0
                : Random.IntRange(0, enemy.Dr());
            var dmg = DamageRoll();
            var effectiveDamage = Math.Max(dmg - dr, 0);

            effectiveDamage = AttackProc(enemy, effectiveDamage);
            effectiveDamage = enemy.DefenseProc(this, effectiveDamage);
            enemy.Damage(effectiveDamage, this);

            if (visibleFight)
            {
                Sample.Play(Assets.SndHit, Random.Float(0.8f, 1.25f));
            }

            if (enemy == Dungeon.Hero)
            {
                Dungeon.Hero.Interrupt();
                if (effectiveDamage > enemy.HT / 4)
                {
                    GameScene.Shake(GameMath.Gate(1,
                        effectiveDamage / (enemy.HT / 4),
                        5), 0.3f);
                }
            }

            enemy.Sprite.BloodBurst(effectiveDamage);
            enemy.Sprite.Flash();

            if (enemy.IsAlive() || !visibleFight) return true;
            if (enemy == Dungeon.Hero)
            {
                Dungeon.Fail(Bestiary.IsBoss(this)
                    ? TextUtils.Format(ResultDescriptions.Boss, Name, Dungeon.Depth)
                    : TextUtils.Format(ResultDescriptions.Mob, TextUtils.Indefinite(Name), Dungeon.Depth));

                GLog.N(TxtKill, Name);
            }
            else
            {
                GLog.I(TxtDefeat, Name, enemy.Name);
            }

            return true;
        }

        if (!visibleFight) return false;
        var defense = enemy.DefenseVerb();
        enemy.Sprite.ShowStatus(StatusColor.Neutral, defense);
        if (this == Dungeon.Hero)
        {
            GLog.I(TxtYouMissed, enemy.Name, defense);
        }
        else
        {
            GLog.I(TxtSmbMissed, enemy.Name, defense, Name);
        }

        Sample.Play(Assets.SndMiss);

        return false;
    }

    public static bool Hit(Char attacker, Char defender, bool magic)
    {
        var acuRoll = Random.Float(attacker.AttackSkill(defender));
        var defRoll = Random.Float(defender.DefenseSkill(attacker));
        return (magic ? acuRoll * 2 : acuRoll) >= defRoll;
    }

    public virtual int AttackSkill(Char target) => 0;

    public virtual int DefenseSkill(Char enemy) => 0;

    public virtual string DefenseVerb() => "dodged";

    public virtual int Dr() => 0;

    public virtual int DamageRoll() => 1;

    public virtual int AttackProc(Char enemy, int damage) => damage;

    public virtual int DefenseProc(Char enemy, int damage) => damage;

    public virtual float Speed() => GetBuff<Cripple>() == null ? BaseSpeed : BaseSpeed * 0.5f;

    public virtual void Damage(int dmg, object src)
    {
        if (HP <= 0)
        {
            return;
        }

        Buff.Detach<Frost>(this);

        var srcClass = src.GetType();
        if (Immunities().Contains(srcClass))
        {
            dmg = 0;
        }
        else if (Resistances().Contains(srcClass))
        {
            dmg = Random.IntRange(0, dmg);
        }

        if (GetBuff<Paralysis>() != null)
        {
            if (Random.Int(dmg) >= Random.Int(HP))
            {
                Buff.Detach<Paralysis>(this);
                if (Dungeon.Visible[Pos])
                {
                    GLog.I(TxtOutOfParalysis, Name);
                }
            }
        }

        HP -= dmg;
        if (dmg > 0 || src is Char)
        {
            Sprite.ShowStatus(HP > HT / 2
                    ? StatusColor.Warning
                    : StatusColor.Negative,
                dmg.ToString());
        }

        if (HP <= 0)
        {
            Die(src);
        }
    }

    public virtual void Destroy()
    {
        HP = 0;
        Actor.Remove(this);
        FreeCell(Pos);
    }

    public virtual void Die(object src)
    {
        Destroy();
        Sprite.Die();
    }

    public bool IsAlive() => HP > 0;

    public override void Spend(float time)
    {
        var timeScale = 1f;
        if (GetBuff<Slow>() != null)
        {
            timeScale *= 0.5f;
        }

        base.Spend(time / timeScale);
    }

    public HashSet<Buff> Buffs() => _buffs;

    public HashSet<T> GetBuffs<T>() where T : Buff
    {
        var filtered = new HashSet<T>();
        foreach (var buff in _buffs)
        {
            if (buff is T t)
            {
                filtered.Add(t);
            }
        }

        return filtered;
    }

    public T GetBuff<T>() where T : Buff
    {
        foreach (var buff in _buffs)
        {
            if (buff is T t)
            {
                return t;
            }
        }

        return null;
    }

    public bool IsCharmedBy(Char ch)
    {
        var chId = ch.Id();
        foreach (var b in _buffs)
        {
            if (b is Charm c && c.Object == chId)
            {
                return true;
            }
        }

        return false;
    }

    public virtual void Add(Buff buff)
    {
        _buffs.Add(buff);
        Actor.Add(buff);

        if (buff is Poison)
        {
            Sprite.Burst(0xFF8844FF,
                5); // CellEmitter.center(pos).burst(PoisonParticle.SPLASH, 5); the particles start 0x8844FF
            Sprite.ShowStatus(StatusColor.Negative, "poisoned");
        }
        else if (buff is Amok)
        {
            Sprite.ShowStatus(StatusColor.Negative, "amok");
        }
        else if (buff is Slow)
        {
            Sprite.ShowStatus(StatusColor.Negative, "slowed");
        }
        else if (buff is MindVision)
        {
            Sprite.ShowStatus(StatusColor.Positive, "mind");
            Sprite.ShowStatus(StatusColor.Positive, "vision");
        }
        else if (buff is Paralysis)
        {
            Sprite.ShowStatus(StatusColor.Negative, "paralysed");
        }
        else if (buff is Terror)
        {
            Sprite.ShowStatus(StatusColor.Negative, "frightened");
        }
        else if (buff is Roots)
        {
            Sprite.ShowStatus(StatusColor.Negative, "rooted");
        }
        else if (buff is Bleeding)
        {
            Sprite.ShowStatus(StatusColor.Negative, "bleeding");
        }
        else if (buff is Vertigo)
        {
            Sprite.ShowStatus(StatusColor.Negative, "dizzy");
        }
        else if (buff is Cripple)
        {
            Sprite.ShowStatus(StatusColor.Negative, "crippled");
        }
        else if (buff is Sleep)
        {
            Sprite.Idle();
        }
        else if (buff is Burning)
        {
            Sprite.Add(CharState.Burning);
        }
        else if (buff is Levitation)
        {
            Sprite.Add(CharState.Levitating);
        }
        else if (buff is Frost)
        {
            Sprite.Add(CharState.Frozen);
        }
        else if (buff is Invisibility)
        {
            // TODO: Shadows buff, itself invisibility, adds state without text
            Sprite.ShowStatus(StatusColor.Positive, "invisible");
            Sprite.Add(CharState.Invisible);
        }

        // TODO: Vertigo
    }

    public virtual void Remove(Buff buff)
    {
        _buffs.Remove(buff);
        Actor.Remove(buff);

        switch (buff)
        {
            case Burning:
                Sprite.Remove(CharState.Burning);
                break;
            case Levitation:
                Sprite.Remove(CharState.Levitating);
                break;
            case Invisibility when Invisible <= 0:
                Sprite.Remove(CharState.Invisible);
                break;
            // Paralysis removes CharSprite.State.PARALYSED in the Java; the port draws no paralysed state (see Add).
            case Frost:
                Sprite.Remove(CharState.Frozen);
                break;
        }
    }

    public void Remove<T>() where T : Buff
    {
        foreach (var buff in GetBuffs<T>())
        {
            Remove(buff);
        }
    }

    protected override void OnRemove()
    {
        foreach (var buff in _buffs.ToArray())
        {
            buff.Detach();
        }
    }

    public void UpdateSpriteState()
    {
        foreach (var buff in _buffs)
        {
            if (buff is Burning)
            {
                Sprite.Add(CharState.Burning);
            }
            else if (buff is Levitation)
            {
                Sprite.Add(CharState.Levitating);
            }
            else if (buff is Invisibility)
            {
                Sprite.Add(CharState.Invisible);
            }
            // Paralysis re-adds CharSprite.State.PARALYSED in the Java; the port draws no paralysed state (see Add).
            else if (buff is Frost)
            {
                Sprite.Add(CharState.Frozen);
            }
            // TODO: a Light buff re-adds CharState.Illuminated
        }
    }

    public virtual int Stealth() => 0;

    public virtual void Move(int step)
    {
        if (Level.Adjacent(step, Pos) && GetBuff<Vertigo>() != null)
        {
            step = Pos + Level.Neighbours8[Random.Int(8)];
            if (!(Level.Passable[step] || Level.Avoid[step]) || FindChar(step) != null)
            {
                return;
            }
        }

        if (Dungeon.Level.Map[Pos] == Terrain.OpenDoor)
        {
            Door.Leave(Pos);
        }

        Pos = step;

        if (Flying && Dungeon.Level.Map[Pos] == Terrain.Door)
        {
            Door.Enter(Pos);
        }

        if (this != Dungeon.Hero)
        {
            Sprite.Visible = Dungeon.Visible[Pos];
        }
    }

    public int Distance(Char other) => Level.Distance(Pos, other.Pos);

    public virtual void OnMotionComplete() => Next();

    public virtual void OnAttackComplete() => Next();

    public virtual void OnOperateComplete() => Next();

    private static readonly HashSet<Type> Empty = [];

    public virtual HashSet<Type> Resistances() => Empty;

    public virtual HashSet<Type> Immunities() => Empty;
}