using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Actors.Hero;
using PixelDungeon.Core.Items.Scrolls;
using PixelDungeon.Core.Scenes;
using PixelDungeon.Core.Sprites;
using PixelDungeon.Core.Utils;
using PixelDungeon.Core.View;

namespace PixelDungeon.Core.Items.Wands;

public class WandOfMagicMissile : Wand
{
    public const string AcDisenchant = "DISENCHANT";

    private const string TxtSelectWand = "Select a wand to upgrade";

    private const string TxtDisenchanted =
        "you disenchanted the Wand of Magic Missile and used its essence to upgrade your {0}";

    private const float TimeToDisenchant = 2f;

    private bool _disenchantEquipped;

    public WandOfMagicMissile()
    {
        NameValue = "Wand of Magic Missile";
        ImageValue = ItemSpriteSheet.WandMagicMissile;
    }

    public override List<string> Actions(Hero hero)
    {
        var actions = base.Actions(hero);
        if (Level() > 0)
        {
            actions.Add(AcDisenchant);
        }

        return actions;
    }

    protected override void OnZap(int cell)
    {
        var ch = Actor.FindChar(cell);
        if (ch == null) return;
        var level = Power();

        ch.Damage(Utils.Random.Int(1, 6 + level * 2), this);
        ch.Sprite.Burst(0xFF99CCFF, level / 2 + 2);

        if (ch != CurUser || ch.IsAlive()) return;
        Dungeon.Fail(TextUtils.Format(ResultDescriptions.Wand, NameValue, Dungeon.Depth));
        GLog.N("You killed yourself with your own Wand of Magic Missile...");
    }

    public override void Execute(Hero hero, string action)
    {
        if (action == AcDisenchant)
        {
            if (hero.Belongings.Weapon == this)
            {
                _disenchantEquipped = true;
                hero.Belongings.Weapon = null;
                UpdateQuickslot();
            }
            else
            {
                _disenchantEquipped = false;
                Detach(hero.Belongings.Backpack);
            }

            CurUser = hero;
            GameScene.SelectItem(OnItemSelected, BagMode.Wand, TxtSelectWand);
        }
        else
        {
            base.Execute(hero, action);
        }
    }

    protected override bool IsKnown() => true;

    public override void SetKnown()
    {
    }

    protected override int InitialCharges() => 3;

    public override string Desc() =>
        "This wand launches missiles of pure magical energy, dealing moderate damage to a target creature.";

    private void OnItemSelected(Item item)
    {
        if (item != null)
        {
            Sample.Play(Assets.SndEvoke);
            ScrollOfUpgrade.Upgrade(CurUser);
            Evoke(CurUser);

            GLog.W(TxtDisenchanted, item.Name());

            item.Upgrade();
            CurUser.SpendAndNext(TimeToDisenchant);

            // TODO: Badges.validateItemLevelAquired(item)
        }
        else
        {
            if (_disenchantEquipped)
            {
                CurUser.Belongings.Weapon = this;
                UpdateQuickslot();
            }
            else
            {
                Collect(CurUser.Belongings.Backpack);
            }
        }
    }
}